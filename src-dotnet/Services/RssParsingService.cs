using System.ServiceModel.Syndication;
using System.Xml;
using Microsoft.Extensions.Logging;
using AzureUpdatesGenerator.Models;
using System.Text.Json;

namespace AzureUpdatesGenerator.Services;

public class RssParsingService : IRssParsingService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<RssParsingService> _logger;
    private readonly RssFeedsConfiguration _feedsConfiguration;

    public RssParsingService(HttpClient httpClient, ILogger<RssParsingService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _httpClient.DefaultRequestHeaders.Add("User-Agent", "AzureUpdatesGenerator/1.0");
        _httpClient.Timeout = TimeSpan.FromSeconds(30);
        
        // Load RSS feeds configuration
        _feedsConfiguration = LoadFeedsConfiguration();
    }

    private RssFeedsConfiguration LoadFeedsConfiguration()
    {
        try
        {
            var configPath = Path.Combine(Directory.GetCurrentDirectory(), "rss-feeds.json");
            if (!File.Exists(configPath))
            {
                _logger.LogWarning("RSS feeds configuration file not found. Using default configuration.");
                return CreateDefaultConfiguration();
            }

            var jsonContent = File.ReadAllText(configPath);
            var config = JsonSerializer.Deserialize<RssFeedsConfiguration>(jsonContent);
            
            if (config?.Feeds?.Any() == true)
            {
                _logger.LogInformation("Loaded RSS feeds configuration with {FeedCount} feeds", config.Feeds.Count);
                return config;
            }

            _logger.LogWarning("Invalid RSS feeds configuration. Using default configuration.");
            return CreateDefaultConfiguration();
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
                },
                new()
                {
                    Id = "azure-updates",
                    Name = "Azure Updates",
                    Url = "https://azure.microsoft.com/en-us/updates/feed/",
                    Enabled = true,
                    Priority = "high", 
                    Category = "updates",
                    MaxItems = 15
                }
            },
            GlobalSettings = new GlobalSettings
            {
                RetryCount = 3,
                RetryDelay = 2,
                Timeout = 30,
                UserAgent = "AzureUpdatesGenerator/1.0",
                EnableParallelFetching = true
            }
        };
    }

    public async Task<List<AzureUpdate>> GetLatestUpdatesAsync(int maxUpdates = 10, int daysLookback = 7)
    {
        var allUpdates = new List<AzureUpdate>();
        var cutoffDate = DateTime.UtcNow.AddDays(-daysLookback);
        
        var enabledFeeds = _feedsConfiguration.Feeds.Where(f => f.Enabled).ToList();
        if (!enabledFeeds.Any())
        {
            _logger.LogWarning("No enabled RSS feeds found");
            return allUpdates;
        }

        _logger.LogInformation("Fetching updates from {FeedCount} feeds", enabledFeeds.Count);

        foreach (var feed in enabledFeeds)
        {
            try
            {
                var feedUpdates = await FetchFeedUpdatesAsync(feed, cutoffDate, maxUpdates);
                allUpdates.AddRange(feedUpdates);
                _logger.LogInformation("Fetched {Count} updates from {FeedName}", feedUpdates.Count, feed.Name);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to fetch updates from {FeedName}", feed.Name);
            }
        }

        // Sort by date and take the most recent
        return allUpdates
            .Where(u => u.PublicationDate >= cutoffDate)
            .OrderByDescending(u => u.PublicationDate)
            .Take(maxUpdates)
            .ToList();
    }

    private async Task<List<AzureUpdate>> FetchFeedUpdatesAsync(RssFeedDefinition feed, DateTime cutoffDate, int maxItems)
    {
        var updates = new List<AzureUpdate>();

        try
        {
            var response = await _httpClient.GetAsync(feed.Url);
            response.EnsureSuccessStatusCode();
            
            var content = await response.Content.ReadAsStringAsync();
            
            using var reader = XmlReader.Create(new StringReader(content));
            var feedReader = SyndicationFeed.Load(reader);

            foreach (var item in feedReader.Items.Take(maxItems))
            {
                var publishDate = item.PublishDate.DateTime;
                if (publishDate < cutoffDate)
                    continue;

                var update = new AzureUpdate
                {
                    Id = item.Id ?? Guid.NewGuid().ToString(),
                    Title = item.Title?.Text ?? "No Title",
                    Description = GetItemDescription(item),
                    Link = item.Links?.FirstOrDefault()?.Uri?.ToString() ?? "",
                    PublicationDate = publishDate,
                    Category = DetermineCategory(item, feed),
                    Priority = DeterminePriority(item, feed),
                    Services = ExtractServices(item),
                    BreakingChanges = CheckForBreakingChanges(item),
                    CustomerActionRequired = CheckCustomerActionRequired(item),
                    Source = feed.Name
                };

                updates.Add(update);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing feed {FeedUrl}", feed.Url);
        }

        return updates;
    }

    private string GetItemDescription(SyndicationItem item)
    {
        if (item.Summary?.Text != null)
            return item.Summary.Text;
        
        if (item.Content is TextSyndicationContent textContent)
            return textContent.Text;
            
        return "No description available";
    }

    private UpdateCategory DetermineCategory(SyndicationItem item, RssFeedDefinition feed)
    {
        var content = $"{item.Title?.Text} {GetItemDescription(item)}".ToLowerInvariant();
        
        if (content.Contains("preview") || content.Contains("beta"))
            return UpdateCategory.Preview;
        if (content.Contains("deprecat") || content.Contains("retir"))
            return UpdateCategory.Retirement;
        if (content.Contains("security") || content.Contains("vulnerability"))
            return UpdateCategory.Security;
        if (content.Contains("breaking") || content.Contains("chang"))
            return UpdateCategory.BreakingChange;
        
        return UpdateCategory.GeneralAvailability;
    }

    private UpdatePriority DeterminePriority(SyndicationItem item, RssFeedDefinition feed)
    {
        var content = $"{item.Title?.Text} {GetItemDescription(item)}".ToLowerInvariant();
        
        if (content.Contains("critical") || content.Contains("urgent") || content.Contains("security"))
            return UpdatePriority.Critical;
        if (content.Contains("important") || content.Contains("breaking"))
            return UpdatePriority.High;
        if (content.Contains("preview") || content.Contains("beta"))
            return UpdatePriority.Low;
            
        return UpdatePriority.Medium;
    }

    private List<string> ExtractServices(SyndicationItem item)
    {
        var services = new List<string>();
        var content = $"{item.Title?.Text} {GetItemDescription(item)}".ToLowerInvariant();
        
        var servicePatterns = new[]
        {
            "azure functions", "app service", "storage", "cosmos db", "sql database",
            "virtual machines", "kubernetes", "container", "logic apps", "service bus",
            "event hubs", "cognitive services", "ai", "machine learning", "devops"
        };

        foreach (var pattern in servicePatterns)
        {
            if (content.Contains(pattern))
                services.Add(pattern);
        }

        return services.Any() ? services : new List<string> { "General" };
    }

    private bool CheckForBreakingChanges(SyndicationItem item)
    {
        var content = $"{item.Title?.Text} {GetItemDescription(item)}".ToLowerInvariant();
        return content.Contains("breaking") || content.Contains("deprecat") || content.Contains("retir");
    }

    private bool CheckCustomerActionRequired(SyndicationItem item)
    {
        var content = $"{item.Title?.Text} {GetItemDescription(item)}".ToLowerInvariant();
        return content.Contains("action required") || content.Contains("must") || content.Contains("breaking");
    }

    public async Task<bool> TestFeedAsync(string feedUrl)
    {
        try
        {
            var response = await _httpClient.GetAsync(feedUrl);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public RssFeedsConfiguration GetFeedsConfiguration()
    {
        return _feedsConfiguration;
    }
}