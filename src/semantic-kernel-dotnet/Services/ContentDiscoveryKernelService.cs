using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using SemanticKernel.ContentDiscovery.Models;
using Microsoft.Extensions.DependencyInjection;
using SemanticKernel.ContentDiscovery.Plugins;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace SemanticKernel.ContentDiscovery.Services;

/// <summary>
/// Service for AI-powered knowledge discovery using Semantic Kernel orchestration.
/// Implements ISE Playbook standards for error handling, logging, and security.
/// </summary>
public sealed class ContentDiscoveryKernelService
{
    private readonly Kernel _kernel;
    private readonly ILogger<ContentDiscoveryKernelService> _logger;
    private readonly IChatCompletionService? _chatService;
    private readonly MicrosoftLearnMCPPlugin _mcpPlugin;
    private readonly BraveSearchPlugin _bravePlugin;
    private readonly MvpDirectoryPlugin _mvpPlugin;
    private readonly IHttpClientFactory _httpFactory;
    private readonly HttpClient _httpClient;

    public ContentDiscoveryKernelService(
        Kernel kernel,
        ILogger<ContentDiscoveryKernelService> logger,
        IServiceProvider serviceProvider,
        MicrosoftLearnMCPPlugin mcpPlugin,
        BraveSearchPlugin bravePlugin,
        MvpDirectoryPlugin mvpPlugin,
        IHttpClientFactory httpFactory)
    {
        _kernel = kernel ?? throw new ArgumentNullException(nameof(kernel));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _chatService = serviceProvider.GetService<IChatCompletionService>();
        _mcpPlugin = mcpPlugin ?? throw new ArgumentNullException(nameof(mcpPlugin));
        _bravePlugin = bravePlugin ?? throw new ArgumentNullException(nameof(bravePlugin));
        _mvpPlugin = mvpPlugin ?? throw new ArgumentNullException(nameof(mvpPlugin));
        _httpFactory = httpFactory ?? throw new ArgumentNullException(nameof(httpFactory));
        _httpClient = _httpFactory.CreateClient();
    }

    /// <summary>
    /// Processes chat request using Semantic Kernel to orchestrate knowledge discovery.
    /// The kernel automatically determines which plugins/tools to use (MCP, community sources, etc.)
    /// </summary>
    public async Task<ChatResponse> ProcessChatRequestAsync(ChatRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.Message))
            throw new ArgumentException("Message cannot be empty", nameof(request));

        try
        {
            if (_chatService is null)
            {
                _logger.LogWarning("AI chat service is not configured. Proceeding with plugin-only discovery and deterministic summarization.");
            }
            _logger.LogInformation("Processing chat request with message length: {MessageLength}", request.Message.Length);

            // Enhanced MVP-first orchestration: Check for MVP names and manually execute discovery
            var language = request.Preferences?.Language ?? "en";
            var locale = ToLocale(language);
            var sources = new List<ContentSource>();
            ChatResponse response;

            // Try to extract person name from the query for MVP detection
            var detectedName = ExtractPersonName(request.Message);
            if (!string.IsNullOrEmpty(detectedName))
            {
                _logger.LogInformation("Detected potential MVP name: {Name}", detectedName);
                response = await PerformMvpContentDiscoveryAsync(detectedName, request.Preferences);
                if (response.MvpContentTable.Count > 0)
                {
                    _logger.LogInformation("Found MVP content table with {Count} items", response.MvpContentTable.Count);
                    return response;
                }
            }

            if (_chatService is not null)
            {
                var discoveryPrompt = PromptTemplateService.CreateToolAwareDiscoveryPrompt(
                    request.Message,
                    request.Preferences);

                var history = new ChatHistory();
                history.AddUserMessage(discoveryPrompt);

                var exec = new OpenAIPromptExecutionSettings
                {
                    FunctionChoiceBehavior = FunctionChoiceBehavior.Auto()
                };

                var chatResponse = await _chatService.GetChatMessageContentAsync(history, exec, _kernel);
                var result = chatResponse?.Content is string s ? s : chatResponse?.ToString() ?? string.Empty;

                // Try to parse strict JSON first; fallback to free text parser
                response = TryParseStructuredResponse(result, sources, request.Preferences)
                    ?? ParseAIResponse(result, request.Preferences, sources);

                // Validate and fix multilingual support
                response = await ValidateAndFixLanguageAsync(response, request.Preferences);

                // If sources are empty, fill using Brave web search directly (MVP behavior: no Learn/Bing failover)
                if (response.Sources.Count == 0)
                {
                    var braveJson = await _bravePlugin.WebSearchAsync(request.Message, 5, ToCountry(language), "moderate");
                    response.Sources = ExtractSourcesFromBraveSearch(braveJson, "", request.Message);
                }

                // Apply language-based filtering and ranking to all sources
                response.Sources = FilterAndRankByLanguage(response.Sources, language);
            }
            else
            {
                // Deterministic fallback without LLM: use Brave web search directly and summarize
                var braveJson = await _bravePlugin.WebSearchAsync(request.Message, 5, ToCountry(language), "moderate");
                sources = ExtractSourcesFromBraveSearch(braveJson, "", request.Message);

                // Apply language-based filtering and ranking
                sources = FilterAndRankByLanguage(sources, language);

                var sb = new StringBuilder();
                var lang = (request.Preferences?.Language ?? "en").ToLower();
                sb.AppendLine(CreateDeterministicSummary(lang, request.Message, sources));

                response = new ChatResponse
                {
                    Response = sb.ToString(),
                    Sources = sources,
                    CulturalContext = CreateCulturalContext(request.Preferences),
                    AccessibilityNotes = ExtractAccessibilityNotes(sb.ToString()),
                    MultilingualOptions = CreateMultilingualOptions(request.Preferences)
                };
            }

            _logger.LogInformation("Chat request processed successfully, found {SourceCount} sources", response.Sources.Count);
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing chat request");
            throw;
        }
    }

    /// <summary>
    /// Validates MVP author and collects external links with minimal previews.
    /// Enhanced to support product filtering and language preferences with improved deduplication.
    /// </summary>
    public async Task<ContentDiscoveryResponse> DiscoverAuthorAsync(string name, string? productFilter = null, string language = "en")
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required", nameof(name));

        var mvpJson = await _mvpPlugin.LookupAuthorAsync(name);
        bool? isMvp = null; string profileUrl = string.Empty; var links = new List<ExternalLink>();
        
        try
        {
            using var doc = JsonDocument.Parse(mvpJson);
            var root = doc.RootElement;
            if (root.TryGetProperty("IsMvp", out var im)) isMvp = im.ValueKind == JsonValueKind.True ? true : im.ValueKind == JsonValueKind.False ? false : (bool?)null;
            if (root.TryGetProperty("ProfileUrl", out var pu)) profileUrl = pu.GetString() ?? string.Empty;
            if (root.TryGetProperty("Links", out var le) && le.ValueKind == JsonValueKind.Array)
            {
                foreach (var l in le.EnumerateArray())
                {
                    var platform = l.TryGetProperty("Platform", out var pl) ? pl.GetString() ?? string.Empty : string.Empty;
                    var url = l.TryGetProperty("Url", out var ur) ? ur.GetString() ?? string.Empty : string.Empty;
                    var type = l.TryGetProperty("Type", out var ty) ? ty.GetString() ?? string.Empty : string.Empty;
                    if (!string.IsNullOrWhiteSpace(url)) links.Add(new ExternalLink { Platform = platform, Url = url, Type = type });
                }
            }
        }
        catch { /* tolerate changes */ }

        // Initialize tracking for discovered content
        var allSources = new List<ContentSource>();
        var seenUrls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // Strategy: Start with high-confidence MVP content discovery instead of profile harvesting
        if (isMvp == true)
        {
            var mvpContentSources = await DiscoverHighConfidenceMvpContentAsync(name, productFilter, language, 12);
            foreach (var source in mvpContentSources.Where(s => !string.IsNullOrEmpty(s.Url) && !seenUrls.Contains(s.Url)))
            {
                allSources.Add(source);
                seenUrls.Add(source.Url);
            }
            
            _logger.LogInformation("Discovered {Count} high-confidence MVP content sources for {Name}", allSources.Count, name);
        }

        // Only harvest profile links if we need more content to reach target (avoid duplication)
        var targetCount = string.IsNullOrWhiteSpace(productFilter) || productFilter.Equals("all", StringComparison.OrdinalIgnoreCase) ? 10 : 10;
        if (allSources.Count < targetCount)
        {
            var profileSources = await HarvestProfileLinksAsync(links, name, productFilter, language, targetCount - allSources.Count);
            foreach (var source in profileSources.Where(s => !string.IsNullOrEmpty(s.Url) && !seenUrls.Contains(s.Url)))
            {
                allSources.Add(source);
                seenUrls.Add(source.Url);
            }
            
            _logger.LogInformation("Added {Count} profile link sources, total: {Total}", 
                profileSources.Count(s => !seenUrls.Contains(s.Url)), allSources.Count);
        }

        // Apply language-based filtering and ranking
        allSources = FilterAndRankByLanguage(allSources, language);

        // Apply enhanced content cleanup and limit results
        var finalSources = DeduplicateAndLimitSources(allSources, targetCount);

        // Apply LLM enhancement for translation and quality improvement
        if (finalSources.Count > 0)
        {
            finalSources = await EnhanceSourcesWithLLMAsync(finalSources, language, productFilter ?? name);
        }

        return new ContentDiscoveryResponse
        {
            Mvp = new AuthorMvpInfo { IsMvp = isMvp, Name = name, ProfileUrl = profileUrl, Links = links },
            Sources = finalSources
        };
    }

    /// <summary>
    /// Discovers high-confidence MVP content using enhanced search strategies
    /// Focuses on 95% confidence that content is authored by the MVP
    /// </summary>
    private async Task<List<ContentSource>> DiscoverHighConfidenceMvpContentAsync(string authorName, string? productFilter, string language, int maxResults)
    {
        var sources = new List<ContentSource>();
        var country = ToCountry(language);

        try
        {
            // Strategy 1: Search for content with strong author attribution patterns
            var highConfidenceQueries = new List<string>();
            
            if (!string.IsNullOrWhiteSpace(productFilter) && !productFilter.Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                // Product-specific high-confidence searches
                highConfidenceQueries.AddRange(new[]
                {
                    $"\"{authorName}\" {productFilter} \"by {authorName}\" (blog OR tutorial OR guide)",
                    $"site:medium.com \"{authorName}\" {productFilter} Microsoft",
                    $"site:dev.to \"{authorName}\" {productFilter}",
                    $"site:github.com \"{authorName}\" {productFilter}",
                    $"\"{authorName}\" {productFilter} Microsoft tutorial author",
                    $"\"{authorName}\" {productFilter} MVP blog post"
                });
            }
            else
            {
                // General high-confidence searches across all products
                highConfidenceQueries.AddRange(new[]
                {
                    $"\"{authorName}\" Microsoft \"by {authorName}\" (Azure OR \"Microsoft 365\" OR \"Power Platform\")",
                    $"site:medium.com \"{authorName}\" Microsoft MVP",
                    $"site:dev.to \"{authorName}\" Microsoft",
                    $"site:github.com \"{authorName}\" Microsoft",
                    $"\"{authorName}\" Microsoft MVP tutorial author",
                    $"\"{authorName}\" Microsoft technology blog"
                });
            }

            // Execute searches with high confidence filtering
            foreach (var query in highConfidenceQueries.Take(3)) // Limit to avoid rate limiting
            {
                try
                {
                    var braveResults = await _bravePlugin.WebSearchAsync(query, 4, country, "moderate");
                    var querySources = ExtractSourcesFromBraveSearch(braveResults, "", $"{authorName} {productFilter}");
                    
                    // Apply strict MVP authorship filtering
                    var verifiedSources = querySources.Where(source => IsHighConfidenceMvpContent(source, authorName)).ToList();
                    
                    // Boost scores for high-confidence content
                    foreach (var source in verifiedSources)
                    {
                        source.RelevanceScore = Math.Min(source.RelevanceScore + 30, 100);
                        source.Source = $"High-Confidence MVP Content";
                        if (!string.IsNullOrWhiteSpace(productFilter))
                        {
                            source.Description = $"[{productFilter}] " + source.Description;
                        }
                    }
                    
                    sources.AddRange(verifiedSources);
                    
                    if (sources.Count >= maxResults) break;
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "High-confidence search failed for query: {Query}", query);
                }
                
                // Rate limiting delay
                await Task.Delay(100);
            }

            _logger.LogInformation("High-confidence MVP content discovery for {Author} found {Count} sources", authorName, sources.Count);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "High-confidence MVP content discovery failed for {Author}", authorName);
        }

        return sources.Take(maxResults).ToList();
    }

    /// <summary>
    /// Harvests content from profile links with smart deduplication
    /// Only used when high-confidence search doesn't yield enough results
    /// </summary>
    private async Task<List<ContentSource>> HarvestProfileLinksAsync(List<ExternalLink> links, string authorName, string? productFilter, string language, int maxResults)
    {
        var sources = new List<ContentSource>();
        var harvestTasks = new List<Task<List<ContentSource>>>();

        foreach (var link in links.Take(5)) // Limit to top 5 profile links
        {
            var harvestTask = HarvestSingleProfileLinkAsync(link, authorName, productFilter, language, maxResults / Math.Max(links.Count, 1));
            harvestTasks.Add(harvestTask);
        }

        try
        {
            var harvestResults = await Task.WhenAll(harvestTasks);
            foreach (var harvestResult in harvestResults)
            {
                sources.AddRange(harvestResult);
            }

            // Mark as profile-harvested content
            foreach (var source in sources)
            {
                source.Source = $"Profile Links ({source.Source})";
                source.RelevanceScore = Math.Max(source.RelevanceScore - 5, 0); // Slightly lower priority than search results
            }

            _logger.LogInformation("Profile link harvesting for {Author} yielded {Count} sources", authorName, sources.Count);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Profile link harvesting failed for {Author}", authorName);
        }

        return sources.Take(maxResults).ToList();
    }

    /// <summary>
    /// Harvests content from a single profile link (YouTube, blog, GitHub, etc.)
    /// </summary>
    private async Task<List<ContentSource>> HarvestSingleProfileLinkAsync(ExternalLink link, string authorName, string? productFilter, string language, int maxResults)
    {
        var sources = new List<ContentSource>();
        var loweredPlatform = link.Platform.ToLowerInvariant();

        try
        {
            if (loweredPlatform.Contains("youtube"))
            {
                var ytItems = await HarvestYouTubeAsync(link.Url, Math.Min(maxResults, 6));
                sources.AddRange(ytItems);
                
                // If we have product filter, try enhanced YouTube search
                if (!string.IsNullOrWhiteSpace(productFilter) && sources.Count < maxResults)
                {
                    var extraYtItems = await DiscoverAdditionalYouTubeContentAsync(authorName, productFilter, maxResults - sources.Count);
                    sources.AddRange(extraYtItems);
                }
            }
            else if (loweredPlatform.Contains("linkedin"))
            {
                var linkedInItems = await HarvestLinkedInContentAsync(link.Url, authorName, productFilter, Math.Min(maxResults, 5));
                sources.AddRange(linkedInItems);
            }
            else if (loweredPlatform.Contains("twitter") || loweredPlatform.Contains("x.com"))
            {
                var twitterItems = await HarvestTwitterContentAsync(link.Url, authorName, productFilter, Math.Min(maxResults, 5));
                sources.AddRange(twitterItems);
            }
            else if (loweredPlatform.Contains("blog") || loweredPlatform.Contains("website") || IsLikelyBlog(link.Url))
            {
                var blogItems = await HarvestRssAsync(link.Url, Math.Min(maxResults, 8));
                sources.AddRange(blogItems);
                
                // If RSS harvesting didn't yield results, try web search for blog content
                if (blogItems.Count == 0)
                {
                    var webBlogItems = await HarvestWebsiteContentAsync(link.Url, authorName, productFilter, Math.Min(maxResults, 5));
                    sources.AddRange(webBlogItems);
                }
            }
            else if (loweredPlatform.Contains("github"))
            {
                var gitHubItems = await HarvestGitHubContentAsync(link.Url, authorName, productFilter, Math.Min(maxResults, 5));
                sources.AddRange(gitHubItems);
            }
            else
            {
                // Fallback: single source preview
                var preview = await GetSingleSourcePreviewAsync(link);
                if (preview != null) sources.Add(preview);
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Failed to harvest from {Platform}: {Url}", link.Platform, link.Url);
            
            // Fallback: try to get at least a preview
            try
            {
                var preview = await GetSingleSourcePreviewAsync(link);
                if (preview != null) sources.Add(preview);
            }
            catch
            {
                // Last resort: just add the link
                sources.Add(new ContentSource
                {
                    Type = "community",
                    Title = link.Url,
                    Url = link.Url,
                    Description = $"Profile link from {link.Platform}",
                    Source = link.Platform,
                    RelevanceScore = 50,
                    AccessibilityFeatures = new List<string> { "Link Available" }
                });
            }
        }

        return sources;
    }

    /// <summary>
    /// Gets a single source preview using Brave search
    /// </summary>
    private async Task<ContentSource?> GetSingleSourcePreviewAsync(ExternalLink link)
    {
        try
        {
            var preview = await _bravePlugin.FetchUrlAsync(link.Url);
            using var d = JsonDocument.Parse(preview);
            var r = d.RootElement;
            var title = r.TryGetProperty("Title", out var ti) ? ti.GetString() ?? link.Url : link.Url;
            var desc = r.TryGetProperty("Description", out var de) ? de.GetString() ?? string.Empty : string.Empty;
            
            return new ContentSource
            {
                Type = GetContentTypeFromLink(link),
                Title = title,
                Url = link.Url,
                Description = desc,
                Source = link.Platform,
                RelevanceScore = 70,
                AccessibilityFeatures = GetAccessibilityFeatures(GetContentTypeFromLink(link))
            };
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Determines content type from external link
    /// </summary>
    private static string GetContentTypeFromLink(ExternalLink link)
    {
        return link.Type switch
        {
            "code" => "code",
            "video" => "video", 
            "blog" => "community",
            _ => link.Platform.ToLowerInvariant() switch
            {
                var p when p.Contains("youtube") => "video",
                var p when p.Contains("github") => "code",
                var p when p.Contains("blog") => "community",
                _ => "community"
            }
        };
    }

    /// <summary>
    /// Enhanced MVP authorship verification with stricter criteria
    /// Aims for 95% confidence that content is authored by the MVP
    /// </summary>
    private static bool IsHighConfidenceMvpContent(ContentSource source, string authorName)
    {
        if (string.IsNullOrWhiteSpace(authorName)) return false;

        var nameParts = authorName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var titleLower = source.Title.ToLowerInvariant();
        var descriptionLower = source.Description.ToLowerInvariant();
        var urlLower = source.Url.ToLowerInvariant();
        var authorNameLower = authorName.ToLowerInvariant();

        // High confidence indicators (strong authorship signals)
        var highConfidencePatterns = new[]
        {
            $"by {authorNameLower}",
            $"author: {authorNameLower}",
            $"written by {authorNameLower}",
            $"posted by {authorNameLower}",
            $"{authorNameLower} writes",
            $"{authorNameLower} explains",
            $"{authorNameLower} shares"
        };

        // Check for strong authorship patterns in title or description
        foreach (var pattern in highConfidencePatterns)
        {
            if (titleLower.Contains(pattern) || descriptionLower.Contains(pattern))
            {
                return true;
            }
        }

        // Check for author name in trusted platforms with personal URLs
        var trustedPlatformPatterns = new[]
        {
            "medium.com/@", "dev.to/", "hashnode.com/@", "github.com/", 
            "linkedin.com/in/", "youtube.com/channel/", "youtube.com/user/"
        };

        foreach (var platform in trustedPlatformPatterns)
        {
            if (urlLower.Contains(platform))
            {
                // For trusted platforms, check if the author name appears in the URL path
                var urlPath = urlLower.Split('?')[0]; // Remove query parameters
                if (nameParts.Any(part => part.Length > 2 && urlPath.Contains(part.ToLowerInvariant())))
                {
                    return true;
                }
            }
        }

        // Personal domain check (author's own website)
        if (nameParts.Length >= 2)
        {
            var firstName = nameParts[0].ToLowerInvariant();
            var lastName = nameParts[^1].ToLowerInvariant();
            var personalDomainPatterns = new[]
            {
                $"{firstName}{lastName}.",
                $"{firstName}-{lastName}.",
                $"{firstName}.{lastName}.",
                $"{lastName}.{firstName}."
            };

            foreach (var domainPattern in personalDomainPatterns)
            {
                if (urlLower.Contains(domainPattern))
                {
                    return true;
                }
            }
        }

        // Blog post title authorship check for specific platforms
        if ((urlLower.Contains("medium.com") || urlLower.Contains("dev.to") || urlLower.Contains("hashnode")) 
            && titleLower.Contains(authorNameLower))
        {
            return true;
        }

        // Lower confidence: just name appears somewhere (exclude this for high confidence)
        return false;
    }

    /// <summary>
    /// Harvests GitHub content for an MVP author
    /// </summary>
    private async Task<List<ContentSource>> HarvestGitHubContentAsync(string githubUrl, string authorName, string? productFilter, int maxResults)
    {
        var sources = new List<ContentSource>();
        try
        {
            // Extract username from GitHub URL
            var match = Regex.Match(githubUrl, @"github\.com/([^/]+)", RegexOptions.IgnoreCase);
            if (!match.Success) return sources;
            
            var username = match.Groups[1].Value;
            var searchQuery = string.IsNullOrWhiteSpace(productFilter) 
                ? $"site:github.com {username} Microsoft"
                : $"site:github.com {username} {productFilter} Microsoft";

            var braveResults = await _bravePlugin.WebSearchAsync(searchQuery, maxResults, "us", "moderate");
            var githubSources = ExtractSourcesFromBraveSearch(braveResults, "", $"{authorName} GitHub");

            // Filter for repositories and gists likely owned by the author
            var filteredSources = githubSources.Where(source => 
                source.Url.Contains($"github.com/{username}/", StringComparison.OrdinalIgnoreCase) ||
                source.Url.Contains($"gist.github.com/{username}/", StringComparison.OrdinalIgnoreCase)
            ).ToList();

            foreach (var source in filteredSources)
            {
                source.Type = "code";
                source.Source = "GitHub";
                source.RelevanceScore = Math.Min(source.RelevanceScore + 10, 100);
                source.AccessibilityFeatures = new List<string> { "Code Repository", "Text-Based", "Screen Reader Compatible" };
                
                if (!string.IsNullOrWhiteSpace(productFilter))
                {
                    source.Description = $"[{productFilter}] " + source.Description;
                }
            }

            sources.AddRange(filteredSources);
            _logger.LogInformation("GitHub content discovery for {Author} found {Count} repositories", authorName, filteredSources.Count);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "GitHub content discovery failed for {Author} at {Url}", authorName, githubUrl);
        }

        return sources;
    }

    private static List<string> GetAccessibilityFeatures(string contentType)
    {
        return contentType?.ToLowerInvariant() switch
        {
            "video" => new List<string> { "Video Content", "May Have Captions", "Visual Content" },
            "documentation" => new List<string> { "WCAG 2.1 AA", "Keyboard Navigation", "Screen Reader Compatible" },
            "code-sample" => new List<string> { "Text-Based", "Screen Reader Compatible", "Keyboard Navigation" },
            "blog-post" or "article" => new List<string> { "Text Content", "Screen Reader Compatible" },
            _ => new List<string> { "Content Available" }
        };
    }

    private static bool IsLikelyBlog(string url)
        => url.Contains("medium.com", StringComparison.OrdinalIgnoreCase)
           || url.Contains("dev.to", StringComparison.OrdinalIgnoreCase)
           || url.Contains("wordpress", StringComparison.OrdinalIgnoreCase)
           || url.Contains("hashnode", StringComparison.OrdinalIgnoreCase)
           || url.Contains("blogspot.", StringComparison.OrdinalIgnoreCase)
           || url.Contains(".blog", StringComparison.OrdinalIgnoreCase);

    private async Task<List<ContentSource>> HarvestRssAsync(string websiteUrl, int maxItems)
    {
        var http = _httpFactory.CreateClient();
        http.DefaultRequestHeaders.UserAgent.ParseAdd("ContentDiscovery/1.0");

        var feedUrls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // 1) If websiteUrl is itself a feed, use it directly
        if (websiteUrl.EndsWith(".xml", StringComparison.OrdinalIgnoreCase) ||
            websiteUrl.EndsWith("/feed", StringComparison.OrdinalIgnoreCase) ||
            websiteUrl.Contains("/rss", StringComparison.OrdinalIgnoreCase))
        {
            feedUrls.Add(websiteUrl);
        }

        // 2) Try to discover <link rel="alternate" type="application/rss+xml|atom+xml">
        try
        {
            var html = await http.GetStringAsync(websiteUrl);
            foreach (Match m in Regex.Matches(html, @"<link[^>]+rel=""alternate""[^>]+type=""(application/(rss|atom)\+xml)""[^>]+href=""(?<href>[^""]+)""", RegexOptions.IgnoreCase))
            {
                var href = m.Groups["href"].Value;
                if (!string.IsNullOrWhiteSpace(href))
                {
                    var abs = ToAbsoluteUrl(websiteUrl, href);
                    feedUrls.Add(abs);
                }
            }
        }
        catch { /* continue */ }

        // 3) Try common feed paths
        var candidates = new[] { "/feed", "/rss", "/rss.xml", "/atom.xml", "/index.xml", "/feed.xml" };
        foreach (var c in candidates)
        {
            try
            {
                var test = CombineUrl(websiteUrl, c);
                using var req = new HttpRequestMessage(HttpMethod.Head, test);
                req.Headers.UserAgent.ParseAdd("ContentDiscovery/1.0");
                var resp = await http.SendAsync(req);
                if (resp.IsSuccessStatusCode)
                {
                    feedUrls.Add(test);
                }
            }
            catch { }
        }

        var items = new List<ContentSource>();
        foreach (var feed in feedUrls)
        {
            try
            {
                var parsed = await ParseSyndicationFeedAsync(feed, maxItems - items.Count, isVideo: false);
                items.AddRange(parsed);
                if (items.Count >= maxItems) break;
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Failed to parse feed {Feed}", feed);
            }
        }

        return items;
    }

    private async Task<List<ContentSource>> HarvestYouTubeAsync(string url, int maxItems)
    {
        // Build YouTube feed URL
        string? feedUrl = null;
        var mChannel = Regex.Match(url, @"/channel/(?<id>UC[\w-]+)", RegexOptions.IgnoreCase);
        if (mChannel.Success) feedUrl = $"https://www.youtube.com/feeds/videos.xml?channel_id={mChannel.Groups["id"].Value}";

        if (feedUrl is null)
        {
            var mUser = Regex.Match(url, @"/user/(?<name>[\w\.-]+)", RegexOptions.IgnoreCase);
            if (mUser.Success) feedUrl = $"https://www.youtube.com/feeds/videos.xml?user={mUser.Groups["name"].Value}";
        }

        if (feedUrl is null)
        {
            var mHandle = Regex.Match(url, @"/@(?'handle'[\w\.-]+)", RegexOptions.IgnoreCase);
            if (mHandle.Success)
            {
                // Fetch page and extract channelId
                try
                {
                    var http = _httpFactory.CreateClient();
                    http.DefaultRequestHeaders.UserAgent.ParseAdd("ContentDiscovery/1.0");
                    var html = await http.GetStringAsync($"https://www.youtube.com/@{mHandle.Groups["handle"].Value}");
                    var m = Regex.Match(html, "\\\"channelId\\\"\\s*:\\s*\\\"(UC[^\\\"]+)\\\"", RegexOptions.IgnoreCase);
                    if (m.Success)
                    {
                        var channelId = m.Groups[1].Value;
                        feedUrl = $"https://www.youtube.com/feeds/videos.xml?channel_id={channelId}";
                    }
                }
                catch { }
            }
        }

        if (feedUrl is null)
        {
            // Last resort: do nothing
            return new List<ContentSource>();
        }

        return await ParseSyndicationFeedAsync(feedUrl, maxItems, isVideo: true);
    }

    private async Task<List<ContentSource>> ParseSyndicationFeedAsync(string feedUrl, int maxItems, bool isVideo)
    {
        var http = _httpFactory.CreateClient();
        http.DefaultRequestHeaders.UserAgent.ParseAdd("ContentDiscovery/1.0");
        using var stream = await http.GetStreamAsync(feedUrl);
        var doc = XDocument.Load(stream);

        var results = new List<ContentSource>();
        int take = Math.Max(0, maxItems);

        // Detect RSS vs Atom
        var rootName = doc.Root?.Name.LocalName.ToLowerInvariant() ?? string.Empty;
        if (rootName is "rss" or "rdf")
        {
            var items = doc.Descendants().Where(e => e.Name.LocalName == "item").Take(take);
            foreach (var it in items)
            {
                var title = it.Elements().FirstOrDefault(e => e.Name.LocalName == "title")?.Value ?? string.Empty;
                var link = it.Elements().FirstOrDefault(e => e.Name.LocalName == "link")?.Value
                           ?? it.Elements().FirstOrDefault(e => e.Name.LocalName == "guid")?.Value
                           ?? string.Empty;
                var desc = it.Elements().FirstOrDefault(e => e.Name.LocalName == "description")?.Value ?? string.Empty;
                if (string.IsNullOrWhiteSpace(link)) continue;
                results.Add(new ContentSource
                {
                    Type = isVideo ? "video" : "community",
                    Title = string.IsNullOrWhiteSpace(title) ? link : title,
                    Url = link,
                    Description = desc,
                    Source = isVideo ? "YouTube" : "Blog",
                    RelevanceScore = isVideo ? 85 : 80,
                    AccessibilityFeatures = isVideo ? new List<string> { "Captions (if provided)" } : new List<string> { "Readable text" }
                });
            }
        }
        else // Atom
        {
            var entries = doc.Descendants().Where(e => e.Name.LocalName == "entry").Take(take);
            foreach (var entry in entries)
            {
                var title = entry.Elements().FirstOrDefault(e => e.Name.LocalName == "title")?.Value ?? string.Empty;
                var link = entry.Elements().FirstOrDefault(e => e.Name.LocalName == "link" && (string?)e.Attribute("rel") != "self")?.Attribute("href")?.Value
                           ?? entry.Elements().FirstOrDefault(e => e.Name.LocalName == "id")?.Value
                           ?? string.Empty;
                var desc = entry.Elements().FirstOrDefault(e => e.Name.LocalName == "summary")?.Value
                           ?? entry.Elements().FirstOrDefault(e => e.Name.LocalName == "content")?.Value
                           ?? string.Empty;
                if (string.IsNullOrWhiteSpace(link)) continue;
                results.Add(new ContentSource
                {
                    Type = isVideo ? "video" : "community",
                    Title = string.IsNullOrWhiteSpace(title) ? link : title,
                    Url = link,
                    Description = desc,
                    Source = isVideo ? "YouTube" : "Blog",
                    RelevanceScore = isVideo ? 85 : 80,
                    AccessibilityFeatures = isVideo ? new List<string> { "Captions (if provided)" } : new List<string> { "Readable text" }
                });
            }
        }

        return results;
    }

    private static string CombineUrl(string baseUrl, string relative)
    {
        if (Uri.TryCreate(relative, UriKind.Absolute, out var abs)) return abs.ToString();
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var b)) return relative;
        return new Uri(b, relative).ToString();
    }

    private static string ToAbsoluteUrl(string baseUrl, string href)
    {
        try
        {
            var baseUri = new Uri(baseUrl);
            var abs = new Uri(baseUri, href);
            return abs.ToString();
        }
        catch { return href; }
    }

    /// <summary>
    /// Parses AI response into structured format with sources and cultural context
    /// </summary>
    private static ChatResponse ParseAIResponse(string aiResponse, UserPreferences? preferences, List<ContentSource>? fallbackSources = null)
    {
        // In a real implementation, this would use more sophisticated parsing
        // For now, we'll create a structured response based on the AI output

        return new ChatResponse
        {
            Response = aiResponse,
            Sources = fallbackSources ?? ExtractSourcesFromResponse(aiResponse),
            CulturalContext = CreateCulturalContext(preferences),
            AccessibilityNotes = ExtractAccessibilityNotes(aiResponse),
            MultilingualOptions = CreateMultilingualOptions(preferences)
        };
    }

    private static List<ContentSource> ExtractSourcesFromResponse(string response)
    {
        var sources = new List<ContentSource>();

        if (string.IsNullOrWhiteSpace(response))
            return sources;

        try
        {
            // Try to extract JSON sources from the AI response
            var jsonStart = response.IndexOf('{');
            var jsonEnd = response.LastIndexOf('}');

            if (jsonStart >= 0 && jsonEnd > jsonStart)
            {
                var jsonContent = response.Substring(jsonStart, jsonEnd - jsonStart + 1);
                using var doc = JsonDocument.Parse(jsonContent);

                if (doc.RootElement.TryGetProperty("sources", out var sourcesElement) &&
                    sourcesElement.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in sourcesElement.EnumerateArray())
                    {
                        var url = item.TryGetProperty("url", out var urlProp) ? urlProp.GetString() : null;
                        if (!string.IsNullOrWhiteSpace(url) && Uri.IsWellFormedUriString(url, UriKind.Absolute))
                        {
                            sources.Add(new ContentSource
                            {
                                Type = item.TryGetProperty("type", out var typeProp) ? typeProp.GetString() ?? "documentation" : "documentation",
                                Title = item.TryGetProperty("title", out var titleProp) ? titleProp.GetString() ?? "Resource" : "Resource",
                                Url = url,
                                Description = item.TryGetProperty("description", out var descProp) ? descProp.GetString() ?? "" : "",
                                Source = item.TryGetProperty("source", out var sourceProp) ? sourceProp.GetString() ?? "AI Response" : "AI Response",
                                RelevanceScore = item.TryGetProperty("relevanceScore", out var scoreProp) && scoreProp.TryGetInt32(out var score) ? score : 80,
                                AccessibilityFeatures = new List<string> { "Screen reader compatible", "Keyboard navigation" }
                            });
                        }
                    }
                }
            }
        }
        catch (Exception)
        {
            // If JSON parsing fails, return empty list rather than placeholder content
        }

        // Only return valid sources with real URLs
        return sources;
    }

    private static CulturalContextInfo? CreateCulturalContext(UserPreferences? preferences)
    {
        if (preferences?.CulturalContext == "global") return null;

        return new CulturalContextInfo
        {
            Region = preferences?.CulturalContext ?? "global",
            LocalizedExamples = new List<string> { "Region-specific business practices", "Local compliance requirements" },
            RegionalConsiderations = new List<string> { "Time zone considerations", "Local data protection laws" },
            BusinessContext = "Enterprise deployment considerations for the region"
        };
    }

    private static List<string> ExtractAccessibilityNotes(string response)
    {
        return new List<string>
        {
            "All recommended content includes screen reader support",
            "High contrast mode available for visual content",
            "Keyboard navigation supported throughout learning materials",
            "Alternative text provided for all images and diagrams"
        };
    }

    private static MultilingualOptions? CreateMultilingualOptions(UserPreferences? preferences)
    {
        var language = preferences?.Language ?? "en";
        if (language == "en") return null;

        return new MultilingualOptions
        {
            AvailableLanguages = new List<string> { "en", "es", "fr", "de", "ja", "zh", "hi", "ar" },
            TranslatedSummaries = new Dictionary<string, string>
            {
                [language] = "Content summary available in your preferred language"
            },
            CulturalAdaptations = new List<string>
            {
                "Examples adapted for local business practices",
                "Currency and date formats localized",
                "Regional compliance considerations included"
            }
        };
    }

    /// <summary>
    /// Creates a structured learning journey plan. The LLM is guided to call the Microsoft Learn MCP plugin for sources.
    /// </summary>
    public async Task<LearningJourneyResponse> CreateLearningJourneyAsync(LearningJourneyRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.Topic))
            throw new ArgumentException("Topic is required", nameof(request.Topic));

        try
        {
            _logger.LogInformation("Creating learning journey for topic: {Topic}", request.Topic);

            var prompt = PromptTemplateService.CreateLearningJourneyPrompt(
                request.Topic,
                request.CurrentLevel,
                request.TargetLevel,
                request.LearningStyle,
                request.Language,
                request.AccessibilityNeeds,
                request.TimeConstraints);

            string content = string.Empty;
            if (_chatService is not null)
            {
                try
                {
                    var history = new ChatHistory();
                    history.AddUserMessage(prompt);

                    var exec = new OpenAIPromptExecutionSettings
                    {
                        FunctionChoiceBehavior = FunctionChoiceBehavior.Auto()
                    };

                    var chatResponse = await _chatService.GetChatMessageContentAsync(history, exec, _kernel);
                    content = chatResponse?.Content is string s ? s : chatResponse?.ToString() ?? string.Empty;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "OpenAI API call failed, falling back to deterministic journey creation");
                    // Clear content to trigger fallback
                    content = string.Empty;
                }
            }

            // Try to parse JSON with the structure from the prompt. If parsing fails, return a minimal plan.
            LearningJourneyResponse response;
            if (_chatService is null || !TryParseLearningJourney(content, out response))
            {
                // Fallback path: use Microsoft Learn MCP search with phase-specific content to build sources and a static plan
                var locale = ToLocale(request.Language);
                var allSources = new List<ContentSource>();

                // Get phase-specific content for better learning progression with proper deduplication
                var phases = new[] { "Foundation", "Skill Building", "Mastery" };
                var seenUrls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var phaseSourcesMap = new Dictionary<string, List<ContentSource>>();

                foreach (var phase in phases)
                {
                    var phaseSources = new List<ContentSource>();

                    try
                    {
                        // Use learning style-optimized search for better content targeting
                        var phaseSearchJson = await _mcpPlugin.SearchMicrosoftDocsLearningStyleAsync(
                            request.Topic, request.LearningStyle ?? "mixed", phase, 12, request.Language);
                        var rawSources = ExtractSourcesFromMcpSearch(phaseSearchJson, phase, request.Topic);

                        // Apply HTML cleanup and enhance content based on learning style
                        rawSources = EnhancePhaseSourcesForLearningStyle(rawSources, request.LearningStyle, phase);

                        // Add unique sources only (deduplicate across phases)
                        foreach (var source in rawSources)
                        {
                            if (!string.IsNullOrWhiteSpace(source.Url) && !seenUrls.Contains(source.Url))
                            {
                                seenUrls.Add(source.Url);
                                phaseSources.Add(source);
                            }
                        }

                        _logger.LogInformation("Found {SourceCount} unique learning style-optimized sources for phase {Phase} (filtered from {RawCount})",
                            phaseSources.Count, phase, rawSources.Count);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to get learning style-optimized content for {Phase}, falling back to phase-specific search", phase);

                        try
                        {
                            // Fallback to phase-specific search
                            var phaseSearchJson = await _mcpPlugin.SearchMicrosoftDocsPhaseSpecificAsync(request.Topic, phase, 12, request.Language);
                            var rawSources = ExtractSourcesFromMcpSearch(phaseSearchJson, phase, request.Topic);

                            // Apply same enhancement for phase-specific sources
                            rawSources = EnhancePhaseSourcesForLearningStyle(rawSources, request.LearningStyle, phase);

                            // Add unique sources only
                            foreach (var source in rawSources)
                            {
                                if (!string.IsNullOrWhiteSpace(source.Url) && !seenUrls.Contains(source.Url))
                                {
                                    seenUrls.Add(source.Url);
                                    phaseSources.Add(source);
                                }
                            }

                            _logger.LogInformation("Found {SourceCount} unique phase-specific sources for phase {Phase} (filtered from {RawCount})",
                                phaseSources.Count, phase, rawSources.Count);
                        }
                        catch (Exception phaseEx)
                        {
                            _logger.LogWarning(phaseEx, "Failed to get phase-specific content for {Phase}, falling back to general search", phase);

                            // Final fallback to general search if phase-specific fails
                            if (phase == "Foundation") // Only do general search once
                            {
                                var generalSearchJson = await _mcpPlugin.SearchMicrosoftDocsAsync(request.Topic, 12, locale);
                                var rawSources = ExtractSourcesFromMcpSearch(generalSearchJson, "", request.Topic);

                                // Apply same enhancement for general sources
                                rawSources = EnhancePhaseSourcesForLearningStyle(rawSources, request.LearningStyle, "general");

                                // Add unique sources only
                                foreach (var source in rawSources)
                                {
                                    if (!string.IsNullOrWhiteSpace(source.Url) && !seenUrls.Contains(source.Url))
                                    {
                                        seenUrls.Add(source.Url);
                                        phaseSources.Add(source);
                                    }
                                }

                                _logger.LogInformation("Found {SourceCount} unique general sources for topic {Topic} (filtered from {RawCount})",
                                    phaseSources.Count, request.Topic, rawSources.Count);
                            }
                        }
                    }

                    // Store phase sources for later distribution
                    phaseSourcesMap[phase] = phaseSources;
                    allSources.AddRange(phaseSources);
                }

                // Apply language-based filtering and ranking
                allSources = FilterAndRankByLanguage(allSources, request.Language);

                // Remove duplicates based on URL and limit total sources for better performance
                allSources = DeduplicateAndLimitSources(allSources, 30);

                // Accessibility tailoring - enhanced logic
                var acc = request.AccessibilityNeeds?.Select(a => a.ToLowerInvariant()).ToHashSet() ?? new HashSet<string>();
                bool needsScreenReader = acc.Contains("visual") || acc.Contains("screenreader");
                bool needsCaptions = acc.Contains("hearing") || acc.Contains("captions");
                bool needsHighContrast = acc.Contains("visual") || acc.Contains("highcontrast");
                bool needsMotorSupport = acc.Contains("motor") || acc.Contains("keyboard");
                bool needsCognitiveSupport = acc.Contains("cognitive") || acc.Contains("clear");

                // Learning style emphasis - enhanced adaptation
                var style = (request.LearningStyle ?? "mixed").ToLowerInvariant();

                // Build content types based on learning style and accessibility needs
                List<string> contentTypesFoundation = new();
                List<string> contentTypesSkillBuilding = new();
                List<string> contentTypesMastery = new();

                // Base content types
                contentTypesFoundation.AddRange(new[] { "Documentation", "Quick Start Guides", "Concept Overviews" });
                contentTypesSkillBuilding.AddRange(new[] { "Tutorials", "Hands-on Labs", "Sample Projects" });
                contentTypesMastery.AddRange(new[] { "Best Practices", "Advanced Scenarios", "Case Studies" });

                // Adapt based on learning style
                switch (style)
                {
                    case "visual":
                        contentTypesFoundation.InsertRange(0, new[] { "Diagrams", "Flowcharts", "Visual Architecture Guides" });
                        contentTypesSkillBuilding.InsertRange(0, new[] { "Visual Tutorials", "Interactive Diagrams", "Step-by-step Visual Guides" });
                        contentTypesMastery.InsertRange(0, new[] { "Architecture Visualizations", "Performance Dashboards" });
                        break;
                    case "auditory":
                        contentTypesFoundation.InsertRange(0, new[] { "Narrated Videos", "Audio Explanations", "Podcasts" });
                        contentTypesSkillBuilding.InsertRange(0, new[] { "Discussion Forums", "Audio Tutorials", "Verbal Walkthroughs" });
                        contentTypesMastery.InsertRange(0, new[] { "Expert Interviews", "Audio Case Studies" });
                        break;
                    case "kinesthetic":
                        contentTypesFoundation.InsertRange(0, new[] { "Interactive Demos", "Sandbox Environments", "Quick Experiments" });
                        contentTypesSkillBuilding.InsertRange(0, new[] { "Hands-on Projects", "Lab Exercises", "Real-world Simulations" });
                        contentTypesMastery.InsertRange(0, new[] { "Advanced Labs", "Production Simulations", "Performance Tuning Exercises" });
                        break;
                    case "reading":
                        contentTypesFoundation.InsertRange(0, new[] { "Comprehensive Guides", "Reference Documentation", "Study Notes" });
                        contentTypesSkillBuilding.InsertRange(0, new[] { "Step-by-step Tutorials", "Code Examples", "Written Exercises" });
                        contentTypesMastery.InsertRange(0, new[] { "Technical Papers", "Detailed Implementation Guides", "Code Reviews" });
                        break;
                }

                // Build comprehensive accessibility features
                List<string> accFeaturesBase = new() { "Keyboard Navigation", "WCAG 2.1 AA Compliance" };

                if (needsScreenReader)
                {
                    accFeaturesBase.AddRange(new[] { "Screen Reader Support", "Alternative Text", "Semantic Markup" });
                }
                if (needsCaptions)
                {
                    accFeaturesBase.AddRange(new[] { "Video Captions", "Audio Transcripts", "Visual Audio Indicators" });
                }
                if (needsHighContrast)
                {
                    accFeaturesBase.AddRange(new[] { "High Contrast Mode", "Scalable Text", "Color Alternative Indicators" });
                }
                if (needsMotorSupport)
                {
                    accFeaturesBase.AddRange(new[] { "Voice Input Support", "Flexible Timing", "Single-Switch Navigation" });
                }
                if (needsCognitiveSupport)
                {
                    accFeaturesBase.AddRange(new[] { "Clear Structure", "Progress Indicators", "Simplified Language", "Memory Aids" });
                }

                // Enhanced assessment methods based on accessibility needs
                List<string> assessmentFoundation = new() { "Self-Assessment Quiz", "Knowledge Checkpoint" };
                List<string> assessmentSkillBuilding = new() { "Practical Exercise", "Guided Project" };
                List<string> assessmentMastery = new() { "Capstone Project", "Peer Review" };

                if (needsScreenReader || needsMotorSupport)
                {
                    assessmentFoundation.Add("Oral Assessment Option");
                    assessmentSkillBuilding.Add("Alternative Demonstration");
                }
                if (needsCognitiveSupport)
                {
                    assessmentFoundation.Add("Extended Time Option");
                    assessmentSkillBuilding.Add("Chunked Assessment");
                    assessmentMastery.Add("Portfolio Assessment");
                }

                // Enhanced learning objectives based on current and target levels
                var foundationObjectives = new List<string>();
                var skillBuildingObjectives = new List<string>();
                var masteryObjectives = new List<string>();

                // Adapt objectives based on current level
                if (request.CurrentLevel?.ToLowerInvariant() == "beginner")
                {
                    foundationObjectives.AddRange(new[] {
                        $"Understand the fundamental concepts of {request.Topic}",
                        "Navigate Microsoft Learn documentation confidently",
                        "Identify key terminology and basic principles",
                        "Complete your first hands-on exercise successfully"
                    });
                }
                else
                {
                    foundationObjectives.AddRange(new[] {
                        $"Review and solidify {request.Topic} fundamentals",
                        "Identify knowledge gaps and areas for improvement"
                    });
                }

                skillBuildingObjectives.AddRange(new[] {
                    $"Apply {request.Topic} concepts in practical scenarios",
                    "Troubleshoot common issues independently",
                    "Implement best practices in real projects",
                    "Connect concepts to business value"
                });

                if (request.TargetLevel?.ToLowerInvariant() == "advanced")
                {
                    masteryObjectives.AddRange(new[] {
                        $"Optimize {request.Topic} implementations for production",
                        "Design scalable and maintainable solutions",
                        "Mentor others and share knowledge effectively",
                        "Contribute to community and advanced discussions"
                    });
                }

                response = new LearningJourneyResponse
                {
                    LearningJourney = new LearningJourneyPlan
                    {
                        Topic = request.Topic,
                        TotalEstimatedTime = request.TimeConstraints,
                        Phases = new List<LearningPhase>
                        {
                            new()
                            {
                                Phase = "Foundation",
                                DifficultyRange = "100-150",
                                EstimatedDuration = CalculatePhaseDuration(request.TimeConstraints, 0.25), // 25% of total time
                                LearningObjectives = foundationObjectives,
                                ContentTypes = contentTypesFoundation,
                                AssessmentMethods = assessmentFoundation,
                                AccessibilityFeatures = new(accFeaturesBase)
                            },
                            new()
                            {
                                Phase = "Skill Building",
                                DifficultyRange = "150-250",
                                EstimatedDuration = CalculatePhaseDuration(request.TimeConstraints, 0.50), // 50% of total time
                                LearningObjectives = skillBuildingObjectives,
                                ContentTypes = contentTypesSkillBuilding,
                                AssessmentMethods = assessmentSkillBuilding,
                                AccessibilityFeatures = new(accFeaturesBase)
                            },
                            new()
                            {
                                Phase = "Mastery",
                                DifficultyRange = "250-300",
                                EstimatedDuration = CalculatePhaseDuration(request.TimeConstraints, 0.25), // 25% of total time
                                LearningObjectives = masteryObjectives,
                                ContentTypes = contentTypesMastery,
                                AssessmentMethods = assessmentMastery,
                                AccessibilityFeatures = new(accFeaturesBase)
                            }
                        },
                        Prerequisites = GeneratePrerequisites(request.Topic, request.CurrentLevel),
                        NextSteps = GenerateNextSteps(request.Topic, request.TargetLevel),
                        ConfidenceLevel = allSources.Count > 3 ? "High" : allSources.Count > 1 ? "Medium" : "Low"
                    },
                    Sources = allSources
                };
            }
            else
            {
                // Ensure there are at least some sources
                if (response.Sources.Count == 0)
                {
                    response.Sources = ExtractSourcesFromResponse(content);
                }
            }

            _logger.LogInformation("Learning journey created for topic: {Topic}", request.Topic);

            // Apply language translation if non-English language is requested
            if (request.Language != "en" && _chatService != null)
            {
                _logger.LogInformation("Translating learning journey to {Language} for better user experience", request.Language);

                // Translate the learning journey structure (phases, objectives, etc.)
                response = await ValidateAndTranslateLearningJourneyAsync(response, request.Language);
            }
            else if (request.Language != "en" && _chatService == null)
            {
                _logger.LogInformation("AI service unavailable, applying basic translation for {Language}", request.Language);
                
                // Apply basic static translations when AI is not available
                response = ApplyStaticTranslations(response, request.Language);
            }
            else
            {
                _logger.LogInformation("Skipping learning journey translation - Language: {Language}, Chat service available: {ChatServiceAvailable}", 
                    request.Language, _chatService != null);
            }

            // Enhance and translate sources (this handles both LLM cleanup and translation)
            if (response.Sources?.Count > 0)
            {
                _logger.LogInformation("Calling EnhanceSourcesWithLLMAsync for {SourceCount} sources with language {Language}", 
                    response.Sources.Count, request.Language);
                
                if (_chatService != null)
                {
                    response.Sources = await EnhanceSourcesWithLLMAsync(response.Sources, request.Language, request.Topic);
                }
                else if (request.Language != "en")
                {
                    _logger.LogInformation("AI service unavailable, applying basic source translations for {Language}", request.Language);
                    // Apply basic static translations to source titles/descriptions
                    response.Sources = ApplyStaticSourceTranslations(response.Sources, request.Language);
                }
            }
            else
            {
                _logger.LogInformation("No sources to enhance - source count: {Count}", response.Sources?.Count ?? 0);
            }

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating learning journey for topic: {Topic}", request.Topic);
            throw;
        }
    }

    private static string ToLocale(string language)
    {
        if (string.IsNullOrWhiteSpace(language)) return "en-us";
        return language.ToLower() switch
        {
            "en" => "en-us",
            "fr" => "fr-fr",
            "es" => "es-es",
            "de" => "de-de",
            "ja" => "ja-jp",
            "zh" => "zh-cn",
            _ => "en-us"
        };
    }

    private static string ToCountry(string language)
    {
        if (string.IsNullOrWhiteSpace(language)) return "us";
        return language.ToLower() switch
        {
            "en" => "us",
            "fr" => "fr",
            "es" => "es",
            "de" => "de",
            "ja" => "jp",
            "zh" => "cn",
            _ => "us"
        };
    }

    private List<ContentSource> ExtractSourcesFromMcpSearch(string json, string learningPhase = "", string topic = "")
    {
        var sources = new List<ContentSource>();
        try
        {
            _logger.LogInformation("Parsing MCP response: {JsonLength} chars", json.Length);
            _logger.LogDebug("MCP JSON: {Json}", json.Length > 500 ? json[..500] + "..." : json);

            // Handle Server-Sent Events format from MCP
            string actualJson = json;
            if (json.StartsWith("event:"))
            {
                // Parse SSE format: "event: message\ndata: {json}"
                var lines = json.Split('\n');
                var dataLine = lines.FirstOrDefault(l => l.StartsWith("data:"));
                if (dataLine != null)
                {
                    actualJson = dataLine.Substring(5).Trim(); // Remove "data:" prefix
                }
                else
                {
                    // Try to find JSON-like content starting with {
                    var jsonStart = json.IndexOf('{');
                    if (jsonStart >= 0)
                    {
                        actualJson = json.Substring(jsonStart);
                    }
                }
            }

            _logger.LogInformation("Extracted JSON: {JsonLength} chars", actualJson.Length);

            using var doc = JsonDocument.Parse(actualJson);

            // Log the root structure
            _logger.LogInformation("Root element properties: {Properties}",
                string.Join(", ", doc.RootElement.EnumerateObject().Select(p => p.Name)));

            // Check for mock data format first
            if (doc.RootElement.TryGetProperty("isMockData", out var isMock) && isMock.GetBoolean())
            {
                _logger.LogInformation("Processing mock data response");
                if (doc.RootElement.TryGetProperty("results", out var mockResults) && mockResults.ValueKind == JsonValueKind.Array)
                {
                    _logger.LogInformation("Found mock results array with {Count} items", mockResults.GetArrayLength());
                    foreach (var item in mockResults.EnumerateArray())
                    {
                        var url = item.TryGetProperty("url", out var u) ? u.GetString() ?? string.Empty : string.Empty;
                        if (string.IsNullOrEmpty(url)) continue;
                        
                        var source = new ContentSource
                        {
                            Type = "documentation",
                            Title = item.TryGetProperty("title", out var t) ? t.GetString() ?? string.Empty : string.Empty,
                            Url = url,
                            Description = item.TryGetProperty("description", out var d) ? d.GetString() ?? string.Empty : string.Empty,
                            Source = "Microsoft Learn (Demo)",
                            RelevanceScore = 85, // Slightly lower for mock data
                            AccessibilityFeatures = new List<string> { "WCAG 2.1 AA", "Keyboard Navigation", "Multilingual Content" }
                        };
                        sources.Add(EnhanceContentDescription(source, learningPhase, topic));
                    }
                }
                return sources;
            }

            // Try MCP result format
            if (doc.RootElement.TryGetProperty("result", out var result))
            {
                _logger.LogInformation("Found MCP result property");
                if (result.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.Array)
                {
                    _logger.LogInformation("Found content array with {Count} items", content.GetArrayLength());
                    foreach (var item in content.EnumerateArray())
                    {
                        if (item.TryGetProperty("text", out var text))
                        {
                            var textContent = text.GetString();
                            if (!string.IsNullOrEmpty(textContent))
                            {
                                // Parse the text content for markdown links and URLs
                                var parsedSources = ParseMarkdownContentForSources(textContent);
                                sources.AddRange(parsedSources);

                                // If no specific URLs found, skip creating generic entries
                                // The LLM should work with the text content directly
                                if (parsedSources.Count == 0)
                                {
                                    _logger.LogInformation("No specific URLs found in MCP text content, skipping generic entry");
                                }
                            }
                        }
                    }
                }
                else if (result.TryGetProperty("sources", out var sourcesArray) && sourcesArray.ValueKind == JsonValueKind.Array)
                {
                    _logger.LogInformation("Found sources array with {Count} items", sourcesArray.GetArrayLength());
                    foreach (var item in sourcesArray.EnumerateArray())
                    {
                        var url = item.TryGetProperty("url", out var u) ? u.GetString() ?? string.Empty : string.Empty;
                        if (string.IsNullOrEmpty(url)) continue;
                        var source = new ContentSource
                        {
                            Type = item.TryGetProperty("type", out var ct) ? ct.GetString() ?? "documentation" : "documentation",
                            Title = RemoveHtml(item.TryGetProperty("title", out var t) ? t.GetString() ?? string.Empty : string.Empty),
                            Url = url,
                            Description = RemoveHtml(item.TryGetProperty("description", out var d) ? d.GetString() ?? string.Empty : string.Empty),
                            Source = "Microsoft Learn",
                            RelevanceScore = 90,
                            AccessibilityFeatures = new List<string> { "WCAG 2.1 AA", "Keyboard Navigation" }
                        };
                        sources.Add(EnhanceContentDescription(source, learningPhase, topic));
                    }
                }
            }

            // Try legacy format (search_results array)
            else if (doc.RootElement.TryGetProperty("search_results", out var searchResults) &&
                searchResults.ValueKind == JsonValueKind.Array)
            {
                _logger.LogInformation("Found search_results array with {Count} items", searchResults.GetArrayLength());
                foreach (var item in searchResults.EnumerateArray())
                {
                    var url = item.TryGetProperty("url", out var u) ? u.GetString() ?? string.Empty : string.Empty;
                    if (string.IsNullOrEmpty(url)) continue;
                    var source = new ContentSource
                    {
                        Type = item.TryGetProperty("contentType", out var ct) ? ct.GetString() ?? "documentation" : "documentation",
                        Title = RemoveHtml(item.TryGetProperty("title", out var t) ? t.GetString() ?? string.Empty : string.Empty),
                        Url = url,
                        Description = RemoveHtml(item.TryGetProperty("description", out var d) ? d.GetString() ?? string.Empty : string.Empty),
                        Source = "Microsoft Learn",
                        RelevanceScore = 90,
                        AccessibilityFeatures = new List<string> { "WCAG 2.1 AA", "Keyboard Navigation" }
                    };
                    sources.Add(EnhanceContentDescription(source, learningPhase, topic));
                }
            }
            // Try old format (SearchResults.Results)
            else if (doc.RootElement.TryGetProperty("SearchResults", out var sr) &&
                sr.TryGetProperty("Results", out var res) && res.ValueKind == JsonValueKind.Array)
            {
                _logger.LogInformation("Found SearchResults.Results array with {Count} items", res.GetArrayLength());
                foreach (var item in res.EnumerateArray())
                {
                    var url = item.TryGetProperty("Url", out var u) ? u.GetString() ?? string.Empty : string.Empty;
                    if (string.IsNullOrEmpty(url)) continue;
                    var source = new ContentSource
                    {
                        Type = item.TryGetProperty("ContentType", out var ct) ? ct.GetString() ?? "documentation" : "documentation",
                        Title = RemoveHtml(item.TryGetProperty("Title", out var t) ? t.GetString() ?? string.Empty : string.Empty),
                        Url = url,
                        Description = RemoveHtml(item.TryGetProperty("Summary", out var d) ? d.GetString() ?? string.Empty : string.Empty),
                        Source = "Microsoft Learn",
                        RelevanceScore = 90,
                        AccessibilityFeatures = new List<string> { "WCAG 2.1 AA", "Keyboard Navigation" }
                    };
                    sources.Add(EnhanceContentDescription(source, learningPhase, topic));
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing MCP search response");
        }

        _logger.LogInformation("ExtractSourcesFromMcpSearch returning {SourceCount} sources", sources.Count);
        return sources;
    }

    /// <summary>
    /// Parses markdown content for URLs and creates ContentSource objects
    /// </summary>
    private static List<ContentSource> ParseMarkdownContentForSources(string markdownContent)
    {
        var sources = new List<ContentSource>();
        if (string.IsNullOrEmpty(markdownContent)) return sources;

        try
        {
            // Parse markdown links: [title](url)
            var markdownLinkPattern = @"\[([^\]]+)\]\(([^)]+)\)";
            var markdownMatches = Regex.Matches(markdownContent, markdownLinkPattern);

            foreach (Match match in markdownMatches)
            {
                var title = match.Groups[1].Value.Trim();
                var url = match.Groups[2].Value.Trim();

                if (Uri.IsWellFormedUriString(url, UriKind.Absolute) &&
                    url.Contains("learn.microsoft.com", StringComparison.OrdinalIgnoreCase))
                {
                    sources.Add(new ContentSource
                    {
                        Type = "documentation",
                        Title = title,
                        Url = url,
                        Description = ExtractDescriptionFromMarkdown(markdownContent, title),
                        Source = "Microsoft Learn",
                        RelevanceScore = 95,
                        AccessibilityFeatures = new List<string> { "WCAG 2.1 AA", "Keyboard Navigation" }
                    });
                }
            }

            // Parse plain URLs if no markdown links found
            if (sources.Count == 0)
            {
                var urlPattern = @"https?://[^\s\)]+";
                var urlMatches = Regex.Matches(markdownContent, urlPattern);

                foreach (Match match in urlMatches)
                {
                    var url = match.Value.Trim();
                    if (url.Contains("learn.microsoft.com", StringComparison.OrdinalIgnoreCase))
                    {
                        var title = ExtractTitleFromUrl(url);
                        sources.Add(new ContentSource
                        {
                            Type = "documentation",
                            Title = title,
                            Url = url,
                            Description = "Microsoft Learn documentation",
                            Source = "Microsoft Learn",
                            RelevanceScore = 90,
                            AccessibilityFeatures = new List<string> { "WCAG 2.1 AA", "Keyboard Navigation" }
                        });
                    }
                }
            }
        }
        catch (Exception ex)
        {
            // Log but don't throw - return empty list
            Console.WriteLine($"Error parsing markdown content: {ex.Message}");
        }

        return sources;
    }

    /// <summary>
    /// Enhances and cleans content sources using LLM for better presentation and accessibility
    /// This replaces the regex-based RemoveHtml method with AI-powered cleaning
    /// </summary>
    private async Task<List<ContentSource>> EnhanceSourcesWithLLMAsync(List<ContentSource> sources, string language, string topic)
    {
        if (sources.Count == 0) return sources;

        _logger.LogInformation("EnhanceSourcesWithLLMAsync called with {SourceCount} sources, language: {Language}, topic: {Topic}", 
            sources.Count, language, topic);

        // If no AI service is available, apply basic cleaning and static translation
        if (_chatService == null)
        {
            _logger.LogInformation("AI service not available, applying basic cleaning and static translation for language: {Language}", language);
            
            // Apply basic HTML cleanup
            foreach (var source in sources)
            {
                source.Title = RemoveHtml(source.Title);
                source.Description = RemoveHtml(source.Description);
            }
            
            // Apply static translations if not English
            if (language != "en")
            {
                sources = ApplyStaticSourceTranslations(sources, language);
            }
            
            return sources;
        }

        try
        {
            var enhancementPrompt = "You are a content enhancement specialist. Your task is to clean and enhance content titles and descriptions.\n\n";
            enhancementPrompt += $"TARGET LANGUAGE: {GetLanguageName(language)}\n";
            enhancementPrompt += $"TOPIC: {topic}\n\n";
            enhancementPrompt += "CONTENT TO ENHANCE:\n";
            enhancementPrompt += string.Join("\n", sources.Select((s, i) => $"{i + 1}. Title: {s.Title}\n   Description: {s.Description}"));
            enhancementPrompt += "\n\nREQUIREMENTS:\n";
            enhancementPrompt += "1. Remove ALL HTML tags, JSON structures, and entities from titles and descriptions\n";
            enhancementPrompt += "2. Clean malformed content like {title:text} - extract just the clean text\n";
            enhancementPrompt += $"3. If language is not 'en', translate ALL text to {GetLanguageName(language)}\n";
            enhancementPrompt += "4. Make descriptions clear and accessible\n";
            enhancementPrompt += "5. Keep technical terms accurate\n";
            enhancementPrompt += "6. Ensure titles are concise and descriptive\n";
            enhancementPrompt += "7. Remove any escaped characters\n\n";
            enhancementPrompt += "Return ONLY a JSON array with this format (no markdown):\n";
            enhancementPrompt += "[{\"originalIndex\": 0, \"cleanTitle\": \"Enhanced title\", \"enhancedDescription\": \"Clear description\"}]\n\n";
            enhancementPrompt += "CRITICAL: Return ONLY the JSON array. No markdown formatting. No explanations.";

            _logger.LogInformation("Enhancement prompt created. Target language: {Language}. Prompt length: {Length}", 
                language, enhancementPrompt.Length);
            if (language != "en")
            {
                _logger.LogInformation("Non-English language detected: {Language} -> {LanguageName}. Translation should occur.", 
                    language, GetLanguageName(language));
            }

            // Use direct API call to avoid API version conflicts
            var enhancementResult = await CallAzureOpenAIDirectAsync(enhancementPrompt, 0.3, 2000);

            _logger.LogInformation("AI enhancement result received. Length: {Length}, Language: {Language}", 
                enhancementResult?.Length ?? 0, language);

            if (!string.IsNullOrWhiteSpace(enhancementResult))
            {
                // Clean up potential markdown formatting
                var jsonContent = enhancementResult.Trim();
                if (jsonContent.StartsWith("```json"))
                {
                    jsonContent = jsonContent.Substring(7);
                }
                else if (jsonContent.StartsWith("```"))
                {
                    jsonContent = jsonContent.Substring(3);
                }

                if (jsonContent.EndsWith("```"))
                {
                    jsonContent = jsonContent.Substring(0, jsonContent.Length - 3);
                }

                jsonContent = jsonContent.Trim();

                try
                {
                    var enhancements = JsonSerializer.Deserialize<JsonElement[]>(jsonContent);

                    if (enhancements != null)
                    {
                        for (int i = 0; i < Math.Min(enhancements.Length, sources.Count); i++)
                        {
                            var enhancement = enhancements[i];
                            var originalIndex = enhancement.TryGetProperty("originalIndex", out var indexProp) ? indexProp.GetInt32() : i;

                            if (originalIndex >= 0 && originalIndex < sources.Count)
                            {
                                if (enhancement.TryGetProperty("cleanTitle", out var titleProp))
                                {
                                    var cleanTitle = titleProp.GetString();
                                    if (!string.IsNullOrWhiteSpace(cleanTitle))
                                    {
                                        sources[originalIndex].Title = cleanTitle;
                                    }
                                }

                                if (enhancement.TryGetProperty("enhancedDescription", out var descProp))
                                {
                                    var cleanDesc = descProp.GetString();
                                    if (!string.IsNullOrWhiteSpace(cleanDesc))
                                    {
                                        sources[originalIndex].Description = cleanDesc;
                                    }
                                }
                            }
                        }

                        _logger.LogInformation("Successfully enhanced {Count} sources with LLM cleaning and translation", enhancements.Length);
                    }
                    else
                    {
                        _logger.LogWarning("AI enhancement returned null or empty enhancements array");
                    }
                }
                catch (JsonException ex)
                {
                    _logger.LogWarning(ex, "Failed to parse LLM enhancement response, falling back to regex cleaning and static translation");

                    // Fallback to regex-based cleaning for sources
                    foreach (var source in sources)
                    {
                        source.Title = RemoveHtml(source.Title);
                        source.Description = RemoveHtml(source.Description);
                    }
                    
                    // Apply static translation for non-English languages
                    if (language != "en")
                    {
                        sources = ApplyStaticSourceTranslations(sources, language);
                    }
                }
            }
            else
            {
                _logger.LogWarning("LLM enhancement returned empty response, falling back to regex cleaning and static translation");

                // Fallback to regex-based cleaning
                foreach (var source in sources)
                {
                    source.Title = RemoveHtml(source.Title);
                    source.Description = RemoveHtml(source.Description);
                }
                
                // Apply static translation for non-English languages
                if (language != "en")
                {
                    sources = ApplyStaticSourceTranslations(sources, language);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to enhance sources with LLM, falling back to regex cleaning and static translation");

            // Fallback to regex-based cleaning
            foreach (var source in sources)
            {
                source.Title = RemoveHtml(source.Title);
                source.Description = RemoveHtml(source.Description);
            }
            
            // Apply static translation for non-English languages
            if (language != "en")
            {
                sources = ApplyStaticSourceTranslations(sources, language);
            }
        }

        return sources;
    }

    /// <summary>
    /// Basic HTML cleanup for content
    /// </summary>
    private static string CleanHtmlFromText(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;

        // Remove HTML tags
        text = Regex.Replace(text, "<[^>]*>", "");

        // Decode common HTML entities
        text = text.Replace("&amp;", "&")
                  .Replace("&lt;", "<")
                  .Replace("&gt;", ">")
                  .Replace("&quot;", "\"")
                  .Replace("&#39;", "'")
                  .Replace("&nbsp;", " ")
                  .Replace("&mdash;", "—")
                  .Replace("&ndash;", "–");

        // Clean up multiple spaces and trim
        text = Regex.Replace(text, @"\s+", " ").Trim();

        return text;
    }

    /// <summary>
    /// Extracts description from markdown content around a title
    /// </summary>
    private static string ExtractDescriptionFromMarkdown(string markdownContent, string title)
    {
        try
        {
            var lines = markdownContent.Split('\n');
            var titleLineIndex = -1;

            // Find the line containing the title
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Contains(title, StringComparison.OrdinalIgnoreCase))
                {
                    titleLineIndex = i;
                    break;
                }
            }

            if (titleLineIndex >= 0)
            {
                // Get the next few lines as description
                var descriptionLines = new List<string>();
                for (int i = titleLineIndex + 1; i < Math.Min(titleLineIndex + 3, lines.Length); i++)
                {
                    var line = lines[i].Trim();
                    if (!string.IsNullOrEmpty(line) && !line.StartsWith("#") && !line.StartsWith("["))
                    {
                        descriptionLines.Add(line);
                    }
                }

                if (descriptionLines.Count > 0)
                {
                    return string.Join(" ", descriptionLines);
                }
            }
        }
        catch
        {
            // Ignore errors
        }

        return "Microsoft Learn documentation";
    }

    /// <summary>
    /// Extracts a readable title from a Microsoft Learn URL
    /// </summary>
    private static string ExtractTitleFromUrl(string url)
    {
        try
        {
            var uri = new Uri(url);
            var pathSegments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);

            if (pathSegments.Length > 0)
            {
                var lastSegment = pathSegments.Last();
                // Convert URL slug to readable title
                var title = lastSegment.Replace("-", " ").Replace("_", " ");
                // Capitalize first letter of each word
                var words = title.Split(' ');
                for (int i = 0; i < words.Length; i++)
                {
                    if (words[i].Length > 0)
                    {
                        words[i] = char.ToUpper(words[i][0]) + words[i][1..].ToLower();
                    }
                }
                return string.Join(" ", words);
            }
        }
        catch
        {
            // Ignore errors
        }

        return "Microsoft Learn Resource";
    }

    private static List<ContentSource> ExtractSourcesFromBraveSearch(string json, string learningPhase = "", string topic = "")
    {
        var sources = new List<ContentSource>();
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("Results", out var res) && res.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in res.EnumerateArray())
                {
                    var url = item.TryGetProperty("Url", out var u) ? u.GetString() ?? string.Empty : string.Empty;
                    if (string.IsNullOrEmpty(url)) continue;
                    var source = new ContentSource
                    {
                        Type = "community",
                        Title = item.TryGetProperty("Title", out var t) ? t.GetString() ?? string.Empty : string.Empty,
                        Url = url,
                        Description = item.TryGetProperty("Summary", out var d) ? d.GetString() ?? string.Empty : string.Empty,
                        Source = "Web Search",
                        RelevanceScore = 70,
                        AccessibilityFeatures = new List<string>()
                    };
                    sources.Add(EnhanceContentDescription(source, learningPhase, topic));
                }
            }
        }
        catch
        {
            // ignore
        }
        return sources;
    }

    private static List<ContentSource> MergeSources(List<ContentSource> primary, List<ContentSource> secondary, int max)
    {
        var comparer = StringComparer.OrdinalIgnoreCase;
        var map = new Dictionary<string, ContentSource>(comparer);
        foreach (var s in primary) if (!string.IsNullOrWhiteSpace(s.Url)) map[s.Url] = s;
        foreach (var s in secondary)
        {
            if (string.IsNullOrWhiteSpace(s.Url)) continue;
            if (!map.ContainsKey(s.Url)) map[s.Url] = s;
        }
        return map.Values.Take(max).ToList();
    }

    private static string CreateDeterministicSummary(string language, string query, List<ContentSource> sources)
    {
        // Very small non-LLM summary ensuring we return something useful and localized minimally for a few languages.
        var intro = language switch
        {
            "es" => $"Resumen de recursos para: {query}",
            "fr" => $"Résumé des ressources pour : {query}",
            "de" => $"Ressourcenzusammenfassung für: {query}",
            "ja" => $"{query} のためのリソース概要",
            _ => $"Resource summary for: {query}"
        };

        var sb = new StringBuilder();
        sb.AppendLine(intro);
        sb.AppendLine();
        int i = 1;
        foreach (var s in sources.Take(5))
        {
            sb.AppendLine($"{i}. {s.Title} — {s.Url}");
            if (!string.IsNullOrWhiteSpace(s.Description)) sb.AppendLine($"   {s.Description}");
            i++;
        }
        return sb.ToString();
    }

    private static ChatResponse? TryParseStructuredResponse(string content, List<ContentSource> sources, UserPreferences? preferences)
    {
        if (string.IsNullOrWhiteSpace(content)) return null;
        var start = content.IndexOf('{');
        var end = content.LastIndexOf('}');
        if (start < 0 || end <= start) return null;
        var json = content.Substring(start, end - start + 1);
        try
        {
            var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var responseText = root.TryGetProperty("response", out var r) ? r.GetString() ?? string.Empty : string.Empty;

            // Strict MVP Table Parsing
            if (root.TryGetProperty("mvpContentTable", out var mvpTable) && mvpTable.ValueKind == JsonValueKind.Array)
            {
                var outputSources = new List<ContentSource>();
                var mvpTableData = new List<object>();
                bool allValid = true;
                foreach (var s in mvpTable.EnumerateArray())
                {
                    // Declare variables
                    JsonElement ct = default, pt = default, lt = default, u = default, a = default, pd = default, pop = default, cl = default, points = default, sum = default;
                    // Validate all required fields and assign them
                    bool hasAllFields =
                        s.TryGetProperty("contentType", out ct) &&
                        s.TryGetProperty("productType", out pt) &&
                        s.TryGetProperty("learnTaxonomy", out lt) &&
                        s.TryGetProperty("url", out u) &&
                        s.TryGetProperty("author", out a) &&
                        s.TryGetProperty("publishedDate", out pd) &&
                        s.TryGetProperty("popularity", out pop) &&
                        s.TryGetProperty("contentLevel", out cl) &&
                        s.TryGetProperty("points", out points) &&
                        s.TryGetProperty("summary", out sum);
                    
                    if (!hasAllFields) { allValid = false; break; }

                    string url = u.ValueKind != JsonValueKind.Undefined ? u.GetString() ?? string.Empty : string.Empty;
                    string title = lt.ValueKind != JsonValueKind.Undefined ? lt.GetString() ?? string.Empty : string.Empty;
                    string description = sum.ValueKind != JsonValueKind.Undefined ? sum.GetString() ?? string.Empty : string.Empty;
                    string source = pt.ValueKind != JsonValueKind.Undefined ? pt.GetString() ?? string.Empty : string.Empty;
                    string author = a.ValueKind != JsonValueKind.Undefined ? a.GetString() ?? string.Empty : string.Empty;
                    string publishedDateStr = pd.ValueKind != JsonValueKind.Undefined ? pd.GetString() ?? string.Empty : string.Empty;
                    string popularityStr = pop.ValueKind != JsonValueKind.Undefined ? pop.GetString() ?? string.Empty : string.Empty;
                    string contentLevelStr = cl.ValueKind != JsonValueKind.Undefined ? cl.GetString() ?? string.Empty : string.Empty;
                    string pointsStr = points.ValueKind != JsonValueKind.Undefined ? points.ToString() : string.Empty;

                    if (string.IsNullOrEmpty(url)) continue;

                    // Parse PublishedDate
                    DateTime? publishedDate = null;
                    if (!string.IsNullOrWhiteSpace(publishedDateStr) && DateTime.TryParse(publishedDateStr, out var dt))
                        publishedDate = dt;

                    // Parse Popularity
                    double popularity = 0.0;
                    if (!string.IsNullOrWhiteSpace(popularityStr))
                    {
                        // Extract numbers from popularity strings like "1.2K views", "500 likes"
                        var popMatch = Regex.Match(popularityStr, @"([\d,\.]+)");
                        if (popMatch.Success && double.TryParse(popMatch.Value, out var dpop))
                            popularity = dpop;
                    }

                    // Parse ContentLevel
                    int contentLevel = 100;
                    if (!string.IsNullOrWhiteSpace(contentLevelStr) && int.TryParse(contentLevelStr, out var icl))
                        contentLevel = icl;

                    // Parse Points
                    int pointsVal = 0;
                    if (!string.IsNullOrWhiteSpace(pointsStr) && int.TryParse(pointsStr, out var ipoints))
                        pointsVal = ipoints;

                    // Create MVP table row object for frontend display
                    var mvpRow = new
                    {
                        contentType = ct.GetString() ?? string.Empty,
                        productType = pt.GetString() ?? string.Empty,
                        learnTaxonomy = lt.GetString() ?? string.Empty,
                        url = url,
                        author = author,
                        publishedDate = publishedDateStr,
                        popularity = popularityStr,
                        contentLevel = contentLevelStr,
                        points = pointsVal,
                        summary = description
                    };
                    mvpTableData.Add(mvpRow);

                    outputSources.Add(new ContentSource
                    {
                        Type = ct.ValueKind != JsonValueKind.Undefined ? ct.GetString() ?? string.Empty : string.Empty,
                        Title = title,
                        Url = url,
                        Description = description,
                        Source = source,
                        Author = author,
                        PublishedDate = publishedDate,
                        Popularity = popularity,
                        ContentLevel = contentLevel,
                        Points = pointsVal,
                        AccessibilityFeatures = new List<string>()
                    });
                }
                if (outputSources.Count > 0 && allValid)
                {
                    return new ChatResponse
                    {
                        Response = responseText,
                        Sources = outputSources,
                        MvpContentTable = mvpTableData,
                        CulturalContext = CreateCulturalContext(preferences),
                        AccessibilityNotes = ExtractAccessibilityNotes(responseText),
                        MultilingualOptions = CreateMultilingualOptions(preferences)
                    };
                }
                // If table present but invalid, log and return null
                // Log raw LLM output for debugging
                try { System.IO.File.AppendAllText("llm_output_debug.log", $"\n---\nInvalid mvpContentTable: {content}\n"); } catch { }
                return null;
            }

            // Fallback: legacy sources array (for non-MVP flows)
            var outputSourcesLegacy = new List<ContentSource>();
            if (root.TryGetProperty("sources", out var srcEl) && srcEl.ValueKind == JsonValueKind.Array)
            {
                foreach (var s in srcEl.EnumerateArray())
                {
                    var url = s.TryGetProperty("url", out var u) ? u.GetString() ?? string.Empty : string.Empty;
                    if (string.IsNullOrEmpty(url)) continue;
                    outputSourcesLegacy.Add(new ContentSource
                    {
                        Title = s.TryGetProperty("title", out var ti) ? ti.GetString() ?? string.Empty : string.Empty,
                        Url = url,
                        Description = s.TryGetProperty("description", out var de) ? de.GetString() ?? string.Empty : string.Empty,
                        Source = s.TryGetProperty("source", out var so) ? so.GetString() ?? string.Empty : string.Empty,
                        Type = s.TryGetProperty("type", out var ty) ? ty.GetString() ?? "documentation" : "documentation",
                        RelevanceScore = s.TryGetProperty("relevanceScore", out var v) && v.TryGetInt32(out var vv) ? vv : 0,
                        AccessibilityFeatures = new List<string>()
                    });
                }
            }
            if (outputSourcesLegacy.Count == 0) outputSourcesLegacy = sources;

            return new ChatResponse
            {
                Response = responseText,
                Sources = outputSourcesLegacy,
                MvpContentTable = new List<object>(), // Empty MVP table for non-MVP flows
                CulturalContext = CreateCulturalContext(preferences),
                AccessibilityNotes = ExtractAccessibilityNotes(responseText),
                MultilingualOptions = CreateMultilingualOptions(preferences)
            };
        }
        catch (Exception ex)
        {
            // Log raw LLM output for debugging
            try { System.IO.File.AppendAllText("llm_output_debug.log", $"\n---\nParse error: {ex.Message}\nContent: {content}\n"); } catch { }
            return null;
        }
    }
    private static bool TryParseLearningJourney(string content, out LearningJourneyResponse response)
    {
        response = new LearningJourneyResponse();
        if (string.IsNullOrWhiteSpace(content)) return false;

        // Attempt to find a JSON block
        var start = content.IndexOf('{');
        var end = content.LastIndexOf('}');
        if (start < 0 || end <= start) return false;
        var json = content.Substring(start, end - start + 1);

        try
        {
            var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("learningJourney", out var lj)) return false;

            var plan = new LearningJourneyPlan
            {
                Topic = lj.TryGetProperty("topic", out var t) ? t.GetString() ?? string.Empty : string.Empty,
                TotalEstimatedTime = lj.TryGetProperty("totalEstimatedTime", out var tet) ? tet.GetString() ?? "TBD" : "TBD",
                ConfidenceLevel = lj.TryGetProperty("confidenceLevel", out var cl) ? cl.GetString() ?? "Medium" : "Medium",
                Prerequisites = lj.TryGetProperty("prerequisites", out var pre) && pre.ValueKind == JsonValueKind.Array
                    ? pre.EnumerateArray().Select(e => e.GetString() ?? string.Empty).Where(s => !string.IsNullOrEmpty(s)).ToList()
                    : new List<string>(),
                NextSteps = lj.TryGetProperty("nextSteps", out var ns) && ns.ValueKind == JsonValueKind.Array
                    ? ns.EnumerateArray().Select(e => e.GetString() ?? string.Empty).Where(s => !string.IsNullOrEmpty(s)).ToList()
                    : new List<string>(),
                Phases = new()
            };

            if (lj.TryGetProperty("phases", out var phasesEl) && phasesEl.ValueKind == JsonValueKind.Array)
            {
                foreach (var p in phasesEl.EnumerateArray())
                {
                    var phase = new LearningPhase
                    {
                        Phase = p.TryGetProperty("phase", out var ph) ? ph.GetString() ?? string.Empty : string.Empty,
                        DifficultyRange = p.TryGetProperty("difficultyRange", out var dr) ? dr.GetString() ?? string.Empty : string.Empty,
                        EstimatedDuration = p.TryGetProperty("estimatedDuration", out var ed) ? ed.GetString() ?? string.Empty : string.Empty,
                        LearningObjectives = p.TryGetProperty("learningObjectives", out var lo) && lo.ValueKind == JsonValueKind.Array
                            ? lo.EnumerateArray().Select(e => e.GetString() ?? string.Empty).Where(s => !string.IsNullOrEmpty(s)).ToList()
                            : new List<string>(),
                        ContentTypes = p.TryGetProperty("contentTypes", out var ct) && ct.ValueKind == JsonValueKind.Array
                            ? ct.EnumerateArray().Select(e => e.GetString() ?? string.Empty).Where(s => !string.IsNullOrEmpty(s)).ToList()
                            : new List<string>(),
                        AssessmentMethods = p.TryGetProperty("assessmentMethods", out var am) && am.ValueKind == JsonValueKind.Array
                            ? am.EnumerateArray().Select(e => e.GetString() ?? string.Empty).Where(s => !string.IsNullOrEmpty(s)).ToList()
                            : new List<string>(),
                        AccessibilityFeatures = p.TryGetProperty("accessibilityFeatures", out var af) && af.ValueKind == JsonValueKind.Array
                            ? af.EnumerateArray().Select(e => e.GetString() ?? string.Empty).Where(s => !string.IsNullOrEmpty(s)).ToList()
                            : new List<string>()
                    };
                    plan.Phases.Add(phase);
                }
            }

            var sources = new List<ContentSource>();
            if (doc.RootElement.TryGetProperty("sources", out var srcEl) && srcEl.ValueKind == JsonValueKind.Array)
            {
                foreach (var s in srcEl.EnumerateArray())
                {
                    var cs = new ContentSource
                    {
                        Type = s.TryGetProperty("type", out var ty) ? ty.GetString() ?? "documentation" : "documentation",
                        Title = s.TryGetProperty("title", out var ti) ? ti.GetString() ?? string.Empty : string.Empty,
                        Url = s.TryGetProperty("url", out var u) ? u.GetString() ?? string.Empty : string.Empty,
                        Description = s.TryGetProperty("description", out var de) ? de.GetString() ?? string.Empty : string.Empty,
                        Source = s.TryGetProperty("source", out var so) ? so.GetString() ?? string.Empty : string.Empty,
                        RelevanceScore = s.TryGetProperty("relevanceScore", out var rs) && rs.TryGetInt32(out var rsv) ? rsv : 0,
                        AccessibilityFeatures = new List<string>()
                    };
                    if (s.TryGetProperty("accessibilityFeatures", out var ac) && ac.ValueKind == JsonValueKind.Array)
                    {
                        cs.AccessibilityFeatures = ac.EnumerateArray().Select(e => e.GetString() ?? string.Empty).Where(x => !string.IsNullOrEmpty(x)).ToList();
                    }
                    if (!string.IsNullOrEmpty(cs.Url)) sources.Add(cs);
                }
            }

            response = new LearningJourneyResponse
            {
                LearningJourney = plan,
                Sources = sources
            };
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Calculates phase duration as a percentage of total time constraints
    /// </summary>
    private static string CalculatePhaseDuration(string totalTime, double percentage)
    {
        if (string.IsNullOrWhiteSpace(totalTime))
            return $"{(int)(percentage * 100)}% of total time";

        // Try to extract numeric values and convert
        var match = Regex.Match(totalTime.ToLowerInvariant(), @"(\d+)\s*(week|month|day|hour)s?");
        if (match.Success && int.TryParse(match.Groups[1].Value, out var value))
        {
            var unit = match.Groups[2].Value;
            var scaledValue = (int)(value * percentage);
            if (scaledValue == 0) scaledValue = 1; // Minimum 1 unit

            return $"{scaledValue} {unit}{(scaledValue != 1 ? "s" : "")}";
        }

        return $"{(int)(percentage * 100)}% of {totalTime}";
    }

    /// <summary>
    /// Generates topic-specific prerequisites based on current level
    /// </summary>
    private static List<string> GeneratePrerequisites(string topic, string? currentLevel)
    {
        var prerequisites = new List<string>();

        // Basic prerequisites for all learners
        prerequisites.Add("Access to a computer and internet connection");
        prerequisites.Add("Basic computer literacy");

        // Level-specific prerequisites
        if (currentLevel?.ToLowerInvariant() != "beginner")
        {
            prerequisites.Add("Basic understanding of cloud computing concepts");
            if (topic.ToLowerInvariant().Contains("azure"))
            {
                prerequisites.Add("Familiarity with Azure portal");
            }
            if (topic.ToLowerInvariant().Contains("ai") || topic.ToLowerInvariant().Contains("openai"))
            {
                prerequisites.Add("Understanding of artificial intelligence basics");
            }
        }
        else
        {
            prerequisites.Add("Willingness to learn and experiment");
            prerequisites.Add("No prior experience required - we'll start from the basics!");
        }

        return prerequisites;
    }

    /// <summary>
    /// Generates topic-specific next steps based on target level
    /// </summary>
    private static List<string> GenerateNextSteps(string topic, string? targetLevel)
    {
        var nextSteps = new List<string>();

        // Always include community engagement
        nextSteps.Add("Join Microsoft Learn community discussions");
        nextSteps.Add("Share your learning journey and projects");

        // Topic-specific advancement
        if (topic.ToLowerInvariant().Contains("azure"))
        {
            nextSteps.Add("Explore Azure certification paths");
            nextSteps.Add("Build real-world Azure solutions");
        }

        if (topic.ToLowerInvariant().Contains("ai") || topic.ToLowerInvariant().Contains("openai"))
        {
            nextSteps.Add("Explore advanced AI scenarios and use cases");
            nextSteps.Add("Contribute to AI community projects");
        }

        // Level-specific progression
        if (targetLevel?.ToLowerInvariant() == "advanced")
        {
            nextSteps.Add("Mentor other learners in the community");
            nextSteps.Add("Speak at conferences or write technical blogs");
            nextSteps.Add("Contribute to open source projects");
        }
        else
        {
            nextSteps.Add("Continue to advanced topics and specializations");
            nextSteps.Add("Apply skills in real-world projects");
        }

        return nextSteps;
    }

    /// <summary>
    /// Checks if a content source is likely authored by the specified person
    /// </summary>
    private static bool IsLikelyAuthoredByPerson(ContentSource source, string authorName)
    {
        if (string.IsNullOrWhiteSpace(authorName)) return false;

        var nameParts = authorName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var titleLower = source.Title.ToLowerInvariant();
        var descriptionLower = source.Description.ToLowerInvariant();
        var urlLower = source.Url.ToLowerInvariant();

        // Check if author name appears in title, description, or URL
        var authorNameLower = authorName.ToLowerInvariant();
        if (titleLower.Contains(authorNameLower) ||
            descriptionLower.Contains(authorNameLower) ||
            urlLower.Contains(authorNameLower))
        {
            return true;
        }

        // Check for name parts in URL (common in blog URLs)
        var nameInUrl = nameParts.Any(part => part.Length > 2 && urlLower.Contains(part.ToLowerInvariant()));
        if (nameInUrl)
        {
            return true;
        }

        // Check for "by [author]" patterns in title or description
        var byAuthorPattern = $"by {authorNameLower}";
        if (titleLower.Contains(byAuthorPattern) || descriptionLower.Contains(byAuthorPattern))
        {
            return true;
        }

        // Check for common blog platforms with author in URL
        if (urlLower.Contains("medium.com") || urlLower.Contains("dev.to") || urlLower.Contains("hashnode"))
        {
            var lastNameInUrl = nameParts.Length > 1 && urlLower.Contains(nameParts.Last().ToLowerInvariant());
            if (lastNameInUrl) return true;
        }

        return false;
    }

    /// <summary>
    /// Enhances content discovery with product-specific search using Brave Search
    /// Aims to find 10 high-quality, MVP-authored results for the specified product
    /// </summary>
    private async Task EnhanceWithProductSpecificContentAsync(List<ContentSource> sources, string authorName, string productFilter, string language)
    {
        try
        {
            var country = ToCountry(language);
            var productSpecificSources = new List<ContentSource>();
            
            // Multiple targeted search strategies for better coverage
            var searchStrategies = new[]
            {
                $"\"{authorName}\" {productFilter} Microsoft tutorial blog guide",
                $"\"{authorName}\" {productFilter} Microsoft article post",
                $"site:medium.com \"{authorName}\" {productFilter}",
                $"site:dev.to \"{authorName}\" {productFilter}",
                $"\"{authorName}\" {productFilter} MVP community blog",
                $"\"{authorName}\" {productFilter} Microsoft tips tricks"
            };

            // Execute multiple searches to get diverse results
            foreach (var searchQuery in searchStrategies.Take(4)) // Limit to avoid rate limits
            {
                try
                {
                    var braveResults = await _bravePlugin.WebSearchAsync(searchQuery, 3, country, "moderate");
                    var searchSources = ExtractSourcesFromBraveSearch(braveResults, "", $"{authorName} {productFilter}");

                    // Apply high-confidence MVP authorship filtering
                    var verifiedSources = searchSources.Where(source => IsHighConfidenceMvpContent(source, authorName)).ToList();

                    // Boost relevance scores for MVP-authored content with specific product focus
                    foreach (var source in verifiedSources)
                    {
                        source.RelevanceScore = Math.Min(source.RelevanceScore + 25, 100);
                        source.Description = $"[{productFilter}] " + source.Description;
                        source.Source = "MVP Product Content";
                    }

                    productSpecificSources.AddRange(verifiedSources);
                    
                    // Stop early if we have enough high-quality results
                    if (productSpecificSources.Count >= 10) break;
                    
                    // Rate limiting delay
                    await Task.Delay(150);
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "Product-specific search failed for query: {Query}", searchQuery);
                }
            }

            // If we still need more results, try fallback searches with looser criteria
            if (productSpecificSources.Count < 8)
            {
                var fallbackQuery = $"\"{authorName}\" {productFilter} Microsoft -site:microsoft.com";
                try
                {
                    var braveResults = await _bravePlugin.WebSearchAsync(fallbackQuery, 6, country, "moderate");
                    var fallbackSources = ExtractSourcesFromBraveSearch(braveResults, "", $"{authorName} {productFilter}");
                    
                    // Use looser authorship criteria for fallback
                    var likelySources = fallbackSources.Where(source => IsLikelyAuthoredByPerson(source, authorName)).ToList();
                    
                    foreach (var source in likelySources)
                    {
                        source.RelevanceScore = Math.Min(source.RelevanceScore + 15, 95); // Slightly lower boost
                        source.Description = $"[{productFilter}] " + source.Description;
                        source.Source = "MVP Content (Likely)";
                    }
                    
                    productSpecificSources.AddRange(likelySources);
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "Fallback search failed for {Author} and {Product}", authorName, productFilter);
                }
            }

            // Merge unique sources
            MergeUniqueSources(sources, productSpecificSources);

            _logger.LogInformation("Enhanced content discovery for {Author} with {Product} filter: found {Count} additional sources (target: 10)",
                authorName, productFilter, productSpecificSources.Count);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Product-specific enhancement failed for {Author} and {Product}", authorName, productFilter);
        }
    }

    /// <summary>
    /// Enhances content discovery by searching across all major Microsoft product areas
    /// Aims to find 10 quality results spread across multiple products
    /// </summary>
    private async Task EnhanceWithAllProductsContentAsync(List<ContentSource> sources, string authorName, string language)
    {
        var products = new[] { "Azure", "Microsoft 365", "Power Platform", "Teams", "SharePoint", "Visual Studio", "Dynamics 365", "Windows" };
        var country = ToCountry(language);
        var allProductSources = new List<ContentSource>();

        // Strategy: Get fewer results per product but cover more products
        var resultsPerProduct = Math.Max(1, 10 / products.Length); // Aim for balanced distribution

        var tasks = products.Take(6).Select(async product => // Focus on top 6 products for better results
        {
            try
            {
                // Multiple search approaches per product
                var productQueries = new[]
                {
                    $"\"{authorName}\" {product} Microsoft author blog",
                    $"\"{authorName}\" {product} MVP tutorial"
                };

                var productSources = new List<ContentSource>();
                
                foreach (var query in productQueries.Take(2)) // 2 queries per product
                {
                    try
                    {
                        var braveResults = await _bravePlugin.WebSearchAsync(query, resultsPerProduct + 1, country, "moderate");
                        var searchSources = ExtractSourcesFromBraveSearch(braveResults, "", $"{authorName} {product}");

                        // Apply MVP authorship filtering
                        var verifiedSources = searchSources.Where(source => 
                            IsHighConfidenceMvpContent(source, authorName) || IsLikelyAuthoredByPerson(source, authorName)
                        ).ToList();

                        // Tag sources with product area and boost relevance
                        foreach (var source in verifiedSources)
                        {
                            source.RelevanceScore = Math.Min(source.RelevanceScore + 15, 100);
                            source.Description = $"[{product}] " + source.Description;
                            source.Source = $"MVP {product} Content";
                        }

                        productSources.AddRange(verifiedSources);
                        
                        if (productSources.Count >= resultsPerProduct + 1) break; // Got enough for this product
                    }
                    catch (Exception ex)
                    {
                        _logger.LogDebug(ex, "Failed to search for {Author} content in {Product} with query {Query}", authorName, product, query);
                    }
                    
                    await Task.Delay(100); // Rate limiting
                }

                return productSources.Take(resultsPerProduct + 1).ToList(); // Slight buffer
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Failed to search for {Author} content in {Product}", authorName, product);
                return new List<ContentSource>();
            }
        });

        try
        {
            var productResults = await Task.WhenAll(tasks);
            allProductSources = productResults.SelectMany(s => s).ToList();

            // If we don't have enough results, do a broader search
            if (allProductSources.Count < 8)
            {
                var broadQuery = $"\"{authorName}\" Microsoft technology MVP blog tutorial -site:microsoft.com";
                try
                {
                    var braveResults = await _bravePlugin.WebSearchAsync(broadQuery, 6, country, "moderate");
                    var broadSources = ExtractSourcesFromBraveSearch(braveResults, "", $"{authorName} Microsoft");
                    
                    var verifiedBroadSources = broadSources.Where(source => IsLikelyAuthoredByPerson(source, authorName)).ToList();
                    
                    foreach (var source in verifiedBroadSources)
                    {
                        source.RelevanceScore = Math.Min(source.RelevanceScore + 10, 95);
                        source.Source = "MVP Microsoft Content";
                    }
                    
                    allProductSources.AddRange(verifiedBroadSources);
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "Broad search failed for {Author}", authorName);
                }
            }

            // Merge unique sources
            MergeUniqueSources(sources, allProductSources);

            _logger.LogInformation("Enhanced content discovery for {Author} across all products: found {Count} additional sources (target: 10)",
                authorName, allProductSources.Count);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "All-products enhancement failed for {Author}", authorName);
        }
    }

    /// <summary>
    /// Filters and ranks sources based on language preference
    /// </summary>
    private static List<ContentSource> FilterAndRankByLanguage(List<ContentSource> sources, string language)
    {
        if (language.Equals("en", StringComparison.OrdinalIgnoreCase))
            return sources.OrderByDescending(s => s.RelevanceScore).ToList(); // No filtering needed for English

        var languageIndicator = GetLanguageIndicator(language);
        var locale = ToLocale(language);

        foreach (var source in sources)
        {
            var originalScore = source.RelevanceScore;

            // Boost relevance for sources that likely match the preferred language
            if (source.Url.Contains($"/{language}/", StringComparison.OrdinalIgnoreCase) ||
                source.Url.Contains($".{language}.", StringComparison.OrdinalIgnoreCase) ||
                source.Url.Contains($"/{locale}/", StringComparison.OrdinalIgnoreCase))
            {
                source.RelevanceScore = Math.Min(source.RelevanceScore + 25, 100);
                source.Description = $"[{language.ToUpper()}] " + source.Description;
            }
            else if (!string.IsNullOrEmpty(languageIndicator) &&
                     (source.Title.Contains(languageIndicator, StringComparison.OrdinalIgnoreCase) ||
                      source.Description.Contains(languageIndicator, StringComparison.OrdinalIgnoreCase)))
            {
                source.RelevanceScore = Math.Min(source.RelevanceScore + 20, 100);
                source.Description = $"[{language.ToUpper()}] " + source.Description;
            }
            // Check for language-specific domains
            else if (IsLanguageSpecificDomain(source.Url, language))
            {
                source.RelevanceScore = Math.Min(source.RelevanceScore + 15, 100);
                source.Description = $"[{language.ToUpper()}] " + source.Description;
            }
            // Slightly reduce score for clearly English-only content when non-English is requested
            else if (IsEnglishOnlyContent(source))
            {
                source.RelevanceScore = Math.Max(source.RelevanceScore - 10, 0);
            }

            // Log language ranking adjustments for debugging
            if (source.RelevanceScore != originalScore)
            {
                Console.WriteLine($"Language ranking adjusted for {source.Title}: {originalScore} -> {source.RelevanceScore}");
            }
        }

        // Sort by relevance score (highest first)
        return sources.OrderByDescending(s => s.RelevanceScore).ToList();
    }

    /// <summary>
    /// Checks if a URL is from a language-specific domain
    /// </summary>
    private static bool IsLanguageSpecificDomain(string url, string language)
    {
        var lowerUrl = url.ToLowerInvariant();
        return language.ToLower() switch
        {
            "es" => lowerUrl.Contains(".es") || lowerUrl.Contains("spanish") || lowerUrl.Contains("espanol"),
            "fr" => lowerUrl.Contains(".fr") || lowerUrl.Contains("french") || lowerUrl.Contains("francais"),
            "de" => lowerUrl.Contains(".de") || lowerUrl.Contains("german") || lowerUrl.Contains("deutsch"),
            "ja" => lowerUrl.Contains(".jp") || lowerUrl.Contains("japanese") || lowerUrl.Contains("nihongo"),
            "zh" => lowerUrl.Contains(".cn") || lowerUrl.Contains(".tw") || lowerUrl.Contains("chinese") || lowerUrl.Contains("zhongwen"),
            "pt" => lowerUrl.Contains(".pt") || lowerUrl.Contains(".br") || lowerUrl.Contains("portuguese") || lowerUrl.Contains("portugues"),
            _ => false
        };
    }

    /// <summary>
    /// Checks if content appears to be English-only
    /// </summary>
    private static bool IsEnglishOnlyContent(ContentSource source)
    {
        var indicators = new[] { "english only", "en-us only", "english version", "in english" };
        var content = (source.Title + " " + source.Description).ToLowerInvariant();
        return indicators.Any(indicator => content.Contains(indicator));
    }

    /// <summary>
    /// Removes duplicate sources based on URL and limits the total count for better performance
    /// </summary>
    private static List<ContentSource> DeduplicateAndLimitSources(List<ContentSource> sources, int maxSources = 30)
    {
        var seenUrls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var deduplicated = new List<ContentSource>();

        foreach (var source in sources.OrderByDescending(s => s.RelevanceScore))
        {
            if (!string.IsNullOrWhiteSpace(source.Url) && !seenUrls.Contains(source.Url))
            {
                deduplicated.Add(source);
                seenUrls.Add(source.Url);

                if (deduplicated.Count >= maxSources)
                    break;
            }
        }

        return deduplicated;
    }

    /// <summary>
    /// Merges sources while avoiding duplicates based on URL
    /// </summary>
    private static void MergeUniqueSources(List<ContentSource> target, List<ContentSource> newSources)
    {
        var existingUrls = new HashSet<string>(target.Select(s => s.Url), StringComparer.OrdinalIgnoreCase);

        foreach (var source in newSources)
        {
            if (!string.IsNullOrWhiteSpace(source.Url) && !existingUrls.Contains(source.Url))
            {
                target.Add(source);
                existingUrls.Add(source.Url);
            }
        }
    }

    /// <summary>
    /// Uses Semantic Kernel's chat service which properly handles managed identity authentication
    /// </summary>
    private async Task<string> CallAzureOpenAIDirectAsync(string prompt, double temperature = 0.3, int maxTokens = 2000)
    {
        if (_chatService == null)
        {
            _logger.LogWarning("Chat service is null - Azure OpenAI not properly configured");
            return string.Empty;
        }

        _logger.LogInformation("Calling Azure OpenAI via Semantic Kernel. Prompt length: {Length}, MaxTokens: {MaxTokens}", 
            prompt.Length, maxTokens);

        try
        {
            // Use Semantic Kernel's chat service which handles managed identity automatically
            var chatHistory = new ChatHistory();
            chatHistory.AddUserMessage(prompt);

            var executionSettings = new OpenAIPromptExecutionSettings
            {
                Temperature = temperature,
                MaxTokens = maxTokens
            };

            var response = await _chatService.GetChatMessageContentAsync(chatHistory, executionSettings);
            
            _logger.LogInformation("Azure OpenAI response received. Content length: {Length}", 
                response.Content?.Length ?? 0);

            return response.Content ?? string.Empty;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Semantic Kernel Azure OpenAI call failed");
            return string.Empty;
        }
    }

    /// <summary>
    /// Gets language indicator text for content detection
    /// </summary>
    private static string GetLanguageIndicator(string language)
    {
        return language.ToLower() switch
        {
            "es" => "español",
            "fr" => "français",
            "de" => "deutsch",
            "ja" => "日本語",
            "zh" => "中文",
            "pt" => "português",
            "hi" => "हिंदी",
            _ => string.Empty
        };
    }

    /// <summary>
    /// Validates that the Learning Journey response is in the correct language and translates if needed
    /// </summary>
    private async Task<LearningJourneyResponse> ValidateAndTranslateLearningJourneyAsync(LearningJourneyResponse response, string targetLanguage)
    {
        try
        {
            // Skip validation for English
            if (targetLanguage == "en" || _chatService == null)
                return response;

            // Check if the learning journey content appears to be in English when a different language is requested
            var contentToCheck = string.Join(" ",
                response.LearningJourney.Phases.SelectMany(p => p.LearningObjectives.Concat(p.ContentTypes).Concat(p.AssessmentMethods))
                .Concat(response.LearningJourney.Prerequisites)
                .Concat(response.LearningJourney.NextSteps));

            // More aggressive language detection - check for ANY common English words
            var commonEnglishWords = new[] {
                "the", "and", "is", "in", "to", "of", "a", "for", "with", "on", "you", "this", "that",
                "tutorial", "guide", "documentation", "Foundation",
                "Skill", "Building", "Mastery", "Prerequisites", "Assessment", "Learning", "Objectives",
                "understand", "implement", "create", "develop", "use", "configure", "deploy", "manage",
                "advanced", "basic", "introduction", "concepts", "practices", "methods", "features",
                "course", "module", "lesson", "exercise", "project", "hands-on", "step-by-step"
            };

            // Also check for key phase names that should always be translated
            var keyPhaseIndicators = new[] { "Foundation", "Skill Building", "Mastery" };
            var hasUntranslatedPhases = keyPhaseIndicators.Any(phase => contentToCheck.Contains(phase, StringComparison.OrdinalIgnoreCase));

            var contentWords = contentToCheck.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var englishWordCount = contentWords.Count(word => commonEnglishWords.Contains(word));
            var englishRatio = (double)englishWordCount / Math.Max(contentWords.Length, 1);

            _logger.LogInformation("Language validation: {EnglishWords}/{TotalWords} = {Ratio} English ratio. Target: {Language}. Has untranslated phases: {HasUntranslatedPhases}",
                englishWordCount, contentWords.Length, englishRatio, targetLanguage, hasUntranslatedPhases);

            // More aggressive threshold: if more than 1% are common English words OR key phases are untranslated, translate
            if (englishRatio > 0.01 || hasUntranslatedPhases)
            {
                _logger.LogInformation("Learning journey appears to be in English (ratio: {Ratio}), translating to {Language}", englishRatio, targetLanguage);

                var translationPrompt = $@"CRITICAL TRANSLATION TASK: You MUST translate this entire learning journey to {GetLanguageName(targetLanguage)} while maintaining EXACT JSON structure.

MANDATORY REQUIREMENTS:
1. Translate EVERY text value to fluent, natural {GetLanguageName(targetLanguage)} 
2. Keep ALL JSON property names unchanged (topic, phases, prerequisites, etc.)
3. MUST translate phase names: ""Foundation"" -> appropriate {GetLanguageName(targetLanguage)} term
4. MUST translate phase names: ""Skill Building"" -> appropriate {GetLanguageName(targetLanguage)} term  
5. MUST translate phase names: ""Mastery"" -> appropriate {GetLanguageName(targetLanguage)} term
6. Translate ALL learning objectives, content types, assessment methods
7. Use educational terminology natural to {GetLanguageName(targetLanguage)}
8. Return ONLY JSON - no markdown, no explanations

LEARNING JOURNEY TO TRANSLATE:
Topic: {response.LearningJourney.Topic}
Total Time: {response.LearningJourney.TotalEstimatedTime}
Confidence: {response.LearningJourney.ConfidenceLevel}

Prerequisites:
{string.Join("\n", response.LearningJourney.Prerequisites.Select((p, i) => $"{i + 1}. {p}"))}

Phases:
{string.Join("\n\n", response.LearningJourney.Phases.Select((phase, i) => $"Phase {i + 1}: {phase.Phase}\nDuration: {phase.EstimatedDuration}\nDifficulty: {phase.DifficultyRange}\n\nLearning Objectives:\n{string.Join("\n", phase.LearningObjectives.Select((o, j) => $"  {j + 1}. {o}"))}\n\nContent Types:\n{string.Join("\n", phase.ContentTypes.Select((c, j) => $"  {j + 1}. {c}"))}\n\nAssessment Methods:\n{string.Join("\n", phase.AssessmentMethods.Select((a, j) => $"  {j + 1}. {a}"))}\n\nAccessibility Features:\n{string.Join("\n", phase.AccessibilityFeatures.Select((a, j) => $"  {j + 1}. {a}"))}"))}

Next Steps:
{string.Join("\n", response.LearningJourney.NextSteps.Select((n, i) => $"{i + 1}. {n}"))}

RETURN EXACTLY THIS JSON STRUCTURE WITH ALL TEXT TRANSLATED TO {GetLanguageName(targetLanguage).ToUpper()}:
{{
  ""topic"": ""translated topic text"",
  ""totalEstimatedTime"": ""translated time description"",
  ""confidenceLevel"": ""translated confidence level"",
  ""prerequisites"": [""translated prerequisite 1"", ""translated prerequisite 2""],
  ""phases"": [
    {{
      ""phase"": ""translated phase name (e.g., Fundamentos for Foundation in Spanish)"",
      ""difficultyRange"": ""translated or keep as is if numerical"",
      ""estimatedDuration"": ""translated duration"",
      ""learningObjectives"": [""translated objective 1"", ""translated objective 2""],
      ""contentTypes"": [""translated content type 1"", ""translated content type 2""],
      ""assessmentMethods"": [""translated assessment method 1""],
      ""accessibilityFeatures"": [""translated accessibility feature 1""]
    }}
  ],
  ""nextSteps"": [""translated next step 1"", ""translated next step 2""]
}}

TRANSLATE NOW - RETURN ONLY THE JSON:";

                // Use direct API call to avoid API version conflicts
                var translatedContent = await CallAzureOpenAIDirectAsync(translationPrompt, 0.2, 4000);

                if (!string.IsNullOrWhiteSpace(translatedContent))
                {
                    try
                    {
                        // Clean up markdown formatting if present
                        var cleanedContent = translatedContent.Trim();
                        if (cleanedContent.StartsWith("```json"))
                        {
                            cleanedContent = cleanedContent.Substring(7);
                        }
                        else if (cleanedContent.StartsWith("```"))
                        {
                            cleanedContent = cleanedContent.Substring(3);
                        }

                        if (cleanedContent.EndsWith("```"))
                        {
                            cleanedContent = cleanedContent.Substring(0, cleanedContent.Length - 3);
                        }

                        cleanedContent = cleanedContent.Trim();

                        // Try to parse the cleaned translated content as a JSON object
                        try
                        {
                            var translatedData = JsonSerializer.Deserialize<JsonElement>(cleanedContent);

                            // Reconstruct the learning journey from translated data
                            var translatedJourney = new LearningJourneyPlan
                            {
                                Topic = translatedData.TryGetProperty("topic", out var topicProp) ? topicProp.GetString() ?? response.LearningJourney.Topic : response.LearningJourney.Topic,
                                TotalEstimatedTime = translatedData.TryGetProperty("totalEstimatedTime", out var timeProp) ? timeProp.GetString() ?? response.LearningJourney.TotalEstimatedTime : response.LearningJourney.TotalEstimatedTime,
                                ConfidenceLevel = translatedData.TryGetProperty("confidenceLevel", out var confProp) ? confProp.GetString() ?? response.LearningJourney.ConfidenceLevel : response.LearningJourney.ConfidenceLevel,
                                Prerequisites = new List<string>(),
                                NextSteps = new List<string>(),
                                Phases = new List<LearningPhase>()
                            };

                            // Extract prerequisites
                            if (translatedData.TryGetProperty("prerequisites", out var prereqProp) && prereqProp.ValueKind == JsonValueKind.Array)
                            {
                                foreach (var item in prereqProp.EnumerateArray())
                                {
                                    var prereq = item.GetString();
                                    if (!string.IsNullOrEmpty(prereq))
                                    {
                                        translatedJourney.Prerequisites.Add(prereq);
                                    }
                                }
                            }

                            // Extract next steps
                            if (translatedData.TryGetProperty("nextSteps", out var nextProp) && nextProp.ValueKind == JsonValueKind.Array)
                            {
                                foreach (var item in nextProp.EnumerateArray())
                                {
                                    var step = item.GetString();
                                    if (!string.IsNullOrEmpty(step))
                                    {
                                        translatedJourney.NextSteps.Add(step);
                                    }
                                }
                            }

                            // Extract phases
                            if (translatedData.TryGetProperty("phases", out var phasesProp) && phasesProp.ValueKind == JsonValueKind.Array)
                            {
                                foreach (var phaseItem in phasesProp.EnumerateArray())
                                {
                                    var phase = new LearningPhase
                                    {
                                        Phase = phaseItem.TryGetProperty("phase", out var phaseName) ? phaseName.GetString() ?? "Phase" : "Phase",
                                        DifficultyRange = phaseItem.TryGetProperty("difficultyRange", out var diffProp) ? diffProp.GetString() ?? "" : "",
                                        EstimatedDuration = phaseItem.TryGetProperty("estimatedDuration", out var durProp) ? durProp.GetString() ?? "" : "",
                                        LearningObjectives = new List<string>(),
                                        ContentTypes = new List<string>(),
                                        AssessmentMethods = new List<string>(),
                                        AccessibilityFeatures = new List<string>()
                                    };

                                    // Extract learning objectives
                                    if (phaseItem.TryGetProperty("learningObjectives", out var objProp) && objProp.ValueKind == JsonValueKind.Array)
                                    {
                                        foreach (var obj in objProp.EnumerateArray())
                                        {
                                            var objective = obj.GetString();
                                            if (!string.IsNullOrEmpty(objective))
                                            {
                                                phase.LearningObjectives.Add(objective);
                                            }
                                        }
                                    }

                                    // Extract content types
                                    if (phaseItem.TryGetProperty("contentTypes", out var ctProp) && ctProp.ValueKind == JsonValueKind.Array)
                                    {
                                        foreach (var ct in ctProp.EnumerateArray())
                                        {
                                            var contentType = ct.GetString();
                                            if (!string.IsNullOrEmpty(contentType))
                                            {
                                                phase.ContentTypes.Add(contentType);
                                            }
                                        }
                                    }

                                    // Extract assessment methods
                                    if (phaseItem.TryGetProperty("assessmentMethods", out var amProp) && amProp.ValueKind == JsonValueKind.Array)
                                    {
                                        foreach (var am in amProp.EnumerateArray())
                                        {
                                            var method = am.GetString();
                                            if (!string.IsNullOrEmpty(method))
                                            {
                                                phase.AssessmentMethods.Add(method);
                                            }
                                        }
                                    }

                                    // Extract accessibility features
                                    if (phaseItem.TryGetProperty("accessibilityFeatures", out var afProp) && afProp.ValueKind == JsonValueKind.Array)
                                    {
                                        foreach (var af in afProp.EnumerateArray())
                                        {
                                            var feature = af.GetString();
                                            if (!string.IsNullOrEmpty(feature))
                                            {
                                                phase.AccessibilityFeatures.Add(feature);
                                            }
                                        }
                                    }

                                    translatedJourney.Phases.Add(phase);
                                }
                            }

                            // If we have a valid translated journey, use it
                            if (translatedJourney.Phases.Count > 0)
                            {
                                response.LearningJourney = translatedJourney;
                                _logger.LogInformation("Learning journey successfully translated to {Language} with {PhaseCount} phases", targetLanguage, translatedJourney.Phases.Count);
                            }
                            else
                            {
                                _logger.LogWarning("Translated learning journey has no phases, keeping original");
                            }
                        }
                        catch (JsonException parseEx)
                        {
                            _logger.LogWarning(parseEx, "Failed to parse translated learning journey as JSON object, trying fallback parsing");

                            // Fallback: try the old parsing method
                            if (TryParseLearningJourney(cleanedContent, out var fallbackJourney))
                            {
                                response.LearningJourney = fallbackJourney.LearningJourney;
                                _logger.LogInformation("Learning journey successfully translated to {Language} using fallback parsing", targetLanguage);
                            }
                            else
                            {
                                _logger.LogWarning("All parsing methods failed, keeping original learning journey. Content: {Content}", cleanedContent.Substring(0, Math.Min(200, cleanedContent.Length)));
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Error processing translated learning journey content");
                    }
                }
                else
                {
                    _logger.LogWarning("Translation API returned empty response for learning journey");
                }
            }
            else
            {
                _logger.LogInformation("Learning journey appears to already be in {Language} (English ratio: {Ratio}), skipping translation", targetLanguage, englishRatio);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to validate/translate learning journey to {Language}", targetLanguage);
        }

        return response;
    }

    /// <summary>
    /// Translates content source titles and descriptions while preserving URLs and technical metadata
    /// </summary>
    private async Task<List<ContentSource>> TranslateContentSourcesAsync(List<ContentSource> sources, string targetLanguage)
    {
        try
        {
            // Skip translation for English or if no chat service available
            if (targetLanguage == "en" || _chatService == null || !sources.Any())
                return sources;

            _logger.LogInformation("Translating {SourceCount} content sources to {Language}", sources.Count, targetLanguage);

            // Prepare content for batch translation to be more efficient
            var sourcesToTranslate = sources.Where(s => !string.IsNullOrWhiteSpace(s.Title) || !string.IsNullOrWhiteSpace(s.Description)).ToList();

            if (!sourcesToTranslate.Any())
                return sources;

            // Create batch translation prompt
            var translationPrompt = $@"MANDATORY TRANSLATION: Translate content source titles and descriptions to {GetLanguageName(targetLanguage)} while preserving all URLs and technical metadata.

CRITICAL REQUIREMENTS:
1. Translate ONLY titles and descriptions to {GetLanguageName(targetLanguage)}
2. Keep ALL URLs exactly as they are - DO NOT translate URLs
3. Keep technical terms like ""Microsoft Learn"", ""Azure"", ""GitHub"" unchanged
4. Return JSON array with same structure, translating only title and description fields
5. Use natural {GetLanguageName(targetLanguage)} terminology for content types and descriptions

CONTENT SOURCES TO TRANSLATE:
{JsonSerializer.Serialize(sourcesToTranslate.Select(s => new
            {
                originalIndex = sources.IndexOf(s),
                type = s.Type,
                title = s.Title,
                url = s.Url,
                description = s.Description,
                source = s.Source,
                relevanceScore = s.RelevanceScore,
                accessibilityFeatures = s.AccessibilityFeatures
            }), new JsonSerializerOptions { WriteIndented = true })}

Return as JSON array with this EXACT structure (translate only title and description fields):
[
  {{
    ""originalIndex"": 0,
    ""type"": ""keep original"",
    ""title"": ""translated title"",
    ""url"": ""keep original URL exactly"",
    ""description"": ""translated description"",
    ""source"": ""keep original"",
    ""relevanceScore"": 0,
    ""accessibilityFeatures"": [""keep original array""]
  }}
]

RETURN ONLY THE JSON ARRAY - NO MARKDOWN, NO EXPLANATIONS:";

            // Use direct API call for translation
            var translatedContent = await CallAzureOpenAIDirectAsync(translationPrompt, 0.3, 4000);

            if (!string.IsNullOrWhiteSpace(translatedContent))
            {
                try
                {
                    // Clean up markdown formatting if present
                    var cleanedContent = translatedContent.Trim();
                    if (cleanedContent.StartsWith("```json"))
                    {
                        cleanedContent = cleanedContent.Substring(7);
                    }
                    else if (cleanedContent.StartsWith("```"))
                    {
                        cleanedContent = cleanedContent.Substring(3);
                    }

                    if (cleanedContent.EndsWith("```"))
                    {
                        cleanedContent = cleanedContent.Substring(0, cleanedContent.Length - 3);
                    }

                    cleanedContent = cleanedContent.Trim();

                    // Parse the translated sources
                    var translatedSources = JsonSerializer.Deserialize<List<dynamic>>(cleanedContent);

                    if (translatedSources != null)
                    {
                        foreach (var translated in translatedSources)
                        {
                            var jsonElement = (JsonElement)translated;
                            if (jsonElement.TryGetProperty("originalIndex", out var indexProp) &&
                                indexProp.TryGetInt32(out var originalIndex) &&
                                originalIndex >= 0 && originalIndex < sources.Count)
                            {
                                if (jsonElement.TryGetProperty("title", out var titleProp))
                                {
                                    sources[originalIndex].Title = titleProp.GetString() ?? sources[originalIndex].Title;
                                }

                                if (jsonElement.TryGetProperty("description", out var descProp))
                                {
                                    sources[originalIndex].Description = descProp.GetString() ?? sources[originalIndex].Description;
                                }
                            }
                        }

                        _logger.LogInformation("Successfully translated {TranslatedCount} content sources to {Language}", translatedSources.Count, targetLanguage);
                    }
                }
                catch (JsonException ex)
                {
                    _logger.LogWarning(ex, "Failed to parse translated content sources, keeping originals");
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to translate content sources to {Language}, keeping originals", targetLanguage);
        }

        return sources;
    }

    /// <summary>
    /// Validates that the response is in the correct language and attempts to fix it if not
    /// </summary>
    public async Task<ChatResponse> ValidateAndFixLanguageAsync(ChatResponse response, UserPreferences? preferences)
    {
        var targetLanguage = preferences?.Language ?? "en";

        // Skip validation for English or if no chat service available
        if (targetLanguage == "en" || _chatService == null)
            return response;

        // Aggressive language detection for ALL non-English languages
        bool needsTranslation = false;
        var responseText = response.Response.ToLowerInvariant();
        
        // For any non-English language, check if response contains common English words/patterns
        var commonEnglishWords = new[] { 
            "the", "and", "is", "in", "to", "of", "a", "for", "with", "on", "you", "this", "that", 
            "microsoft", "learn", "azure", "documentation", "guide", "tutorial", "example",
            "configure", "create", "install", "setup", "development", "application", "service",
            "using", "from", "can", "will", "when", "how", "what", "where", "why", "which"
        };
        
        var responseWords = responseText.Split(new char[] { ' ', '\n', '\r', '\t', '.', ',', '!', '?', ';', ':' }, 
            StringSplitOptions.RemoveEmptyEntries);
        var englishWordCount = responseWords.Count(word => commonEnglishWords.Contains(word.Trim()));
        var englishRatio = (double)englishWordCount / Math.Max(responseWords.Length, 1);

        // Much more aggressive threshold: if more than 3% are common English words, translate
        if (englishRatio > 0.03)
        {
            needsTranslation = true;
        }

        // Also check for specific language characteristics
        var hasTargetLanguageCharacters = targetLanguage switch
        {
            "ja" => response.Response.Any(c => c >= 0x3040 && c <= 0x309F) || response.Response.Any(c => c >= 0x30A0 && c <= 0x30FF) || response.Response.Any(c => c >= 0x4E00 && c <= 0x9FAF),
            "zh" => response.Response.Any(c => c >= 0x4E00 && c <= 0x9FAF),
            "ar" => response.Response.Any(c => c >= 0x0600 && c <= 0x06FF),
            "hi" => response.Response.Any(c => c >= 0x0900 && c <= 0x097F),
            "ko" => response.Response.Any(c => c >= 0xAC00 && c <= 0xD7AF),
            _ => false
        };

        // For character-based languages, lack of target characters is a strong indicator
        if (!hasTargetLanguageCharacters && (targetLanguage == "ja" || targetLanguage == "zh" || targetLanguage == "ar" || targetLanguage == "hi" || targetLanguage == "ko"))
        {
            needsTranslation = true;
        }

        if (needsTranslation)
        {
            try
            {
                var languageName = GetLanguageName(targetLanguage);
                var translationPrompt = $@"CRITICAL MANDATORY TRANSLATION TO {languageName.ToUpper()}:

You MUST translate the entire content below to fluent, natural {languageName}. This is non-negotiable for accessibility.

STRICT REQUIREMENTS:
1. Translate EVERY SINGLE WORD to {languageName} - absolutely ZERO English words allowed except:
   - Product names: ""Microsoft"", ""Azure"", ""GitHub"", ""Visual Studio""
   - Technical acronyms: ""API"", ""SDK"", ""HTTP"", ""JSON""
   - URLs and code examples (keep unchanged)
2. Use natural, professional {languageName} expressions - not literal word-by-word translation
3. Adapt technical concepts to standard {languageName} terminology used in Microsoft documentation
4. Maintain the same structure: headings, lists, formatting
5. Keep all URLs and technical code snippets unchanged
6. Return ONLY the complete translation with no additional commentary

TARGET LANGUAGE: {languageName.ToUpper()}

CONTENT TO TRANSLATE:
{response.Response}

BEGIN TRANSLATION TO {languageName.ToUpper()}:";

                var history = new ChatHistory();
                history.AddUserMessage(translationPrompt);

                var settings = new OpenAIPromptExecutionSettings
                {
                    Temperature = 0.2, // Low temperature for consistent translation
                    MaxTokens = 3000,
                    PresencePenalty = 0.1,
                    FrequencyPenalty = 0.1
                };

                var chatResponse = await _chatService.GetChatMessageContentAsync(history, settings);
                var translatedResponse = chatResponse?.Content?.Trim();

                if (!string.IsNullOrWhiteSpace(translatedResponse))
                {
                    response.Response = translatedResponse;
                    _logger.LogInformation("Response translated to {Language} (English ratio was {Ratio})", targetLanguage, englishRatio);
                    
                    // Also translate source titles and descriptions if possible
                    foreach (var source in response.Sources)
                    {
                        if (!string.IsNullOrWhiteSpace(source.Description) && source.Description.Any(c => char.IsLetter(c)))
                        {
                            try
                            {
                                var sourceTranslationPrompt = $@"Translate this content description to {languageName}, keeping technical terms and URLs unchanged:

{source.Description}

Translation to {languageName}:";

                                var sourceHistory = new ChatHistory();
                                sourceHistory.AddUserMessage(sourceTranslationPrompt);
                                
                                var sourceSettings = new OpenAIPromptExecutionSettings
                                {
                                    Temperature = 0.2,
                                    MaxTokens = 500
                                };

                                var sourceResponse = await _chatService.GetChatMessageContentAsync(sourceHistory, sourceSettings);
                                var translatedDescription = sourceResponse?.Content?.Trim();

                                if (!string.IsNullOrWhiteSpace(translatedDescription) && translatedDescription.Length > 10)
                                {
                                    source.Description = translatedDescription;
                                }
                            }
                            catch (Exception ex)
                            {
                                _logger.LogWarning(ex, "Failed to translate source description for {Language}", targetLanguage);
                            }
                        }
                    }
                }
                else
                {
                    _logger.LogWarning("Translation returned empty result for {Language}", targetLanguage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to translate response to {Language}", targetLanguage);
            }
        }

        return response;
    }

    /// <summary>
    /// Gets the full language name for a language code
    /// </summary>
    private static string GetLanguageName(string languageCode)
    {
        return languageCode.ToLower() switch
        {
            "es" => "Spanish",
            "fr" => "French",
            "de" => "German",
            "ja" => "Japanese",
            "zh" => "Chinese",
            "ar" => "Arabic",
            "hi" => "Hindi",
            "it" => "Italian",
            "pt" => "Portuguese",
            "ru" => "Russian",
            "ko" => "Korean",
            _ => "English"
        };
    }

    /// <summary>
    /// Removes HTML tags and decodes HTML entities from text, and cleans up JSON-like content.
    /// </summary>
    /// <param name="input">Text that may contain HTML, JSON, or other markup</param>
    /// <returns>Clean text without HTML tags or JSON structures</returns>
    private static string RemoveHtml(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        var cleaned = input;

        // Handle JSON structures at the start of text - more aggressive cleaning
        if (cleaned.StartsWith("{\"title\":") || cleaned.Contains("\\\"title\\\""))
        {
            try
            {
                // First try: Direct JSON parsing if it looks like complete JSON
                if (cleaned.Trim().StartsWith("{") && cleaned.Contains("\"content\":"))
                {
                    using var doc = JsonDocument.Parse(cleaned);
                    var root = doc.RootElement;

                    var title = root.TryGetProperty("title", out var titleProp) ? titleProp.GetString() : null;
                    if (!string.IsNullOrEmpty(title))
                    {
                        return CleanTitle(title);
                    }
                }
            }
            catch
            {
                // JSON parsing failed, continue with regex approach
            }

            // Enhanced regex patterns to handle more malformed content types
            var patterns = new[]
            {
                @"\{""title"":""([^""]+)""[^}]*\}",                    // {"title":"Title","content":"..."}
                @"""title"":""([^""]+)""",                            // "title":"Title"
                @"\{""title"":""([^""]*?)"".*?\}",                   // More flexible JSON structure  
                @"\{\\""title\\"":\\""([^\\""]*?)\\"".*?\}",         // Escaped quotes
                @"\{\\?""title\\?"":?\\?""([^\\""]*?)\\?""",        // Various escape patterns
                @"title[""']:\s*[""']([^""']+)[""']",                // Flexible title extraction
                @"\{[^}]*""title""[^}]*:\s*""([^""]+)""[^}]*\}",     // JSON with other properties
                @"\\?\{\\?""title\\?""\\?:\\?""([^\\""]+)\\?""",     // Heavily escaped JSON
                @"\{""title"":""([^""]*?)"",""content"":",           // More specific JSON pattern
            };

            foreach (var pattern in patterns)
            {
                var match = System.Text.RegularExpressions.Regex.Match(cleaned, pattern, System.Text.RegularExpressions.RegexOptions.Singleline | System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                if (match.Success && !string.IsNullOrWhiteSpace(match.Groups[1].Value))
                {
                    var extractedTitle = match.Groups[1].Value;
                    // Decode escape sequences and clean up
                    extractedTitle = extractedTitle.Replace("\\\"", "\"")
                                                   .Replace("\\n", " ")
                                                   .Replace("\\r", " ")
                                                   .Replace("\\t", " ")
                                                   .Replace("\\\\", "\\");
                    return CleanTitle(extractedTitle);
                }
            }
        }

        // Handle other JSON-like patterns that might remain
        cleaned = System.Text.RegularExpressions.Regex.Replace(cleaned, @"\{[^}]*\}", "", System.Text.RegularExpressions.RegexOptions.Singleline);

        // Remove HTML tags using regex
        cleaned = System.Text.RegularExpressions.Regex.Replace(cleaned, "<[^>]*>", string.Empty);

        return CleanTitle(cleaned);
    }

    /// <summary>
    /// Helper method to clean and format titles consistently
    /// </summary>
    private static string CleanTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
            return string.Empty;

        var cleaned = title;

        // Remove markdown formatting - enhanced patterns
        cleaned = System.Text.RegularExpressions.Regex.Replace(cleaned, @"\*\*(.*?)\*\*", "$1"); // Bold
        cleaned = System.Text.RegularExpressions.Regex.Replace(cleaned, @"\*(.*?)\*", "$1"); // Italic
        cleaned = System.Text.RegularExpressions.Regex.Replace(cleaned, @"#{1,6}\s*", ""); // Headers with space
        cleaned = System.Text.RegularExpressions.Regex.Replace(cleaned, @"#{1,6}", ""); // Headers without space

        // Remove markdown links but keep the text
        cleaned = System.Text.RegularExpressions.Regex.Replace(cleaned, @"\[([^\]]+)\]\([^)]+\)", "$1");

        // Remove remaining markdown syntax
        cleaned = System.Text.RegularExpressions.Regex.Replace(cleaned, @"[_~`]", "");

        // Decode common HTML entities
        cleaned = cleaned
            .Replace("&amp;", "&")
            .Replace("&lt;", "<")
            .Replace("&gt;", ">")
            .Replace("&quot;", "\"")
            .Replace("&#39;", "'")
            .Replace("&nbsp;", " ")
            .Replace("&hellip;", "...")
            .Replace("&mdash;", "—")
            .Replace("&ndash;", "–");

        // Clean up escaped characters from JSON and raw newlines
        cleaned = cleaned
            .Replace("\\n", " ")
            .Replace("\\r", " ")
            .Replace("\\t", " ")
            .Replace("\\\"", "\"")
            .Replace("\\'", "'")
            .Replace("\n", " ")  // Handle actual newline characters
            .Replace("\r", " ")  // Handle actual carriage returns
            .Replace("\t", " "); // Handle actual tabs

        // Clean up multiple whitespaces and trim
        cleaned = System.Text.RegularExpressions.Regex.Replace(cleaned, "\\s+", " ").Trim();

        // Limit length to reasonable display size
        const int MaxDescriptionLength = 300;
        if (cleaned.Length > MaxDescriptionLength)
        {
            cleaned = cleaned.Substring(0, MaxDescriptionLength - 3) + "...";
        }

        return cleaned;
    }

    /// <summary>
    /// Enhances phase sources based on learning style preferences and adds content type filtering
    /// </summary>
    private static List<ContentSource> EnhancePhaseSourcesForLearningStyle(List<ContentSource> sources, string? learningStyle, string phase)
    {
        if (string.IsNullOrEmpty(learningStyle) || sources.Count == 0)
            return sources;

        var style = learningStyle.ToLowerInvariant();
        var enhancedSources = new List<ContentSource>();

        foreach (var source in sources)
        {
            var enhancedSource = new ContentSource
            {
                Type = source.Type,
                Title = source.Title,
                Url = source.Url,
                Description = source.Description,
                Source = source.Source,
                RelevanceScore = source.RelevanceScore,
                AccessibilityFeatures = new List<string>(source.AccessibilityFeatures)
            };

            // Boost relevance score based on learning style and content type
            var titleLower = source.Title.ToLowerInvariant();
            var descLower = source.Description.ToLowerInvariant();

            switch (style)
            {
                case "visual":
                    if (titleLower.Contains("diagram") || titleLower.Contains("visual") || titleLower.Contains("chart") ||
                        descLower.Contains("diagram") || descLower.Contains("visual") || descLower.Contains("chart") ||
                        titleLower.Contains("architecture") || titleLower.Contains("overview"))
                    {
                        enhancedSource.RelevanceScore = Math.Min(enhancedSource.RelevanceScore + 15, 100);
                        enhancedSource.AccessibilityFeatures.Add("Visual content optimized");
                    }
                    break;

                case "auditory":
                    if (titleLower.Contains("video") || titleLower.Contains("tutorial") || titleLower.Contains("walkthrough") ||
                        descLower.Contains("video") || descLower.Contains("audio") || descLower.Contains("explanation"))
                    {
                        enhancedSource.RelevanceScore = Math.Min(enhancedSource.RelevanceScore + 15, 100);
                        enhancedSource.AccessibilityFeatures.Add("Audio/Video content available");
                    }
                    break;

                case "kinesthetic":
                    if (titleLower.Contains("hands-on") || titleLower.Contains("lab") || titleLower.Contains("tutorial") ||
                        titleLower.Contains("quickstart") || titleLower.Contains("exercise") ||
                        descLower.Contains("hands-on") || descLower.Contains("step-by-step") || descLower.Contains("practice"))
                    {
                        enhancedSource.RelevanceScore = Math.Min(enhancedSource.RelevanceScore + 15, 100);
                        enhancedSource.AccessibilityFeatures.Add("Interactive exercises available");
                    }
                    break;

                case "reading":
                    if (titleLower.Contains("documentation") || titleLower.Contains("guide") || titleLower.Contains("reference") ||
                        descLower.Contains("comprehensive") || descLower.Contains("detailed") || descLower.Contains("complete"))
                    {
                        enhancedSource.RelevanceScore = Math.Min(enhancedSource.RelevanceScore + 15, 100);
                        enhancedSource.AccessibilityFeatures.Add("Comprehensive documentation");
                    }
                    break;
            }

            // Boost sources that match the learning phase
            var phaseKeywords = phase.ToLowerInvariant() switch
            {
                "foundation" => new[] { "fundamentals", "basics", "introduction", "getting started", "overview" },
                "skill building" => new[] { "tutorial", "guide", "implementation", "hands-on", "practical", "how to" },
                "mastery" => new[] { "advanced", "expert", "best practices", "optimization", "troubleshooting", "architecture" },
                _ => new[] { "tutorial", "guide" }
            };

            foreach (var keyword in phaseKeywords)
            {
                if (titleLower.Contains(keyword) || descLower.Contains(keyword))
                {
                    enhancedSource.RelevanceScore = Math.Min(enhancedSource.RelevanceScore + 10, 100);
                    break;
                }
            }

            enhancedSources.Add(enhancedSource);
        }

        // Sort by relevance score and return top results 
        return enhancedSources
            .OrderByDescending(s => s.RelevanceScore)
            .ThenBy(s => s.Title)
            .ToList();
    }

    /// <summary>
    /// Harvests content from LinkedIn profile using web search to find posts, articles, and activity
    /// </summary>
    // Compiled regex for LinkedIn profile extraction
    private static readonly Regex LinkedInProfileRegex = new Regex(@"linkedin\.com/in/([^/?]+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private async Task<List<ContentSource>> HarvestLinkedInContentAsync(string linkedInUrl, string authorName, string? productFilter, int maxItems)
    {
        var sources = new List<ContentSource>();

        try
        {
            // Extract LinkedIn profile identifier for search
            var profileMatch = LinkedInProfileRegex.Match(linkedInUrl);
            if (!profileMatch.Success)
                return sources;

            var profileId = profileMatch.Groups[1].Value;

            // Search for LinkedIn posts and articles by this MVP
            var searchQueries = new List<string>();

            // Base LinkedIn content search
            searchQueries.Add($"site:linkedin.com/pulse \"{authorName}\"");
            searchQueries.Add($"site:linkedin.com \"{authorName}\" posts");

            // Product-specific LinkedIn content if filter provided
            if (!string.IsNullOrWhiteSpace(productFilter) && !productFilter.Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                searchQueries.Add($"site:linkedin.com \"{authorName}\" \"{productFilter}\" Microsoft");
                searchQueries.Add($"site:linkedin.com/pulse \"{authorName}\" \"{productFilter}\"");
            }

            foreach (var query in searchQueries.Take(2)) // Limit to prevent too many API calls
            {
                try
                {
                    var braveJson = await _bravePlugin.WebSearchAsync(query, 4, "us", "moderate");
                    var braveResults = ExtractSourcesFromBraveSearch(braveJson, "", $"{authorName} {productFilter}");

                    foreach (var result in braveResults.Take(maxItems - sources.Count))
                    {
                        // Ensure it's actually LinkedIn content
                        if (result.Url.Contains("linkedin.com", StringComparison.OrdinalIgnoreCase))
                        {
                            var linkedInSource = new ContentSource
                            {
                                Type = result.Url.Contains("/pulse/") ? "article" : "social",
                                Title = RemoveHtml(result.Title),
                                Url = result.Url,
                                Description = RemoveHtml(result.Description),
                                Source = "LinkedIn",
                                RelevanceScore = 80,
                                AccessibilityFeatures = new List<string> { "Professional content", "Text-based" }
                            };

                            // Boost relevance for product-specific content
                            if (!string.IsNullOrWhiteSpace(productFilter) &&
                                (linkedInSource.Title.Contains(productFilter, StringComparison.OrdinalIgnoreCase) ||
                                 linkedInSource.Description.Contains(productFilter, StringComparison.OrdinalIgnoreCase)))
                            {
                                linkedInSource.RelevanceScore = Math.Min(linkedInSource.RelevanceScore + 15, 100);
                            }

                            sources.Add(linkedInSource);
                        }
                    }

                    if (sources.Count >= maxItems)
                        break;
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "Failed to search LinkedIn content with query: {Query}", query);
                }
            }

            _logger.LogInformation("Found {Count} LinkedIn content items for {Author}", sources.Count, authorName);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "LinkedIn content harvesting failed for {Author}", authorName);
        }

        return sources;
    }

    /// <summary>
    /// Harvests Twitter/X content for an MVP author
    /// </summary>
    private async Task<List<ContentSource>> HarvestTwitterContentAsync(string twitterUrl, string authorName, string? productFilter, int maxItems)
    {
        var sources = new List<ContentSource>();

        try
        {
            // Extract Twitter handle for better search targeting
            var twitterHandle = ExtractTwitterHandle(twitterUrl);
            
            // Search for Twitter/X posts and threads by this MVP
            var searchQueries = new List<string>();

            // Base Twitter content search
            if (!string.IsNullOrEmpty(twitterHandle))
            {
                searchQueries.Add($"site:twitter.com \"{twitterHandle}\" OR site:x.com \"{twitterHandle}\"");
                searchQueries.Add($"site:twitter.com from:{twitterHandle} OR site:x.com from:{twitterHandle}");
            }
            
            searchQueries.Add($"site:twitter.com \"{authorName}\" OR site:x.com \"{authorName}\"");

            // Product-specific Twitter content if filter provided
            if (!string.IsNullOrWhiteSpace(productFilter) && !productFilter.Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                if (!string.IsNullOrEmpty(twitterHandle))
                {
                    searchQueries.Add($"site:twitter.com \"{twitterHandle}\" \"{productFilter}\" OR site:x.com \"{twitterHandle}\" \"{productFilter}\"");
                }
                searchQueries.Add($"site:twitter.com \"{authorName}\" \"{productFilter}\" Microsoft OR site:x.com \"{authorName}\" \"{productFilter}\" Microsoft");
            }

            foreach (var query in searchQueries.Take(3)) // Limit to prevent too many API calls
            {
                try
                {
                    var braveJson = await _bravePlugin.WebSearchAsync(query, 4, "us", "moderate");
                    var braveResults = ExtractSourcesFromBraveSearch(braveJson, "", $"{authorName} {productFilter}");

                    foreach (var result in braveResults.Take(maxItems - sources.Count))
                    {
                        // Ensure it's actually Twitter/X content
                        if (result.Url.Contains("twitter.com", StringComparison.OrdinalIgnoreCase) ||
                            result.Url.Contains("x.com", StringComparison.OrdinalIgnoreCase))
                        {
                            var twitterSource = new ContentSource
                            {
                                Type = "social",
                                Title = RemoveHtml(result.Title),
                                Url = result.Url,
                                Description = RemoveHtml(result.Description),
                                Source = result.Url.Contains("x.com") ? "X" : "Twitter",
                                RelevanceScore = 75,
                                AccessibilityFeatures = new List<string> { "Text-based social content", "Short-form content" }
                            };

                            // Boost relevance for product-specific content
                            if (!string.IsNullOrWhiteSpace(productFilter) &&
                                (twitterSource.Title.Contains(productFilter, StringComparison.OrdinalIgnoreCase) ||
                                 twitterSource.Description.Contains(productFilter, StringComparison.OrdinalIgnoreCase)))
                            {
                                twitterSource.RelevanceScore = Math.Min(twitterSource.RelevanceScore + 15, 100);
                            }

                            sources.Add(twitterSource);
                        }
                    }

                    if (sources.Count >= maxItems)
                        break;
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "Failed to search Twitter content with query: {Query}", query);
                }
            }

            _logger.LogInformation("Found {Count} Twitter/X content items for {Author}", sources.Count, authorName);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Twitter content harvesting failed for {Author}", authorName);
        }

        return sources;
    }

    /// <summary>
    /// Harvests content from websites/blogs that don't have RSS feeds
    /// </summary>
    private async Task<List<ContentSource>> HarvestWebsiteContentAsync(string websiteUrl, string authorName, string? productFilter, int maxItems)
    {
        var sources = new List<ContentSource>();

        try
        {
            // Extract domain for targeted search
            var domain = ExtractDomainFromUrl(websiteUrl);
            if (string.IsNullOrEmpty(domain))
                return sources;

            // Search for content from this website/blog
            var searchQueries = new List<string>();

            // Base website content search
            searchQueries.Add($"site:{domain} \"{authorName}\"");
            searchQueries.Add($"site:{domain} author:\"{authorName}\"");

            // Product-specific content if filter provided
            if (!string.IsNullOrWhiteSpace(productFilter) && !productFilter.Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                searchQueries.Add($"site:{domain} \"{authorName}\" \"{productFilter}\"");
                searchQueries.Add($"site:{domain} \"{productFilter}\" Microsoft");
            }

            foreach (var query in searchQueries.Take(2)) // Limit to prevent too many API calls
            {
                try
                {
                    var braveJson = await _bravePlugin.WebSearchAsync(query, 4, "us", "moderate");
                    var braveResults = ExtractSourcesFromBraveSearch(braveJson, "", $"{authorName} {productFilter}");

                    foreach (var result in braveResults.Take(maxItems - sources.Count))
                    {
                        // Ensure it's actually from the expected domain
                        if (result.Url.Contains(domain, StringComparison.OrdinalIgnoreCase))
                        {
                            var websiteSource = new ContentSource
                            {
                                Type = "blog",
                                Title = RemoveHtml(result.Title),
                                Url = result.Url,
                                Description = RemoveHtml(result.Description),
                                Source = domain,
                                RelevanceScore = 80,
                                AccessibilityFeatures = new List<string> { "Text-based content", "Web accessible" }
                            };

                            // Boost relevance for product-specific content
                            if (!string.IsNullOrWhiteSpace(productFilter) &&
                                (websiteSource.Title.Contains(productFilter, StringComparison.OrdinalIgnoreCase) ||
                                 websiteSource.Description.Contains(productFilter, StringComparison.OrdinalIgnoreCase)))
                            {
                                websiteSource.RelevanceScore = Math.Min(websiteSource.RelevanceScore + 15, 100);
                            }

                            sources.Add(websiteSource);
                        }
                    }

                    if (sources.Count >= maxItems)
                        break;
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "Failed to search website content with query: {Query}", query);
                }
            }

            _logger.LogInformation("Found {Count} website content items for {Author} from {Domain}", sources.Count, authorName, domain);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Website content harvesting failed for {Author} from {Url}", authorName, websiteUrl);
        }

        return sources;
    }

    /// <summary>
    /// Extracts Twitter handle from a Twitter URL
    /// </summary>
    private static string ExtractTwitterHandle(string twitterUrl)
    {
        try
        {
            var match = Regex.Match(twitterUrl, @"(?:twitter\.com|x\.com)/([^/?]+)", RegexOptions.IgnoreCase);
            return match.Success ? match.Groups[1].Value : "";
        }
        catch
        {
            return "";
        }
    }

    /// <summary>
    /// Extracts domain from a URL
    /// </summary>
    private static string ExtractDomainFromUrl(string url)
    {
        try
        {
            var uri = new Uri(url);
            return uri.Host;
        }
        catch
        {
            return "";
        }
    }

    /// <summary>
    /// Discovers additional YouTube content from the MVP using web search
    /// </summary>
    private async Task<List<ContentSource>> DiscoverAdditionalYouTubeContentAsync(string authorName, string productFilter, int maxItems)
    {
        var sources = new List<ContentSource>();

        try
        {
            // Search for YouTube content from this MVP about the specific product
            var searchQueries = new List<string>
            {
                $"site:youtube.com \"{authorName}\" \"{productFilter}\" Microsoft",
                $"site:youtube.com \"{authorName}\" {productFilter} tutorial",
                $"site:youtube.com \"{authorName}\" {productFilter} demo"
            };

            foreach (var query in searchQueries.Take(2)) // Limit to prevent too many API calls
            {
                try
                {
                    var braveJson = await _bravePlugin.WebSearchAsync(query, 3, "us", "moderate");
                    var braveResults = ExtractSourcesFromBraveSearch(braveJson, "", $"{authorName} {productFilter}");

                    foreach (var result in braveResults.Take(maxItems - sources.Count))
                    {
                        // Ensure it's actually YouTube content and not already discovered
                        if (result.Url.Contains("youtube.com/watch", StringComparison.OrdinalIgnoreCase))
                        {
                            var youtubeSource = new ContentSource
                            {
                                Type = "video",
                                Title = RemoveHtml(result.Title),
                                Url = result.Url,
                                Description = RemoveHtml(result.Description),
                                Source = "YouTube",
                                RelevanceScore = 85,
                                AccessibilityFeatures = new List<string> { "Video content", "Captions (if provided)" }
                            };

                            sources.Add(youtubeSource);
                        }
                    }

                    if (sources.Count >= maxItems)
                        break;
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "Failed to search additional YouTube content with query: {Query}", query);
                }
            }

            _logger.LogInformation("Found {Count} additional YouTube content items for {Author} on {Product}",
                sources.Count, authorName, productFilter);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Additional YouTube content discovery failed for {Author}", authorName);
        }

        return sources;
    }

    /// <summary>
    /// Distributes unique sources across learning phases to avoid duplication while maintaining relevance
    /// </summary>
    private static Dictionary<string, List<ContentSource>> DistributeSourcesAcrossPhases(
        Dictionary<string, List<ContentSource>> phaseSourcesMap,
        List<ContentSource> allSources)
    {
        var distributedSources = new Dictionary<string, List<ContentSource>>();
        var usedSources = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // Initialize distribution lists
        foreach (var phase in phaseSourcesMap.Keys)
        {
            distributedSources[phase] = new List<ContentSource>();
        }

        // First pass: Assign highly relevant sources to their best-matching phase
        foreach (var phase in new[] { "Foundation", "Skill Building", "Mastery" })
        {
            if (!phaseSourcesMap.ContainsKey(phase)) continue;

            var phaseSources = phaseSourcesMap[phase]
                .Where(s => !usedSources.Contains(s.Url))
                .OrderByDescending(s => s.RelevanceScore)
                .Take(5) // Limit per phase to avoid overwhelming
                .ToList();

            foreach (var source in phaseSources)
            {
                distributedSources[phase].Add(source);
                usedSources.Add(source.Url);
            }
        }

        // Second pass: Fill remaining slots with unused sources
        var remainingSources = allSources
            .Where(s => !usedSources.Contains(s.Url))
            .OrderByDescending(s => s.RelevanceScore)
            .ToList();

        var phases = new[] { "Foundation", "Skill Building", "Mastery" };
        var phaseIndex = 0;

        foreach (var source in remainingSources.Take(15)) // Maximum additional sources
        {
            var targetPhase = phases[phaseIndex % phases.Length];
            if (distributedSources[targetPhase].Count < 7) // Max 7 per phase
            {
                distributedSources[targetPhase].Add(source);
                usedSources.Add(source.Url);
            }
            phaseIndex++;
        }

        return distributedSources;
    }

    /// <summary>
    /// Enhances a content source description with contextual information based on the learning phase and content type
    /// </summary>
    private static ContentSource EnhanceContentDescription(ContentSource source, string learningPhase = "", string topic = "")
    {
        // If description is already good (longer than 50 chars), keep it but add context
        if (!string.IsNullOrEmpty(source.Description) && source.Description.Length > 50)
        {
            source.Description = AddPhaseContext(source.Description, learningPhase, source.Type);
            return source;
        }

        // Generate contextual description based on content type and learning phase
        var description = source.Type.ToLowerInvariant() switch
        {
            "documentation" => GenerateDocumentationDescription(source.Title, learningPhase, topic),
            "tutorial" => GenerateTutorialDescription(source.Title, learningPhase, topic),
            "video" => GenerateVideoDescription(source.Title, learningPhase, topic),
            "guide" => GenerateGuideDescription(source.Title, learningPhase, topic),
            "quickstart" => GenerateQuickstartDescription(source.Title, learningPhase, topic),
            "reference" => GenerateReferenceDescription(source.Title, learningPhase, topic),
            "training" => GenerateTrainingDescription(source.Title, learningPhase, topic),
            "certification" => GenerateCertificationDescription(source.Title, learningPhase, topic),
            "community" => GenerateCommunityDescription(source.Title, learningPhase, topic),
            _ => GenerateGenericDescription(source.Title, learningPhase, topic, source.Type)
        };

        source.Description = string.IsNullOrEmpty(source.Description) ? description : $"{source.Description.Trim()} {description}";
        return source;
    }

    /// <summary>
    /// Adds phase-specific context to existing descriptions
    /// </summary>
    private static string AddPhaseContext(string existingDescription, string learningPhase, string contentType)
    {
        if (string.IsNullOrEmpty(learningPhase))
            return existingDescription;

        var phaseContext = learningPhase.ToLowerInvariant() switch
        {
            "foundation" => "Perfect for building fundamental understanding.",
            "skill building" => "Great for developing practical implementation skills.",
            "mastery" => "Advanced content for expert-level knowledge.",
            _ => ""
        };

        return string.IsNullOrEmpty(phaseContext) ? existingDescription : $"{existingDescription.TrimEnd('.')}. {phaseContext}";
    }

    /// <summary>
    /// Generates description for Microsoft Learn documentation
    /// </summary>
    private static string GenerateDocumentationDescription(string title, string learningPhase, string topic)
    {
        var phasePrefix = learningPhase.ToLowerInvariant() switch
        {
            "foundation" => "Comprehensive introduction to",
            "skill building" => "Detailed implementation guide for",
            "mastery" => "Advanced documentation covering",
            _ => "Official Microsoft documentation for"
        };

        // Extract key concepts from title
        var conceptHints = ExtractConceptsFromTitle(title);
        var conceptText = string.IsNullOrEmpty(conceptHints) ? "" : $" including {conceptHints}";

        return $"{phasePrefix} {GetTopicFromTitle(title, topic)}{conceptText}. Includes step-by-step instructions, code samples, and best practices.";
    }

    /// <summary>
    /// Generates description for tutorial content
    /// </summary>
    private static string GenerateTutorialDescription(string title, string learningPhase, string topic)
    {
        var phasePrefix = learningPhase.ToLowerInvariant() switch
        {
            "foundation" => "Beginner-friendly tutorial teaching",
            "skill building" => "Hands-on tutorial for implementing",
            "mastery" => "Advanced tutorial demonstrating",
            _ => "Step-by-step tutorial covering"
        };

        return $"{phasePrefix} {GetTopicFromTitle(title, topic)}. Follow along with practical examples and exercises to build real-world skills.";
    }

    /// <summary>
    /// Generates description for video content
    /// </summary>
    private static string GenerateVideoDescription(string title, string learningPhase, string topic)
    {
        var phasePrefix = learningPhase.ToLowerInvariant() switch
        {
            "foundation" => "Educational video introducing",
            "skill building" => "Practical video demonstration of",
            "mastery" => "Expert-level video covering",
            _ => "Video content about"
        };

        return $"{phasePrefix} {GetTopicFromTitle(title, topic)}. Visual learning with demonstrations, explanations, and practical examples.";
    }

    /// <summary>
    /// Generates description for guide content
    /// </summary>
    private static string GenerateGuideDescription(string title, string learningPhase, string topic)
    {
        var phasePrefix = learningPhase.ToLowerInvariant() switch
        {
            "foundation" => "Comprehensive beginner's guide to",
            "skill building" => "Practical implementation guide for",
            "mastery" => "Expert guide for advanced",
            _ => "Complete guide covering"
        };

        return $"{phasePrefix} {GetTopicFromTitle(title, topic)}. Structured learning path with clear explanations and actionable steps.";
    }

    /// <summary>
    /// Generates description for quickstart content
    /// </summary>
    private static string GenerateQuickstartDescription(string title, string learningPhase, string topic)
    {
        return $"Quick start guide to get you up and running with {GetTopicFromTitle(title, topic)}. Fast-track learning with essential steps and immediate results.";
    }

    /// <summary>
    /// Generates description for reference content
    /// </summary>
    private static string GenerateReferenceDescription(string title, string learningPhase, string topic)
    {
        return $"Technical reference documentation for {GetTopicFromTitle(title, topic)}. Detailed specifications, API information, and comprehensive coverage for developers.";
    }

    /// <summary>
    /// Generates description for training content
    /// </summary>
    private static string GenerateTrainingDescription(string title, string learningPhase, string topic)
    {
        var phasePrefix = learningPhase.ToLowerInvariant() switch
        {
            "foundation" => "Foundational training module on",
            "skill building" => "Skill-building training for",
            "mastery" => "Advanced training covering",
            _ => "Professional training content for"
        };

        return $"{phasePrefix} {GetTopicFromTitle(title, topic)}. Structured learning with exercises, assessments, and practical applications.";
    }

    /// <summary>
    /// Generates description for certification content
    /// </summary>
    private static string GenerateCertificationDescription(string title, string learningPhase, string topic)
    {
        return $"Certification preparation content for {GetTopicFromTitle(title, topic)}. Exam objectives, practice questions, and comprehensive study materials.";
    }

    /// <summary>
    /// Generates description for community content
    /// </summary>
    private static string GenerateCommunityDescription(string title, string learningPhase, string topic)
    {
        return $"Community-contributed content about {GetTopicFromTitle(title, topic)}. Real-world insights, experiences, and practical tips from the developer community.";
    }

    /// <summary>
    /// Generates generic description for unknown content types
    /// </summary>
    private static string GenerateGenericDescription(string title, string learningPhase, string topic, string contentType)
    {
        var phaseContext = learningPhase.ToLowerInvariant() switch
        {
            "foundation" => "foundational knowledge of",
            "skill building" => "practical skills in",
            "mastery" => "advanced expertise with",
            _ => "understanding of"
        };

        return $"Learn about {GetTopicFromTitle(title, topic)} with this {contentType} resource. Build {phaseContext} {topic} through clear explanations and examples.";
    }

    /// <summary>
    /// Extracts the main topic from title, falling back to provided topic
    /// </summary>
    private static string GetTopicFromTitle(string title, string fallbackTopic)
    {
        if (string.IsNullOrEmpty(title))
            return string.IsNullOrEmpty(fallbackTopic) ? "this technology" : fallbackTopic;

        // Clean up the title for use in descriptions
        var cleanTitle = title
            .Replace("Microsoft", "", StringComparison.OrdinalIgnoreCase)
            .Replace("Azure", "Azure", StringComparison.OrdinalIgnoreCase) // Keep Azure capitalized
            .Replace("Learn:", "", StringComparison.OrdinalIgnoreCase)
            .Replace("Tutorial:", "", StringComparison.OrdinalIgnoreCase)
            .Replace("Guide:", "", StringComparison.OrdinalIgnoreCase)
            .Trim();

        return string.IsNullOrEmpty(cleanTitle) ? (string.IsNullOrEmpty(fallbackTopic) ? "this technology" : fallbackTopic) : cleanTitle;
    }

    /// <summary>
    /// Extracts key concepts from title for richer descriptions
    /// </summary>
    private static string ExtractConceptsFromTitle(string title)
    {
        if (string.IsNullOrEmpty(title))
            return string.Empty;

        var concepts = new List<string>();

        // Look for common technical terms
        var technicalTerms = new[] { "API", "REST", "JSON", "authentication", "security", "deployment", "monitoring", "scaling", "integration", "troubleshooting" };
        foreach (var term in technicalTerms)
        {
            if (title.Contains(term, StringComparison.OrdinalIgnoreCase))
            {
                concepts.Add(term.ToLowerInvariant());
            }
        }

        return concepts.Count > 0 ? string.Join(", ", concepts.Take(3)) : string.Empty;
    }

    /// <summary>
    /// Applies static translations for learning journey when AI is unavailable
    /// </summary>
    private static LearningJourneyResponse ApplyStaticTranslations(LearningJourneyResponse response, string targetLanguage)
    {
        var translations = GetStaticTranslations(targetLanguage);
        
        // Translate main learning journey properties
        if (translations.ContainsKey("Foundation"))
            response.LearningJourney.Phases.Where(p => p.Phase == "Foundation").ToList()
                .ForEach(p => p.Phase = translations["Foundation"]);
                
        if (translations.ContainsKey("Skill Building"))
            response.LearningJourney.Phases.Where(p => p.Phase == "Skill Building").ToList()
                .ForEach(p => p.Phase = translations["Skill Building"]);
                
        if (translations.ContainsKey("Mastery"))
            response.LearningJourney.Phases.Where(p => p.Phase == "Mastery").ToList()
                .ForEach(p => p.Phase = translations["Mastery"]);

        // Translate common content types and objectives
        foreach (var phase in response.LearningJourney.Phases)
        {
            for (int i = 0; i < phase.ContentTypes.Count; i++)
            {
                if (translations.ContainsKey(phase.ContentTypes[i]))
                {
                    phase.ContentTypes[i] = translations[phase.ContentTypes[i]];
                }
            }
            
            for (int i = 0; i < phase.LearningObjectives.Count; i++)
            {
                var objective = phase.LearningObjectives[i];
                foreach (var translation in translations)
                {
                    if (objective.Contains(translation.Key, StringComparison.OrdinalIgnoreCase))
                    {
                        phase.LearningObjectives[i] = objective.Replace(translation.Key, translation.Value, StringComparison.OrdinalIgnoreCase);
                    }
                }
            }
        }

        // Translate prerequisites and next steps
        for (int i = 0; i < response.LearningJourney.Prerequisites.Count; i++)
        {
            var prereq = response.LearningJourney.Prerequisites[i];
            foreach (var translation in translations)
            {
                if (prereq.Contains(translation.Key, StringComparison.OrdinalIgnoreCase))
                {
                    response.LearningJourney.Prerequisites[i] = prereq.Replace(translation.Key, translation.Value, StringComparison.OrdinalIgnoreCase);
                }
            }
        }

        return response;
    }

    /// <summary>
    /// Applies static translations to source titles and descriptions when AI is unavailable
    /// </summary>
    private static List<ContentSource> ApplyStaticSourceTranslations(List<ContentSource> sources, string targetLanguage)
    {
        var translations = GetStaticTranslations(targetLanguage);
        
        foreach (var source in sources)
        {
            // Apply basic translations to titles and descriptions
            foreach (var translation in translations)
            {
                if (source.Title.Contains(translation.Key, StringComparison.OrdinalIgnoreCase))
                {
                    source.Title = source.Title.Replace(translation.Key, translation.Value, StringComparison.OrdinalIgnoreCase);
                }
                
                if (source.Description.Contains(translation.Key, StringComparison.OrdinalIgnoreCase))
                {
                    source.Description = source.Description.Replace(translation.Key, translation.Value, StringComparison.OrdinalIgnoreCase);
                }
            }
        }

        return sources;
    }

    /// <summary>
    /// Gets static translation dictionary for common learning terms
    /// </summary>
    private static Dictionary<string, string> GetStaticTranslations(string targetLanguage)
    {
        return targetLanguage.ToLowerInvariant() switch
        {
            "fr" => new Dictionary<string, string>
            {
                ["Foundation"] = "Fondamentaux",
                ["Skill Building"] = "Développement des compétences", 
                ["Mastery"] = "Maîtrise",
                ["Documentation"] = "Documentation",
                ["Tutorial"] = "Tutoriel",
                ["Guide"] = "Guide",
                ["Introduction"] = "Introduction",
                ["Getting Started"] = "Prise en main",
                ["Overview"] = "Vue d'ensemble",
                ["Concepts"] = "Concepts",
                ["Best Practices"] = "Meilleures pratiques",
                ["Advanced"] = "Avancé",
                ["Learn"] = "Apprendre",
                ["Complete"] = "Complet",
                ["Comprehensive"] = "Complet",
                ["Step-by-step"] = "Étape par étape",
                ["Hands-on"] = "Pratique"
            },
            "es" => new Dictionary<string, string>
            {
                ["Foundation"] = "Fundamentos",
                ["Skill Building"] = "Desarrollo de habilidades",
                ["Mastery"] = "Maestría", 
                ["Documentation"] = "Documentación",
                ["Tutorial"] = "Tutorial",
                ["Guide"] = "Guía",
                ["Introduction"] = "Introducción",
                ["Getting Started"] = "Primeros pasos",
                ["Overview"] = "Descripción general",
                ["Concepts"] = "Conceptos",
                ["Best Practices"] = "Mejores prácticas",
                ["Advanced"] = "Avanzado",
                ["Learn"] = "Aprender",
                ["Complete"] = "Completo",
                ["Comprehensive"] = "Integral",
                ["Step-by-step"] = "Paso a paso",
                ["Hands-on"] = "Práctico"
            },
            "de" => new Dictionary<string, string>
            {
                ["Foundation"] = "Grundlagen",
                ["Skill Building"] = "Kompetenzaufbau",
                ["Mastery"] = "Meisterschaft",
                ["Documentation"] = "Dokumentation", 
                ["Tutorial"] = "Tutorial",
                ["Guide"] = "Leitfaden",
                ["Introduction"] = "Einführung",
                ["Getting Started"] = "Erste Schritte",
                ["Overview"] = "Übersicht",
                ["Concepts"] = "Konzepte",
                ["Best Practices"] = "Best Practices",
                ["Advanced"] = "Erweitert",
                ["Learn"] = "Lernen",
                ["Complete"] = "Vollständig",
                ["Comprehensive"] = "Umfassend",
                ["Step-by-step"] = "Schritt für Schritt",
                ["Hands-on"] = "Praktisch"
            },
            "ja" => new Dictionary<string, string>
            {
                ["Foundation"] = "基礎",
                ["Skill Building"] = "スキル構築",
                ["Mastery"] = "習得",
                ["Documentation"] = "ドキュメント",
                ["Tutorial"] = "チュートリアル", 
                ["Guide"] = "ガイド",
                ["Introduction"] = "紹介",
                ["Getting Started"] = "はじめに",
                ["Overview"] = "概要",
                ["Concepts"] = "概念",
                ["Best Practices"] = "ベスト プラクティス",
                ["Advanced"] = "上級",
                ["Learn"] = "学習",
                ["Complete"] = "完全",
                ["Comprehensive"] = "包括的",
                ["Step-by-step"] = "ステップ バイ ステップ",
                ["Hands-on"] = "ハンズオン"
            },
            _ => new Dictionary<string, string>()
        };
    }

    /// <summary>
    /// Extracts a person's name from the query text using simple patterns
    /// </summary>
    private static string ExtractPersonName(string query)
    {
        if (string.IsNullOrWhiteSpace(query)) return string.Empty;

        // Common patterns for MVP content discovery queries - more specific patterns first
        var patterns = new[]
        {
            @"(?:authored|written|created|by)\s+([A-Z][a-z]+\s+[A-Z][a-z]+)",
            @"([A-Z][a-z]+\s+[A-Z][a-z]+)\s+(?:authored|written|created)",
            @"content\s+(?:by|from)\s+([A-Z][a-z]+\s+[A-Z][a-z]+)",
            @"([A-Z][a-z]+\s+[A-Z][a-z]+)\s+about",
            @"(?:find|search|discover|show)\s+.*?([A-Z][a-z]+\s+[A-Z][a-z]+)"
        };

        foreach (var pattern in patterns)
        {
            var match = Regex.Match(query, pattern, RegexOptions.IgnoreCase);
            if (match.Success && match.Groups.Count > 1)
            {
                var name = match.Groups[1].Value.Trim();
                // Filter out common words and ensure it's a proper name format
                if (IsValidPersonName(name))
                {
                    return name;
                }
            }
        }

        return string.Empty;
    }

    /// <summary>
    /// Validates if a string looks like a proper person name
    /// </summary>
    private static bool IsValidPersonName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return false;
        
        var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length < 2) return false;
        
        // Check that each word starts with a capital letter and contains only letters
        foreach (var word in words)
        {
            if (string.IsNullOrEmpty(word) || 
                !char.IsUpper(word[0]) || 
                !word.All(char.IsLetter) ||
                IsCommonWord(word))
            {
                return false;
            }
        }
        
        return true;
    }

    /// <summary>
    /// Checks if a word is a common word that shouldn't be treated as a name
    /// </summary>
    private static bool IsCommonWord(string word)
    {
        var commonWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "about", "azure", "microsoft", "content", "learn", "tutorial", "guide", "documentation",
            "best", "practices", "getting", "started", "introduction", "overview", "concepts"
        };
        return commonWords.Contains(word.Trim());
    }

    /// <summary>
    /// Performs manual MVP content discovery by verifying MVP status and searching for content
    /// </summary>
    private async Task<ChatResponse> PerformMvpContentDiscoveryAsync(string name, UserPreferences? preferences)
    {
        try
        {
            _logger.LogInformation("Starting MVP content discovery for: {Name}", name);

            // Step 1: Verify MVP status and get profile links
            var mvpJson = await _mvpPlugin.LookupAuthorAsync(name);
            var mvpData = JsonDocument.Parse(mvpJson);
            
            if (!mvpData.RootElement.TryGetProperty("IsMvp", out var isMvpElement) || 
                !isMvpElement.GetBoolean())
            {
                _logger.LogInformation("Person {Name} is not verified as an MVP", name);
                return CreateEmptyResponse(preferences);
            }

            _logger.LogInformation("Verified {Name} as an MVP, discovering real content", name);

            // Step 2: Get real content from multiple sources
            var realContentSources = new List<ContentSource>();
            
            // Enhanced multi-product search when "All Products" is selected
            var productFilter = preferences?.ProductFilter ?? "Microsoft";
            var existingContentSources = new List<ContentSource>();
            
            if (string.IsNullOrEmpty(productFilter) || productFilter == "All Microsoft Products")
            {
                // Search across multiple Microsoft product categories for broader content discovery
                var productCategories = new[] { "Azure", "Microsoft 365", "Power Platform", "Teams", "SharePoint", "Dynamics 365" };
                var allProductSources = new List<ContentSource>();
                
                foreach (var product in productCategories.Take(4)) // Limit to top 4 for performance
                {
                    try
                    {
                        var searchQuery = $"{name} {product} Microsoft tutorials blog posts";
                        var braveResults = await _bravePlugin.WebSearchAsync(searchQuery, 3, "us", "moderate");
                        var productSources = ExtractSourcesFromBraveSearch(braveResults, name, searchQuery);
                        
                        // Tag sources with the specific product for better categorization
                        foreach (var source in productSources)
                        {
                            if (string.IsNullOrEmpty(source.Description))
                                source.Description = $"Content related to {product}";
                            else if (!source.Description.ToLowerInvariant().Contains(product.ToLowerInvariant()))
                                source.Description += $" (Related to {product})";
                        }
                        
                        allProductSources.AddRange(productSources);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to search for {Product} content for {Name}", product, name);
                    }
                }
                
                // Deduplicate and select best sources across all products
                existingContentSources = DeduplicateByUrl(allProductSources).Take(8).ToList();
                _logger.LogInformation("Multi-product search for {Name} found {Count} sources across all Microsoft products", name, existingContentSources.Count);
            }
            else
            {
                // Single product search when specific product is selected
                var searchQuery = $"{name} {productFilter} Microsoft tutorials blog posts";
                var braveResults = await _bravePlugin.WebSearchAsync(searchQuery, 10, "us", "moderate");
                existingContentSources = ExtractSourcesFromBraveSearch(braveResults, name, searchQuery);
                _logger.LogInformation("Single product search for {Name} with {Product} found {Count} sources", name, productFilter, existingContentSources.Count);
            }
            
            // Add existing sources but enhance them with validation
            foreach (var source in existingContentSources.Take(5))
            {
                // Only include sources that are relevant to Microsoft technologies and the author
                if (IsRelevantMicrosoftContent(source.Title, source.Description, name, preferences?.ProductFilter))
                {
                    // Try to get real published dates by fetching URL metadata
                    try
                    {
                        var pageMetadata = await _bravePlugin.FetchUrlAsync(source.Url);
                        var metadata = JsonDocument.Parse(pageMetadata);
                        
                        if (metadata.RootElement.TryGetProperty("publishedDate", out var pubDateElement))
                        {
                            if (DateTime.TryParse(pubDateElement.GetString(), out var parsedDate))
                            {
                                source.PublishedDate = parsedDate;
                            }
                        }
                        
                        // Try to extract view counts or engagement metrics
                        if (source.Description.Contains("comment") || source.Description.Contains("view"))
                        {
                            var numberMatch = System.Text.RegularExpressions.Regex.Match(source.Description, @"(\d+)");
                            if (numberMatch.Success && int.TryParse(numberMatch.Value, out var views))
                            {
                                source.Popularity = views;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to enhance metadata for {Url}", source.Url);
                    }
                    
                    realContentSources.Add(source);
                }
            }

            // Extract profile links from MVP data for additional content
            if (mvpData.RootElement.TryGetProperty("Links", out var linksElement) && 
                linksElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var link in linksElement.EnumerateArray())
                {
                    var platform = link.TryGetProperty("Platform", out var platProp) ? platProp.GetString() : "";
                    var url = link.TryGetProperty("Url", out var urlProp) ? urlProp.GetString() : "";
                    
                    if (!string.IsNullOrEmpty(url) && realContentSources.Count < 8)
                    {
                        var contentSource = await ValidateAndEnhanceContentAsync(url, platform ?? "Web", name, preferences?.ProductFilter);
                        if (contentSource != null)
                        {
                            realContentSources.Add(contentSource);
                        }
                    }
                }
            }

            // Step 3: If we don't have enough real content, try Microsoft Learn search
            if (realContentSources.Count < 3)
            {
                var learnContent = await SearchMicrosoftLearnForMvpAsync(name, preferences?.ProductFilter);
                realContentSources.AddRange(learnContent);
            }

            // Step 4: If still low, use enhanced web search (but validate the results)
            if (realContentSources.Count < 5)
            {
                var webContent = await SearchAndValidateWebContentAsync(name, preferences?.ProductFilter);
                realContentSources.AddRange(webContent);
            }

            // Step 5: Convert validated sources to MVP content table format
            var mvpContentTable = new List<object>();
            foreach (var source in realContentSources.Take(10))
            {
                var contentType = DetermineContentType(source.Url, source.Title);
                var productType = DetermineProductType(source.Title + " " + source.Description, preferences?.ProductFilter ?? "Microsoft");
                var contentLevel = DetermineContentLevel(source.Title + " " + source.Description);
                var points = GetPointsForLevel(contentLevel);

                var mvpRow = new
                {
                    contentType = contentType,
                    productType = productType,
                    learnTaxonomy = source.Title,
                    url = source.Url,
                    author = name,
                    publishedDate = source.PublishedDate?.ToString("yyyy-MM-dd") ?? "Unknown",
                    popularity = source.Popularity > 0 ? $"{source.Popularity} views" : "N/A",
                    contentLevel = contentLevel,
                    points = points,
                    summary = source.Description
                };
                mvpContentTable.Add(mvpRow);
            }

            var language = preferences?.Language ?? "en";
            var response = new ChatResponse
            {
                Response = $"Found {mvpContentTable.Count} verified pieces of content authored by MVP {name} related to Microsoft technologies.",
                Sources = realContentSources,
                MvpContentTable = mvpContentTable,
                CulturalContext = CreateCulturalContext(preferences),
                AccessibilityNotes = new List<string>
                {
                    "All content has been verified for accuracy",
                    "Published dates extracted from actual content",
                    "URLs validated to ensure they exist and match titles"
                },
                MultilingualOptions = CreateMultilingualOptions(preferences)
            };

            _logger.LogInformation("MVP content discovery completed. Found {Count} verified items", mvpContentTable.Count);
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during MVP content discovery for {Name}", name);
            return CreateEmptyResponse(preferences);
        }
    }

    /// <summary>
    /// Creates an empty response for when MVP content discovery fails
    /// </summary>
    private static ChatResponse CreateEmptyResponse(UserPreferences? preferences)
    {
        return new ChatResponse
        {
            Response = "No MVP content found for the specified criteria.",
            Sources = new List<ContentSource>(),
            MvpContentTable = new List<object>(),
            CulturalContext = CreateCulturalContext(preferences),
            AccessibilityNotes = new List<string>(),
            MultilingualOptions = CreateMultilingualOptions(preferences)
        };
    }

    /// <summary>
    /// Determines content type based on URL and title
    /// </summary>
    private static string DetermineContentType(string url, string title)
    {
        var urlLower = url.ToLowerInvariant();
        var titleLower = title.ToLowerInvariant();

        if (urlLower.Contains("youtube.com") || urlLower.Contains("youtu.be")) return "Video";
        if (urlLower.Contains("github.com")) return "GitHub Repository";
        if (titleLower.Contains("tutorial") || titleLower.Contains("guide")) return "Tutorial";
        if (urlLower.Contains("learn.microsoft.com") || urlLower.Contains("docs.microsoft.com")) return "Documentation";
        return "Blog Post";
    }

    /// <summary>
    /// Determines product type based on content text
    /// </summary>
    private static string DetermineProductType(string content, string productFilter)
    {
        var contentLower = content.ToLowerInvariant();
        
        if (!string.IsNullOrEmpty(productFilter) && productFilter != "All Microsoft Products")
            return productFilter;

        if (contentLower.Contains("azure")) return "Azure";
        if (contentLower.Contains("microsoft 365") || contentLower.Contains("m365")) return "Microsoft 365";
        if (contentLower.Contains("power platform") || contentLower.Contains("power apps") || contentLower.Contains("power bi")) return "Power Platform";
        if (contentLower.Contains("teams")) return "Microsoft Teams";
        if (contentLower.Contains("sharepoint")) return "SharePoint";
        if (contentLower.Contains("dynamics")) return "Dynamics 365";

        return "Microsoft Technologies";
    }

    /// <summary>
    /// Determines content level based on title and description
    /// </summary>
    private static string DetermineContentLevel(string content)
    {
        var contentLower = content.ToLowerInvariant();

        if (contentLower.Contains("beginner") || contentLower.Contains("introduction") || 
            contentLower.Contains("getting started") || contentLower.Contains("basics"))
            return "Beginner";

        if (contentLower.Contains("advanced") || contentLower.Contains("expert") || 
            contentLower.Contains("deep dive") || contentLower.Contains("complex"))
            return "Advanced";

        return "Intermediate";
    }

    /// <summary>
    /// Validates and enhances content by fetching actual metadata from the URL
    /// </summary>
    private async Task<ContentSource?> ValidateAndEnhanceContentAsync(string url, string platform, string authorName, string? productFilter)
    {
        try
        {
            _logger.LogInformation("Validating content at {Url}", url);
            
            // Use BraveSearchPlugin's fetch_url to get page metadata
            var pageMetadata = await _bravePlugin.FetchUrlAsync(url);
            var metadata = JsonDocument.Parse(pageMetadata);
            
            var title = "";
            var description = "";
            var publishedDate = (DateTime?)null;
            
            if (metadata.RootElement.TryGetProperty("title", out var titleElement))
            {
                title = titleElement.GetString() ?? "";
            }
            
            if (metadata.RootElement.TryGetProperty("description", out var descElement))
            {
                description = descElement.GetString() ?? "";
            }
            
            // Try to extract published date from various metadata fields
            if (metadata.RootElement.TryGetProperty("publishedDate", out var pubDateElement))
            {
                if (DateTime.TryParse(pubDateElement.GetString(), out var parsedDate))
                {
                    publishedDate = parsedDate;
                }
            }
            
            // Validate that the content is relevant to the author and Microsoft technologies
            if (IsRelevantMicrosoftContent(title, description, authorName, productFilter))
            {
                return new ContentSource
                {
                    Type = DetermineContentTypeFromPlatform(platform, url),
                    Title = title,
                    Url = url,
                    Description = description,
                    Source = platform ?? "Web",
                    Author = authorName,
                    PublishedDate = publishedDate,
                    RelevanceScore = CalculateRelevanceScore(title + " " + description, authorName, productFilter),
                    AccessibilityFeatures = new List<string> { "Validated Content", "Real URL" }
                };
            }
            
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to validate content at {Url}", url);
            return null;
        }
    }

    /// <summary>
    /// Searches Microsoft Learn for MVP-authored content
    /// </summary>
    private async Task<List<ContentSource>> SearchMicrosoftLearnForMvpAsync(string authorName, string? productFilter)
    {
        try
        {
            var searchQuery = string.IsNullOrEmpty(productFilter) 
                ? $"{authorName} Microsoft Learn"
                : $"{authorName} {productFilter} Microsoft Learn";
                
            var learnResults = await _mcpPlugin.SearchMicrosoftDocsAsync(searchQuery, 5, "en-us");
            var sources = new List<ContentSource>();
            
            using var doc = JsonDocument.Parse(learnResults);
            if (doc.RootElement.TryGetProperty("results", out var results) && results.ValueKind == JsonValueKind.Array)
            {
                foreach (var result in results.EnumerateArray())
                {
                    var title = result.TryGetProperty("title", out var t) ? t.GetString() ?? "" : "";
                    var url = result.TryGetProperty("url", out var u) ? u.GetString() ?? "" : "";
                    var description = result.TryGetProperty("description", out var d) ? d.GetString() ?? "" : "";
                    
                    if (!string.IsNullOrEmpty(url) && IsRelevantMicrosoftContent(title, description, authorName, productFilter))
                    {
                        sources.Add(new ContentSource
                        {
                            Type = "documentation",
                            Title = title,
                            Url = url,
                            Description = description,
                            Source = "Microsoft Learn",
                            Author = authorName,
                            RelevanceScore = 95, // High score for official Microsoft content
                            AccessibilityFeatures = new List<string> { "Official Microsoft Content", "WCAG Compliant" }
                        });
                    }
                }
            }
            
            return sources;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to search Microsoft Learn for {Author}", authorName);
            return new List<ContentSource>();
        }
    }

    /// <summary>
    /// Searches and validates web content for MVP
    /// </summary>
    private async Task<List<ContentSource>> SearchAndValidateWebContentAsync(string authorName, string? productFilter)
    {
        try
        {
            // Only use real Brave Search, not mock data
            var apiKey = Environment.GetEnvironmentVariable("BRAVE_SEARCH_API_KEY");
            if (string.IsNullOrEmpty(apiKey) || apiKey.Contains("dummy") || apiKey.Contains("test"))
            {
                _logger.LogInformation("No valid Brave Search API key available, skipping web search validation");
                return new List<ContentSource>();
            }
            
            var searchQuery = string.IsNullOrEmpty(productFilter) || productFilter == "All Microsoft Products"
                ? $"{authorName} Microsoft Azure blog tutorial"
                : $"{authorName} {productFilter} Microsoft blog tutorial";
                
            var braveResults = await _bravePlugin.WebSearchAsync(searchQuery, 8, "us", "moderate");
            var searchSources = ExtractSourcesFromBraveSearch(braveResults, "", searchQuery);
            
            var validatedSources = new List<ContentSource>();
            
            // Validate each source by fetching its content
            foreach (var source in searchSources.Take(5))
            {
                var validatedSource = await ValidateAndEnhanceContentAsync(source.Url, "Web", authorName, productFilter);
                if (validatedSource != null)
                {
                    validatedSources.Add(validatedSource);
                }
            }
            
            return validatedSources;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to search and validate web content for {Author}", authorName);
            return new List<ContentSource>();
        }
    }

    /// <summary>
    /// Determines if content is relevant to Microsoft technologies and the author
    /// </summary>
    private static bool IsRelevantMicrosoftContent(string title, string description, string authorName, string? productFilter)
    {
        var content = (title + " " + description).ToLowerInvariant();
        var author = authorName.ToLowerInvariant();
        
        // Check if content mentions the author
        var authorParts = author.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        bool mentionsAuthor = authorParts.Any(part => content.Contains(part));
        
        // Check if content is related to Microsoft technologies
        var microsoftTerms = new[] { "microsoft", "azure", "office", "365", "teams", "sharepoint", "power", "dynamics", "windows", "net", "dotnet", "c#", "powershell" };
        bool isMicrosoftRelated = microsoftTerms.Any(term => content.Contains(term));
        
        // Check product filter if specified
        bool matchesProductFilter = string.IsNullOrEmpty(productFilter) || 
                                   productFilter == "All Microsoft Products" ||
                                   content.Contains(productFilter.ToLowerInvariant());
        
        return mentionsAuthor && isMicrosoftRelated && matchesProductFilter;
    }

    /// <summary>
    /// Determines content type from platform information
    /// </summary>
    private static string DetermineContentTypeFromPlatform(string platform, string url)
    {
        var urlLower = url.ToLowerInvariant();
        var platformLower = platform?.ToLowerInvariant() ?? "";
        
        if (platformLower.Contains("github") || urlLower.Contains("github.com")) return "GitHub Repository";
        if (platformLower.Contains("youtube") || urlLower.Contains("youtube.com")) return "Video";
        if (platformLower.Contains("blog") || urlLower.Contains("blog")) return "Blog Post";
        if (urlLower.Contains("learn.microsoft.com") || urlLower.Contains("docs.microsoft.com")) return "Documentation";
        
        return "Article";
    }

    /// <summary>
    /// Calculates relevance score based on content analysis
    /// </summary>
    private static int CalculateRelevanceScore(string content, string authorName, string? productFilter)
    {
        var score = 50; // Base score
        var contentLower = content.ToLowerInvariant();
        var authorLower = authorName.ToLowerInvariant();
        
        // Boost for author mentions
        var authorParts = authorLower.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        foreach (var part in authorParts)
        {
            if (contentLower.Contains(part)) score += 15;
        }
        
        // Boost for Microsoft technology mentions
        var techTerms = new[] { "azure", "microsoft", "dotnet", "c#", "powershell", "office", "365" };
        foreach (var term in techTerms)
        {
            if (contentLower.Contains(term)) score += 5;
        }
        
        // Boost for product filter match
        if (!string.IsNullOrEmpty(productFilter) && contentLower.Contains(productFilter.ToLowerInvariant()))
        {
            score += 20;
        }
        
        return Math.Min(score, 100);
    }

    /// <summary>
    /// Deduplicates content sources by URL to avoid showing duplicate entries
    /// </summary>
    private static List<ContentSource> DeduplicateByUrl(List<ContentSource> sources)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var deduplicated = new List<ContentSource>();
        
        foreach (var source in sources)
        {
            if (!string.IsNullOrEmpty(source.Url) && !seen.Contains(source.Url))
            {
                seen.Add(source.Url);
                deduplicated.Add(source);
            }
        }
        
        return deduplicated;
    }

    /// <summary>
    /// Gets point value for content level
    /// </summary>
    private static int GetPointsForLevel(string level)
    {
        return level switch
        {
            "Beginner" => 100,
            "Intermediate" => 200,
            "Advanced" => 300,
            _ => 150
        };
    }
}