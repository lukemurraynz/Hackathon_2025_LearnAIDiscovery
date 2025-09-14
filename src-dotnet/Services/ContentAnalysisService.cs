using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using AzureUpdatesGenerator.Models;
using System.Text.Json;
using System.Text;

namespace AzureUpdatesGenerator.Services;

public class ContentAnalysisService : IContentAnalysisService
{
    private readonly Kernel _kernel;
    private readonly ILogger<ContentAnalysisService> _logger;

    public ContentAnalysisService(Kernel kernel, ILogger<ContentAnalysisService> logger)
    {
        _kernel = kernel;
        _logger = logger;
    }

    public async Task<EnrichedContent> AnalyzeContentAsync(AzureUpdate update)
    {
        try
        {
            _logger.LogInformation("Enriching content for update: {UpdateId}", update.Id);

            var chatCompletionService = _kernel.GetRequiredService<IChatCompletionService>();

            var prompt = $$"""
            Analyze the following Azure update and provide structured insights:

            Title: {{update.Title}}
            Description: {{update.Description}}
            Category: {{update.Category}}
            Priority: {{update.Priority}}
            Services: {{string.Join(", ", update.Services)}}
            Breaking Changes: {{update.BreakingChanges}}
            Customer Action Required: {{update.CustomerActionRequired}}

            Please provide a JSON response with the following structure:
            {
                "executive_summary": "Brief business-focused summary (2-3 sentences)",
                "technical_details": "Key technical information",
                "business_impact": "Impact on business operations and customers",
                "customer_action_items": ["Action 1", "Action 2"],
                "implementation_timeline": "Recommended timeline for implementation",
                "risk_assessment": "Risk level and mitigation recommendations"
            }

            Keep responses concise and actionable.
            """;

            var response = await chatCompletionService.GetChatMessageContentAsync(prompt, kernel: _kernel);
            var content = response.Content ?? "{}";

            // Try to parse the JSON response
            try
            {
                var enrichedData = JsonSerializer.Deserialize<Dictionary<string, object>>(content);
                
                return new EnrichedContent
                {
                    UpdateId = update.Id,
                    ExecutiveSummary = GetStringValue(enrichedData, "executive_summary"),
                    TechnicalDetails = GetStringValue(enrichedData, "technical_details"),
                    BusinessImpact = GetStringValue(enrichedData, "business_impact"),
                    CustomerActionItems = GetArrayValue(enrichedData, "customer_action_items"),
                    ImplementationTimeline = GetStringValue(enrichedData, "implementation_timeline"),
                    RiskAssessment = GetStringValue(enrichedData, "risk_assessment"),
                    RelatedServices = update.Services,
                    ContentQualityScore = CalculateQualityScore(update),
                    EnrichmentTimestamp = DateTime.UtcNow
                };
            }
            catch (JsonException)
            {
                // Fallback if JSON parsing fails
                return CreateFallbackEnrichedContent(update, content);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to enrich content for update: {UpdateId}", update.Id);
            return CreateFallbackEnrichedContent(update, "Error during content enrichment");
        }
    }

    private string GetStringValue(Dictionary<string, object> data, string key)
    {
        if (data.TryGetValue(key, out var value))
        {
            return value?.ToString() ?? string.Empty;
        }
        return string.Empty;
    }

    private List<string> GetArrayValue(Dictionary<string, object> data, string key)
    {
        if (data.TryGetValue(key, out var value) && value is JsonElement element && element.ValueKind == JsonValueKind.Array)
        {
            return element.EnumerateArray().Select(e => e.GetString() ?? string.Empty).ToList();
        }
        return new List<string>();
    }

    private EnrichedContent CreateFallbackEnrichedContent(AzureUpdate update, string content)
    {
        return new EnrichedContent
        {
            UpdateId = update.Id,
            ExecutiveSummary = $"Azure {update.Category} update for {string.Join(", ", update.Services)}",
            TechnicalDetails = update.Description,
            BusinessImpact = update.Priority == UpdatePriority.Critical ? "High business impact" : "Standard business impact",
            CustomerActionItems = update.CustomerActionRequired ? new List<string> { "Review update and plan implementation" } : new List<string>(),
            ImplementationTimeline = "Review and implement as appropriate",
            RiskAssessment = update.BreakingChanges ? "High risk - breaking changes" : "Low to medium risk",
            RelatedServices = update.Services,
            ContentQualityScore = CalculateQualityScore(update),
            EnrichmentTimestamp = DateTime.UtcNow
        };
    }

    private double CalculateQualityScore(AzureUpdate update)
    {
        double score = 0.5; // Base score
        
        if (!string.IsNullOrEmpty(update.Description)) score += 0.2;
        if (update.Services.Any()) score += 0.1;
        if (update.Priority != UpdatePriority.Low) score += 0.1;
        if (!string.IsNullOrEmpty(update.Link)) score += 0.1;
        
        return Math.Min(1.0, score);
    }
}