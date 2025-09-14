using System.ServiceModel.Syndication;
using System.Text.RegularExpressions;
using System.Xml;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using AzureUpdatesGenerator.Models;

namespace AzureUpdatesGenerator.Services;

public class RssParsingService : IRssParsingService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<RssParsingService> _logger;
    private readonly IConfiguration _configuration;
    private readonly string _rssFeedUrl;

    public RssParsingService(HttpClient httpClient, ILogger<RssParsingService> logger, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _logger = logger;
        _configuration = configuration;
        _rssFeedUrl = configuration["AzureUpdates:RssFeedUrl"] ?? "https://azurecomcdn.azureedge.net/en-us/updates/feed/";
    }

    public async Task<List<AzureUpdate>> GetLatestUpdatesAsync(int maxUpdates = 10, int daysLookback = 7)
    {
        try
        {
            _logger.LogInformation("Fetching RSS feed from {Url}", _rssFeedUrl);

            var response = await _httpClient.GetStreamAsync(_rssFeedUrl);
            var reader = XmlReader.Create(response);
            var feed = SyndicationFeed.Load(reader);

            var cutoffDate = DateTime.UtcNow.AddDays(-daysLookback);
            var updates = new List<AzureUpdate>();

            _logger.LogInformation("Processing {Count} RSS items", feed.Items.Count());

            foreach (var item in feed.Items.Take(maxUpdates * 2)) // Take more items for filtering
            {
                try
                {
                    var update = await ParseSyndicationItemAsync(item);
                    if (update != null && update.PublicationDate >= cutoffDate)
                    {
                        updates.Add(update);
                        if (updates.Count >= maxUpdates)
                            break;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to parse RSS item: {Title}", item.Title?.Text ?? "Unknown");
                }
            }

            _logger.LogInformation("Successfully parsed {Count} updates", updates.Count);
            return updates.OrderByDescending(u => u.PublicationDate).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to fetch RSS feed from {Url}", _rssFeedUrl);
            throw;
        }
    }

    public async Task<AzureUpdate?> ParseUpdateItemAsync(string rssItem)
    {
        // This method could be used for parsing individual RSS item strings
        // For now, implementing basic functionality
        await Task.CompletedTask;
        return null;
    }

    private async Task<AzureUpdate?> ParseSyndicationItemAsync(SyndicationItem item)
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
                RawContent = ExtractContent(item)
            };

            // Extract and analyze content
            var fullContent = $"{update.Title} {update.Description} {update.RawContent}";
            
            // Categorize the update
            update.Category = CategorizeUpdate(fullContent);
            
            // Determine priority
            update.Priority = DeterminePriority(fullContent, update.Category);
            
            // Extract services
            update.Services = ExtractServices(fullContent);
            
            // Extract regions (if mentioned)
            update.Regions = ExtractRegions(fullContent);
            
            // Determine if customer action is required
            update.CustomerActionRequired = DetermineCustomerActionRequired(fullContent);
            
            // Determine if there are breaking changes
            update.BreakingChanges = DetermineBreakingChanges(fullContent);

            return update;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to parse syndication item");
            return null;
        }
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

    private UpdatePriority DeterminePriority(string content, UpdateCategory category)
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
        
        // Medium priority indicators
        if (category == UpdateCategory.GeneralAvailability || category == UpdateCategory.Retirement ||
            contentLower.Contains("important") || contentLower.Contains("significant"))
            return UpdatePriority.Medium;
        
        return UpdatePriority.Low;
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