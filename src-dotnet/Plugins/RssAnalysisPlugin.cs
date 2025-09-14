using System.ComponentModel;
using System.Text.Json;
using Microsoft.SemanticKernel;
using Microsoft.Extensions.Logging;
using AzureUpdatesGenerator.Models;
using AzureUpdatesGenerator.Services;

namespace AzureUpdatesGenerator.Plugins;

public class RssAnalysisPlugin
{
    private readonly IRssParsingService _rssParsingService;
    private readonly ILogger<RssAnalysisPlugin> _logger;

    public RssAnalysisPlugin(IRssParsingService rssParsingService, ILogger<RssAnalysisPlugin> logger)
    {
        _rssParsingService = rssParsingService;
        _logger = logger;
    }

    [KernelFunction("fetch_azure_updates")]
    [Description("Fetches the latest Azure updates from the RSS feed and returns them as JSON")]
    public async Task<string> FetchAzureUpdatesAsync(
        [Description("Maximum number of updates to fetch")] int maxUpdates = 10,
        [Description("Number of days to look back for updates")] int daysLookback = 7)
    {
        try
        {
            _logger.LogInformation("Fetching Azure updates: max={MaxUpdates}, daysLookback={DaysLookback}", 
                maxUpdates, daysLookback);

            var updates = await _rssParsingService.GetLatestUpdatesAsync(maxUpdates, daysLookback);
            
            var json = JsonSerializer.Serialize(updates, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = true
            });

            _logger.LogInformation("Successfully fetched {Count} Azure updates", updates.Count);
            return json;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to fetch Azure updates");
            return JsonSerializer.Serialize(new { error = ex.Message });
        }
    }

    [KernelFunction("analyze_update_priority")]
    [Description("Analyzes an Azure update and determines its priority level based on content")]
    public async Task<string> AnalyzeUpdatePriorityAsync(
        [Description("The Azure update content to analyze")] string updateContent,
        [Description("The update title")] string title = "",
        [Description("The update description")] string description = "")
    {
        try
        {
            // Priority analysis logic
            var priority = UpdatePriority.Low;
            var reasons = new List<string>();

            var content = $"{title} {description} {updateContent}".ToLowerInvariant();

            // Critical indicators
            if (content.Contains("security") || content.Contains("vulnerability") || 
                content.Contains("critical") || content.Contains("urgent"))
            {
                priority = UpdatePriority.Critical;
                reasons.Add("Contains security or critical keywords");
            }
            // High priority indicators
            else if (content.Contains("breaking change") || content.Contains("retirement") || 
                     content.Contains("deprecation") || content.Contains("action required"))
            {
                priority = UpdatePriority.High;
                reasons.Add("Contains breaking change or action required");
            }
            // Medium priority indicators
            else if (content.Contains("general availability") || content.Contains("new feature") || 
                     content.Contains("enhancement"))
            {
                priority = UpdatePriority.Medium;
                reasons.Add("Contains new feature or enhancement");
            }

            var result = new
            {
                priority = priority.ToString(),
                confidence = reasons.Count > 0 ? 0.8 : 0.5,
                reasons = reasons
            };

            return JsonSerializer.Serialize(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to analyze update priority");
            return JsonSerializer.Serialize(new { error = ex.Message });
        }
    }

    [KernelFunction("categorize_update")]
    [Description("Categorizes an Azure update based on its content and metadata")]
    public async Task<string> CategorizeUpdateAsync(
        [Description("The Azure update content to categorize")] string updateContent,
        [Description("The update title")] string title = "",
        [Description("List of affected services")] string services = "")
    {
        try
        {
            var category = UpdateCategory.Unknown;
            var confidence = 0.5;
            var reasons = new List<string>();

            var content = $"{title} {updateContent}".ToLowerInvariant();

            // Categorization logic
            if (content.Contains("general availability") || content.Contains("ga"))
            {
                category = UpdateCategory.GeneralAvailability;
                confidence = 0.9;
                reasons.Add("Contains general availability keywords");
            }
            else if (content.Contains("preview") || content.Contains("beta"))
            {
                category = UpdateCategory.Preview;
                confidence = 0.85;
                reasons.Add("Contains preview keywords");
            }
            else if (content.Contains("retirement") || content.Contains("deprecation") || 
                     content.Contains("end of support"))
            {
                category = UpdateCategory.Retirement;
                confidence = 0.9;
                reasons.Add("Contains retirement keywords");
            }
            else if (content.Contains("breaking change") || content.Contains("breaking"))
            {
                category = UpdateCategory.BreakingChange;
                confidence = 0.85;
                reasons.Add("Contains breaking change keywords");
            }
            else if (content.Contains("security") || content.Contains("vulnerability"))
            {
                category = UpdateCategory.Security;
                confidence = 0.9;
                reasons.Add("Contains security keywords");
            }
            else if (content.Contains("feature") || content.Contains("enhancement"))
            {
                category = UpdateCategory.Feature;
                confidence = 0.7;
                reasons.Add("Contains feature keywords");
            }
            else if (content.Contains("pricing") || content.Contains("cost"))
            {
                category = UpdateCategory.Pricing;
                confidence = 0.8;
                reasons.Add("Contains pricing keywords");
            }

            var result = new
            {
                category = category.ToString(),
                confidence = confidence,
                reasons = reasons,
                services_identified = services.Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(s => s.Trim())
                    .Where(s => !string.IsNullOrEmpty(s))
                    .ToList()
            };

            return JsonSerializer.Serialize(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to categorize update");
            return JsonSerializer.Serialize(new { error = ex.Message });
        }
    }

    [KernelFunction("extract_services")]
    [Description("Extracts affected Azure services from update content")]
    public async Task<string> ExtractServicesAsync(
        [Description("The Azure update content to analyze")] string updateContent,
        [Description("The update title")] string title = "")
    {
        try
        {
            var content = $"{title} {updateContent}";
            var services = new HashSet<string>();

            // Common Azure service patterns
            var servicePatterns = new Dictionary<string, string[]>
            {
                ["Azure Functions"] = new[] { "functions", "azure functions", "function app" },
                ["Azure App Service"] = new[] { "app service", "web app", "web apps" },
                ["Azure Storage"] = new[] { "storage", "blob storage", "azure storage" },
                ["Azure SQL"] = new[] { "sql database", "azure sql", "sql managed instance" },
                ["Azure Cosmos DB"] = new[] { "cosmos db", "cosmosdb", "cosmos" },
                ["Azure Virtual Machines"] = new[] { "virtual machines", "vm", "vms", "compute" },
                ["Azure Kubernetes Service"] = new[] { "aks", "kubernetes", "k8s" },
                ["Azure Container Instances"] = new[] { "container instances", "aci" },
                ["Azure Logic Apps"] = new[] { "logic apps", "logic app" },
                ["Azure Service Bus"] = new[] { "service bus", "servicebus" },
                ["Azure Event Hubs"] = new[] { "event hubs", "eventhubs" },
                ["Azure Stream Analytics"] = new[] { "stream analytics" },
                ["Azure Data Factory"] = new[] { "data factory", "adf" },
                ["Azure Synapse"] = new[] { "synapse", "azure synapse" },
                ["Azure Machine Learning"] = new[] { "machine learning", "ml", "azure ml" },
                ["Azure Cognitive Services"] = new[] { "cognitive services", "ai services" },
                ["Azure OpenAI"] = new[] { "openai", "azure openai" },
                ["Azure Active Directory"] = new[] { "active directory", "azure ad", "aad", "entra" },
                ["Azure Key Vault"] = new[] { "key vault", "keyvault" },
                ["Azure Monitor"] = new[] { "monitor", "application insights", "log analytics" },
                ["Azure DevOps"] = new[] { "devops", "azure devops" },
                ["Power BI"] = new[] { "power bi", "powerbi" },
                ["Microsoft Graph"] = new[] { "microsoft graph", "graph api" }
            };

            var contentLower = content.ToLowerInvariant();

            foreach (var (serviceName, patterns) in servicePatterns)
            {
                if (patterns.Any(pattern => contentLower.Contains(pattern)))
                {
                    services.Add(serviceName);
                }
            }

            var result = new
            {
                services = services.ToList(),
                confidence = services.Count > 0 ? 0.8 : 0.3,
                extraction_method = "pattern_matching"
            };

            return JsonSerializer.Serialize(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to extract services");
            return JsonSerializer.Serialize(new { error = ex.Message });
        }
    }
}