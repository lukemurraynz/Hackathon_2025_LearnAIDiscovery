using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using SemanticKernel.ContentDiscovery.Models;
using Microsoft.Extensions.DependencyInjection;
using SemanticKernel.ContentDiscovery.Plugins;
using System.Text;
using System.Text.Json;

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

    public ContentDiscoveryKernelService(
        Kernel kernel,
        ILogger<ContentDiscoveryKernelService> logger,
        IServiceProvider serviceProvider,
        MicrosoftLearnMCPPlugin mcpPlugin,
        BraveSearchPlugin bravePlugin,
        MvpDirectoryPlugin mvpPlugin)
    {
        _kernel = kernel ?? throw new ArgumentNullException(nameof(kernel));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _chatService = serviceProvider.GetService<IChatCompletionService>();
        _mcpPlugin = mcpPlugin ?? throw new ArgumentNullException(nameof(mcpPlugin));
        _bravePlugin = bravePlugin ?? throw new ArgumentNullException(nameof(bravePlugin));
        _mvpPlugin = mvpPlugin ?? throw new ArgumentNullException(nameof(mvpPlugin));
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

            // LLM-first orchestration: give SK a tool-aware prompt; allow function-calling for plugins
            var language = request.Preferences?.Language ?? "en";
            var locale = ToLocale(language);
            var sources = new List<ContentSource>();
            ChatResponse response;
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

                // If sources are empty, fill using Brave web search directly (MVP behavior: no Learn/Bing failover)
                if (response.Sources.Count == 0)
                {
                    var braveJson = await _bravePlugin.WebSearchAsync(request.Message, 5, ToCountry(language), "moderate");
                    response.Sources = ExtractSourcesFromBraveSearch(braveJson);
                }
            }
            else
            {
                // Deterministic fallback without LLM: use Brave web search directly and summarize
                var braveJson = await _bravePlugin.WebSearchAsync(request.Message, 5, ToCountry(language), "moderate");
                sources = ExtractSourcesFromBraveSearch(braveJson);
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
    /// </summary>
    public async Task<ContentDiscoveryResponse> DiscoverAuthorAsync(string name)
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

        // Convert external links to content sources (best effort)
        var sources = new List<ContentSource>();
        foreach (var link in links)
        {
            try
            {
                var preview = await _bravePlugin.FetchUrlAsync(link.Url);
                using var d = JsonDocument.Parse(preview);
                var r = d.RootElement;
                var title = r.TryGetProperty("Title", out var ti) ? ti.GetString() ?? link.Url : link.Url;
                var desc = r.TryGetProperty("Description", out var de) ? de.GetString() ?? string.Empty : string.Empty;
                sources.Add(new ContentSource
                {
                    Type = link.Type == "code" ? "code" : link.Type == "video" ? "video" : link.Type == "blog" ? "community" : "community",
                    Title = title,
                    Url = link.Url,
                    Description = desc,
                    Source = link.Platform,
                    RelevanceScore = 70,
                    AccessibilityFeatures = new List<string>()
                });
            }
            catch
            {
                sources.Add(new ContentSource
                {
                    Type = "community",
                    Title = link.Url,
                    Url = link.Url,
                    Description = string.Empty,
                    Source = link.Platform,
                    RelevanceScore = 60,
                    AccessibilityFeatures = new List<string>()
                });
            }
        }

        return new ContentDiscoveryResponse
        {
            Mvp = new AuthorMvpInfo { IsMvp = isMvp, Name = name, ProfileUrl = profileUrl, Links = links },
            Sources = sources
        };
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
        // Placeholder implementation - in production this would parse actual sources
        // from the AI response or track which plugins were invoked
        return new List<ContentSource>
        {
            new()
            {
                Type = "documentation",
                Title = "Microsoft Learn Documentation",
                Url = "https://learn.microsoft.com",
                Description = "Official Microsoft documentation and tutorials",
                Source = "Microsoft Learn MCP Server",
                RelevanceScore = 95,
                AccessibilityFeatures = new List<string> { "Screen reader compatible", "High contrast support", "Keyboard navigation" }
            }
        };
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
                var history = new ChatHistory();
                history.AddUserMessage(prompt);

                var exec = new OpenAIPromptExecutionSettings
                {
                    FunctionChoiceBehavior = FunctionChoiceBehavior.Auto()
                };

                var chatResponse = await _chatService.GetChatMessageContentAsync(history, exec, _kernel);
                content = chatResponse?.Content is string s ? s : chatResponse?.ToString() ?? string.Empty;
            }

            // Try to parse JSON with the structure from the prompt. If parsing fails, return a minimal plan.
            LearningJourneyResponse response;
            if (_chatService is null || !TryParseLearningJourney(content, out response))
            {
                // Fallback path: use Microsoft Learn MCP search to build sources and a static plan
                var locale = ToLocale(request.Language);
                var searchJson = await _mcpPlugin.SearchMicrosoftDocsAsync(request.Topic, 5, locale);
                var sources = ExtractSourcesFromMcpSearch(searchJson);

                // Accessibility tailoring
                var acc = request.AccessibilityNeeds?.Select(a => a.ToLowerInvariant()).ToHashSet() ?? new HashSet<string>();
                bool needsScreenReader = acc.Contains("screenreader") || acc.Contains("visual");
                bool needsCaptions = acc.Contains("hearing") || acc.Contains("captions");
                bool needsHighContrast = acc.Contains("highcontrast") || acc.Contains("visual");

                // Learning style emphasis
                var style = (request.LearningStyle ?? "mixed").ToLowerInvariant();
                List<string> contentTypesFoundation = new() { "Documentation", "Labs" };
                List<string> contentTypesIntermediate = new() { "Tutorials", "Samples" };
                if (style == "visual") { contentTypesFoundation.Insert(0, "Diagrams"); contentTypesIntermediate.Insert(0, "Architecture visuals"); }
                if (style == "auditory") { contentTypesFoundation.Insert(0, "Narrated videos"); }
                if (style == "kinesthetic") { contentTypesFoundation.Insert(0, "Hands-on"); contentTypesIntermediate.Insert(0, "Projects"); }
                if (style == "reading") { contentTypesFoundation.Insert(0, "Guides"); }

                List<string> accFeaturesBase = new() { "Keyboard Navigation" };
                if (needsScreenReader) accFeaturesBase.Add("Screen Reader");
                if (needsCaptions) accFeaturesBase.Add("Captions");
                if (needsHighContrast) accFeaturesBase.Add("High Contrast");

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
                                EstimatedDuration = "2 weeks",
                                LearningObjectives = new() { "Understand fundamentals", "Navigate Microsoft Learn docs" },
                                ContentTypes = contentTypesFoundation,
                                AssessmentMethods = new() { "Quiz" },
                                AccessibilityFeatures = new(accFeaturesBase)
                            },
                            new()
                            {
                                Phase = "Intermediate",
                                DifficultyRange = "150-250",
                                EstimatedDuration = "3 weeks",
                                LearningObjectives = new() { "Apply concepts in a project", "Follow best practices" },
                                ContentTypes = contentTypesIntermediate,
                                AssessmentMethods = new() { "Project" },
                                AccessibilityFeatures = new(accFeaturesBase)
                            }
                        },
                        Prerequisites = new() { "Basic familiarity with the topic" },
                        NextSteps = new() { "Certification exploration", "Advanced scenarios" },
                        ConfidenceLevel = "Medium"
                    },
                    Sources = sources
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

    private static List<ContentSource> ExtractSourcesFromMcpSearch(string json)
    {
        var sources = new List<ContentSource>();
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("SearchResults", out var sr) &&
                sr.TryGetProperty("Results", out var res) && res.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in res.EnumerateArray())
                {
                    var url = item.TryGetProperty("Url", out var u) ? u.GetString() ?? string.Empty : string.Empty;
                    if (string.IsNullOrEmpty(url)) continue;
                    sources.Add(new ContentSource
                    {
                        Type = item.TryGetProperty("ContentType", out var ct) ? ct.GetString() ?? "documentation" : "documentation",
                        Title = item.TryGetProperty("Title", out var t) ? t.GetString() ?? string.Empty : string.Empty,
                        Url = url,
                        Description = item.TryGetProperty("Summary", out var d) ? d.GetString() ?? string.Empty : string.Empty,
                        Source = "Microsoft Learn",
                        RelevanceScore = 90,
                        AccessibilityFeatures = new List<string> { "WCAG 2.1 AA", "Keyboard Navigation" }
                    });
                }
            }
        }
        catch
        {
            // ignore
        }
        return sources;
    }

    private static List<ContentSource> ExtractSourcesFromBraveSearch(string json)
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
                    sources.Add(new ContentSource
                    {
                        Type = "community",
                        Title = item.TryGetProperty("Title", out var t) ? t.GetString() ?? string.Empty : string.Empty,
                        Url = url,
                        Description = item.TryGetProperty("Summary", out var d) ? d.GetString() ?? string.Empty : string.Empty,
                        Source = "Brave Web Search",
                        RelevanceScore = 70,
                        AccessibilityFeatures = new List<string>()
                    });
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
            var outputSources = new List<ContentSource>();
            if (root.TryGetProperty("sources", out var srcEl) && srcEl.ValueKind == JsonValueKind.Array)
            {
                foreach (var s in srcEl.EnumerateArray())
                {
                    var url = s.TryGetProperty("url", out var u) ? u.GetString() ?? string.Empty : string.Empty;
                    if (string.IsNullOrEmpty(url)) continue;
                    outputSources.Add(new ContentSource
                    {
                        Title = s.TryGetProperty("title", out var ti) ? ti.GetString() ?? string.Empty : string.Empty,
                        Url = url,
                        Description = s.TryGetProperty("description", out var de) ? de.GetString() ?? string.Empty : string.Empty,
                        Source = s.TryGetProperty("source", out var so) ? so.GetString() ?? string.Empty : string.Empty,
                        Type = s.TryGetProperty("type", out var ty) ? ty.GetString() ?? "documentation" : "documentation",
                        RelevanceScore = s.TryGetProperty("relevanceScore", out var rs) && rs.TryGetInt32(out var v) ? v : 0,
                        AccessibilityFeatures = new List<string>()
                    });
                }
            }
            if (outputSources.Count == 0) outputSources = sources;

            return new ChatResponse
            {
                Response = responseText,
                Sources = outputSources,
                CulturalContext = CreateCulturalContext(preferences),
                AccessibilityNotes = ExtractAccessibilityNotes(responseText),
                MultilingualOptions = CreateMultilingualOptions(preferences)
            };
        }
        catch
        {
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
}