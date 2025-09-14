using System.ServiceModel.Syndication;
using System.Text.RegularExpressions;
using System.Xml;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using AzureUpdatesGenerator.Models;
using System.Text.Json;
using System.Diagnostics;
using Polly;
using Polly.Extensions.Http;

namespace AzureUpdatesGenerator.Services;

public class RssParsingService : IRssParsingService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<RssParsingService> _logger;
    private readonly IConfiguration _configuration;
    private readonly RssFeedsConfiguration _feedsConfiguration;
    private readonly IAsyncPolicy<HttpResponseMessage> _retryPolicy;

    public RssParsingService(HttpClient httpClient, ILogger<RssParsingService> logger, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _logger = logger;
        _configuration = configuration;
        
        // Load RSS feeds configuration
        _feedsConfiguration = LoadFeedsConfiguration();
        
        // Configure resilient HTTP policy following Microsoft's resilient coding patterns
        _retryPolicy = Policy
            .HandleResult<HttpResponseMessage>(r => !r.IsSuccessStatusCode)
            .Or<HttpRequestException>()
            .Or<TaskCanceledException>()
            .WaitAndRetryAsync(
                retryCount: _feedsConfiguration.GlobalSettings.RetryCount,
                sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(_feedsConfiguration.GlobalSettings.RetryDelay * retryAttempt),
                onRetry: (outcome, timespan, retryCount, context) =>
                {
                    _logger.LogWarning("RSS feed fetch attempt {RetryCount} failed. Waiting {Delay}s before next retry. Error: {Error}",
                        retryCount, timespan.TotalSeconds, outcome.Exception?.Message ?? outcome.Result?.StatusCode.ToString());
                });

        // Configure HTTP client with global settings
        _httpClient.DefaultRequestHeaders.Add("User-Agent", _feedsConfiguration.GlobalSettings.UserAgent);
        _httpClient.Timeout = TimeSpan.FromSeconds(_feedsConfiguration.GlobalSettings.Timeout);
    }

    private RssFeedsConfiguration LoadFeedsConfiguration()
    {
        try
        {
            var configPath = Path.Combine(Directory.GetCurrentDirectory(), "rss-feeds.json");
            if (!File.Exists(configPath))
            {
                _logger.LogWarning("RSS feeds configuration file not found at {Path}. Using default configuration.", configPath);
                return CreateDefaultConfiguration();
            }

            var jsonContent = File.ReadAllText(configPath);
            var config = JsonSerializer.Deserialize<RssFeedsConfiguration>(jsonContent);
            
            if (config == null)
            {
                _logger.LogError("Failed to deserialize RSS feeds configuration. Using default configuration.");
                return CreateDefaultConfiguration();
            }

            _logger.LogInformation("Loaded RSS feeds configuration with {FeedCount} feeds", config.Feeds.Count);
            return config;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading RSS feeds configuration. Using default configuration.");
            return CreateDefaultConfiguration();
        }
    }

    private RssFeedsConfiguration CreateDefaultConfiguration()
    {
        return new RssFeedsConfiguration
        {
            Feeds = new List<RssFeedDefinition>
            {
                new()
                {
                    Id = "azure-blog",
                    Name = "Microsoft Azure Blog",
                    Url = "https://azure.microsoft.com/en-us/blog/feed/",
                    Enabled = true,
                    Priority = "high",
                    Category = "announcements",
                    MaxItems = 10
                }
            }
        };
    }

    public async Task<List<AzureUpdate>> GetLatestUpdatesAsync(int maxUpdates = 10, int daysLookback = 7)
    {
        try
        {
            var enabledFeeds = _feedsConfiguration.Feeds.Where(f => f.Enabled).ToList();
            if (!enabledFeeds.Any())
            {
                _logger.LogWarning("No enabled RSS feeds found in configuration");
                return new List<AzureUpdate>();
            }

            _logger.LogInformation("Fetching updates from {FeedCount} enabled RSS feeds", enabledFeeds.Count);

            var tasks = new List<Task<RssFeedResult>>();
            
            // Fetch feeds in parallel if enabled, otherwise sequentially
            if (_feedsConfiguration.GlobalSettings.EnableParallelFetching)
            {
                tasks.AddRange(enabledFeeds.Select(FetchFeedAsync));
                await Task.WhenAll(tasks);
            }
            else
            {
                foreach (var feed in enabledFeeds)
                {
                    tasks.Add(FetchFeedAsync(feed));
                }
                
                for (int i = 0; i < tasks.Count; i++)
                {
                    await tasks[i];
                }
            }

            var results = tasks.Select(t => t.Result).ToList();
            var allUpdates = new List<AzureUpdate>();

            foreach (var result in results)
            {
                if (result.Success)
                {
                    _logger.LogInformation("Successfully fetched {UpdateCount} updates from {FeedName} in {ProcessingTime}ms",
                        result.Updates.Count, result.FeedName, result.ProcessingTime.TotalMilliseconds);
                    allUpdates.AddRange(result.Updates);
                }
                else
                {
                    _logger.LogError("Failed to fetch updates from {FeedName}: {Error}", 
                        result.FeedName, result.ErrorMessage);
                }
            }

            // Apply global filtering and sorting
            var cutoffDate = DateTime.UtcNow.AddDays(-daysLookback);
            var filteredUpdates = allUpdates
                .Where(u => u.PublicationDate >= cutoffDate)
                .Where(u => PassesGlobalFilter(u))
                .OrderByDescending(u => GetPriorityWeight(u))
                .ThenByDescending(u => u.PublicationDate)
                .Take(maxUpdates)
                .ToList();

            _logger.LogInformation("Returned {FilteredCount} updates from {TotalCount} total updates", 
                filteredUpdates.Count, allUpdates.Count);

            return filteredUpdates;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get latest updates from RSS feeds");
            throw;
        }
    }

    public async Task<List<RssFeedResult>> GetAllFeedResultsAsync()
    {
        var enabledFeeds = _feedsConfiguration.Feeds.Where(f => f.Enabled).ToList();
        var tasks = enabledFeeds.Select(FetchFeedAsync);
        var results = await Task.WhenAll(tasks);
        return results.ToList();
    }

    private async Task<RssFeedResult> FetchFeedAsync(RssFeedDefinition feedDefinition)
    {
        var stopwatch = Stopwatch.StartNew();
        var result = new RssFeedResult
        {
            FeedId = feedDefinition.Id,
            FeedName = feedDefinition.Name
        };

        try
        {
            _logger.LogDebug("Fetching RSS feed: {FeedName} from {Url}", feedDefinition.Name, feedDefinition.Url);

            var response = await _retryPolicy.ExecuteAsync(async () =>
            {
                return await _httpClient.GetAsync(feedDefinition.Url);
            });

            response.EnsureSuccessStatusCode();

            var content = await response.Content.ReadAsStreamAsync();
            var reader = XmlReader.Create(content);
            var feed = SyndicationFeed.Load(reader);

            var updates = new List<AzureUpdate>();
            foreach (var item in feed.Items.Take(feedDefinition.MaxItems))
            {
                try
                {
                    var update = await ParseSyndicationItemAsync(item, feedDefinition);
                    if (update != null)
                    {
                        updates.Add(update);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to parse RSS item from {FeedName}: {Title}", 
                        feedDefinition.Name, item.Title?.Text ?? "Unknown");
                }
            }

            result.Updates = updates;
            result.Success = true;
            result.ProcessingTime = stopwatch.Elapsed;

            _logger.LogDebug("Successfully processed {ItemCount} items from {FeedName}", 
                updates.Count, feedDefinition.Name);
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.ErrorMessage = ex.Message;
            result.ProcessingTime = stopwatch.Elapsed;
            
            _logger.LogError(ex, "Failed to fetch RSS feed {FeedName} from {Url}", 
                feedDefinition.Name, feedDefinition.Url);
        }

        return result;
    }

    public async Task<AzureUpdate?> ParseUpdateItemAsync(string rssItem)
    {
        // This method could be used for parsing individual RSS item strings
        // For now, implementing basic functionality
        await Task.CompletedTask;
        return null;
    }

    private async Task<AzureUpdate?> ParseSyndicationItemAsync(SyndicationItem item, RssFeedDefinition feedDefinition)
    {
        try
        {
            var update = new AzureUpdate
            {
                Id = GenerateUpdateId(item),
                Title = item.Title?.Text ?? string.Empty,
                Description = ExtractDescription(item),
                Link = item.Links.FirstOrDefault()?.Uri?.ToString() ?? string.Empty,
                PublicationDate = item.PublishDate.DateTime,
                RawContent = ExtractContent(item),
                Source = feedDefinition.Name,
                SourceCategory = feedDefinition.Category
            };

            // Extract and analyze content
            var fullContent = $"{update.Title} {update.Description} {update.RawContent}";
            
            // Categorize the update
            update.Category = CategorizeUpdate(fullContent);
            
            // Determine priority (combine feed priority with content analysis)
            update.Priority = DeterminePriority(fullContent, update.Category, feedDefinition.Priority);
            
            // Extract services
            update.Services = ExtractServices(fullContent);
            
            // Extract regions (if mentioned)
            update.Regions = ExtractRegions(fullContent);
            
            // Determine if customer action is required
            update.CustomerActionRequired = DetermineCustomerActionRequired(fullContent);
            
            // Determine if there are breaking changes
            update.BreakingChanges = DetermineBreakingChanges(fullContent);

            // Add feed-specific tags
            update.Tags = feedDefinition.Tags.ToList();

            return update;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to parse syndication item from {FeedName}", feedDefinition.Name);
            return null;
        }
    }

    private bool PassesGlobalFilter(AzureUpdate update)
    {
        var content = $"{update.Title} {update.Description}".ToLowerInvariant();
        var includeKeywords = _feedsConfiguration.GlobalSettings.FilterKeywords.Include;
        var excludeKeywords = _feedsConfiguration.GlobalSettings.FilterKeywords.Exclude;

        // Check if content contains any include keywords
        if (includeKeywords.Any() && !includeKeywords.Any(keyword => content.Contains(keyword.ToLowerInvariant())))
        {
            return false;
        }

        // Check if content contains any exclude keywords
        if (excludeKeywords.Any(keyword => content.Contains(keyword.ToLowerInvariant())))
        {
            return false;
        }

        return true;
    }

    private int GetPriorityWeight(AzureUpdate update)
    {
        return update.Priority switch
        {
            UpdatePriority.Critical => 100,
            UpdatePriority.High => 80,
            UpdatePriority.Medium => 60,
            UpdatePriority.Low => 40,
            _ => 50
        };
    }

    private string GenerateUpdateId(SyndicationItem item)
    {
        // Generate a unique ID based on title and publication date
        var title = item.Title?.Text ?? "unknown";
        var date = item.PublishDate.ToString("yyyyMMdd");
        var hash = Math.Abs(title.GetHashCode()).ToString("X8");
        return $"azure-update-{date}-{hash}";
    }

    private string ExtractDescription(SyndicationItem item)
    {
        if (item.Summary?.Text != null)
            return StripHtml(item.Summary.Text);
        
        if (item.Content is TextSyndicationContent textContent)
            return StripHtml(textContent.Text);
        
        return string.Empty;
    }

    private string ExtractContent(SyndicationItem item)
    {
        var content = new List<string>();
        
        if (item.Content is TextSyndicationContent textContent)
            content.Add(StripHtml(textContent.Text));
        
        if (item.Summary?.Text != null)
            content.Add(StripHtml(item.Summary.Text));
        
        return string.Join(" ", content);
    }

    private string StripHtml(string html)
    {
        if (string.IsNullOrEmpty(html))
            return string.Empty;
        
        // Basic HTML stripping - in production, consider using HtmlAgilityPack
        return Regex.Replace(html, "<.*?>", string.Empty).Trim();
    }

    private UpdateCategory CategorizeUpdate(string content)
    {
        var contentLower = content.ToLowerInvariant();
        
        if (contentLower.Contains("general availability") || contentLower.Contains(" ga "))
            return UpdateCategory.GeneralAvailability;
        
        if (contentLower.Contains("preview") || contentLower.Contains("beta"))
            return UpdateCategory.Preview;
        
        if (contentLower.Contains("retirement") || contentLower.Contains("deprecation") || contentLower.Contains("end of support"))
            return UpdateCategory.Retirement;
        
        if (contentLower.Contains("breaking change") || contentLower.Contains("breaking"))
            return UpdateCategory.BreakingChange;
        
        if (contentLower.Contains("security") || contentLower.Contains("vulnerability"))
            return UpdateCategory.Security;
        
        if (contentLower.Contains("maintenance") || contentLower.Contains("scheduled maintenance"))
            return UpdateCategory.Maintenance;
        
        if (contentLower.Contains("pricing") || contentLower.Contains("cost") || contentLower.Contains("billing"))
            return UpdateCategory.Pricing;
        
        if (contentLower.Contains("feature") || contentLower.Contains("new") || contentLower.Contains("enhancement"))
            return UpdateCategory.Feature;
        
        return UpdateCategory.Unknown;
    }

    private UpdatePriority DeterminePriority(string content, UpdateCategory category, string feedPriority)
    {
        var contentLower = content.ToLowerInvariant();
        
        // Critical priority indicators
        if (contentLower.Contains("critical") || contentLower.Contains("urgent") || 
            contentLower.Contains("security vulnerability") || contentLower.Contains("immediate action"))
            return UpdatePriority.Critical;
        
        // High priority indicators
        if (category == UpdateCategory.BreakingChange || category == UpdateCategory.Security ||
            contentLower.Contains("breaking change") || contentLower.Contains("action required") ||
            contentLower.Contains("must") || contentLower.Contains("required"))
            return UpdatePriority.High;
        
        // Consider feed priority as well
        if (feedPriority.Equals("critical", StringComparison.OrdinalIgnoreCase))
            return UpdatePriority.High;
        
        // Medium priority indicators
        if (category == UpdateCategory.GeneralAvailability || category == UpdateCategory.Retirement ||
            contentLower.Contains("important") || contentLower.Contains("significant") ||
            feedPriority.Equals("high", StringComparison.OrdinalIgnoreCase))
            return UpdatePriority.Medium;
        
        return UpdatePriority.Low;
    }

    public RssFeedsConfiguration GetFeedsConfiguration() => _feedsConfiguration;

    public async Task<bool> TestFeedAsync(string feedUrl)
    {
        try
        {
            _logger.LogInformation("Testing RSS feed: {FeedUrl}", feedUrl);
            
            var response = await _retryPolicy.ExecuteAsync(async () =>
            {
                return await _httpClient.GetAsync(feedUrl);
            });

            response.EnsureSuccessStatusCode();
            
            var content = await response.Content.ReadAsStreamAsync();
            var reader = XmlReader.Create(content);
            var feed = SyndicationFeed.Load(reader);
            
            var itemCount = feed.Items.Count();
            _logger.LogInformation("RSS feed test successful. Found {ItemCount} items", itemCount);
            
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "RSS feed test failed for {FeedUrl}", feedUrl);
            return false;
        }
    }

    public async Task<Dictionary<string, bool>> TestAllFeedsAsync()
    {
        var results = new Dictionary<string, bool>();
        
        foreach (var feed in _feedsConfiguration.Feeds)
        {
            var isWorking = await TestFeedAsync(feed.Url);
            results[feed.Id] = isWorking;
        }
        
        return results;
    }

    private List<string> ExtractServices(string content)
    {
        var services = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var contentLower = content.ToLowerInvariant();
        
        var servicePatterns = new Dictionary<string, string[]>
        {
            ["Azure Functions"] = new[] { "functions", "azure functions", "function app" },
            ["Azure App Service"] = new[] { "app service", "web app", "web apps" },
            ["Azure Storage"] = new[] { "storage", "blob storage", "azure storage" },
            ["Azure SQL Database"] = new[] { "sql database", "azure sql" },
            ["Azure Cosmos DB"] = new[] { "cosmos db", "cosmosdb" },
            ["Azure Virtual Machines"] = new[] { "virtual machines", "vm", "vms" },
            ["Azure Kubernetes Service"] = new[] { "aks", "kubernetes" },
            ["Azure Container Instances"] = new[] { "container instances", "aci" },
            ["Azure Logic Apps"] = new[] { "logic apps", "logic app" },
            ["Azure Service Bus"] = new[] { "service bus" },
            ["Azure Event Hubs"] = new[] { "event hubs" },
            ["Azure Data Factory"] = new[] { "data factory", "adf" },
            ["Azure Synapse Analytics"] = new[] { "synapse", "azure synapse" },
            ["Azure Machine Learning"] = new[] { "machine learning", "azure ml" },
            ["Azure Cognitive Services"] = new[] { "cognitive services" },
            ["Azure OpenAI Service"] = new[] { "openai", "azure openai" },
            ["Azure Active Directory"] = new[] { "active directory", "azure ad", "aad" },
            ["Microsoft Entra ID"] = new[] { "entra id", "entra" },
            ["Azure Key Vault"] = new[] { "key vault" },
            ["Azure Monitor"] = new[] { "monitor", "application insights" },
            ["Azure DevOps"] = new[] { "devops", "azure devops" },
            ["Power BI"] = new[] { "power bi", "powerbi" },
            ["Microsoft Graph"] = new[] { "microsoft graph", "graph api" }
        };

        foreach (var (serviceName, patterns) in servicePatterns)
        {
            if (patterns.Any(pattern => contentLower.Contains(pattern)))
            {
                services.Add(serviceName);
            }
        }

        return services.ToList();
    }

    private List<string> ExtractRegions(string content)
    {
        var regions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var contentLower = content.ToLowerInvariant();
        
        var regionPatterns = new[]
        {
            "east us", "west us", "central us", "north central us", "south central us",
            "west us 2", "west us 3", "east us 2",
            "north europe", "west europe", "uk south", "uk west",
            "southeast asia", "east asia", "australia east", "australia southeast",
            "japan east", "japan west", "korea central", "korea south",
            "india central", "india south", "india west",
            "canada central", "canada east",
            "brazil south", "south africa north"
        };

        foreach (var region in regionPatterns)
        {
            if (contentLower.Contains(region))
            {
                regions.Add(region);
            }
        }

        return regions.ToList();
    }

    private bool DetermineCustomerActionRequired(string content)
    {
        var contentLower = content.ToLowerInvariant();
        
        return contentLower.Contains("action required") ||
               contentLower.Contains("customer action") ||
               contentLower.Contains("you must") ||
               contentLower.Contains("you need to") ||
               contentLower.Contains("please update") ||
               contentLower.Contains("migration required");
    }

    private bool DetermineBreakingChanges(string content)
    {
        var contentLower = content.ToLowerInvariant();
        
        return contentLower.Contains("breaking change") ||
               contentLower.Contains("breaking") ||
               contentLower.Contains("incompatible") ||
               contentLower.Contains("not backwards compatible");
    }
}