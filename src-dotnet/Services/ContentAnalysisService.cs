using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using AzureUpdatesGenerator.Models;
using System.Text.Json;
using System.Text;

namespace AzureUpdatesGenerator.Services;

public interface IContentAnalysisService
{
    Task<EnrichedContent> EnrichContentAsync(AzureUpdate update);
    Task<string> GeneratePersonaContentAsync(List<AzureUpdate> updates, AudienceType persona, string title = "Azure Updates Summary");
}

public class ContentAnalysisService : IContentAnalysisService
{
    private readonly Kernel _kernel;
    private readonly ILogger<ContentAnalysisService> _logger;

    public ContentAnalysisService(Kernel kernel, ILogger<ContentAnalysisService> logger)
    {
        _kernel = kernel;
        _logger = logger;
    }

    public async Task<EnrichedContent> EnrichContentAsync(AzureUpdate update)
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

    public async Task<string> GeneratePersonaContentAsync(List<AzureUpdate> updates, AudienceType persona, string title = "Azure Updates Summary")
    {
        try
        {
            _logger.LogInformation("Generating {Persona} presentation for {Count} updates", persona, updates.Count);

            var chatCompletionService = _kernel.GetRequiredService<IChatCompletionService>();

            // Create update summary
            var updatesText = new StringBuilder();
            foreach (var update in updates)
            {
                updatesText.AppendLine($"• {update.Title}");
                updatesText.AppendLine($"  Category: {update.Category} | Priority: {update.Priority}");
                updatesText.AppendLine($"  Services: {string.Join(", ", update.Services)}");
                if (update.BreakingChanges)
                    updatesText.AppendLine("  ⚠️ Breaking Changes");
                if (update.CustomerActionRequired)
                    updatesText.AppendLine("  📋 Customer Action Required");
                updatesText.AppendLine();
            }

            var prompt = GetPersonaPrompt(persona, updatesText.ToString(), title);
            var response = await chatCompletionService.GetChatMessageContentAsync(prompt, kernel: _kernel);
            
            _logger.LogInformation("Successfully generated {Persona} presentation content", persona);
            return response.Content ?? $"Unable to generate {persona} presentation content";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate {Persona} presentation", persona);
            return $"Error generating {persona} presentation: {ex.Message}";
        }
    }

    private string GetPersonaPrompt(AudienceType persona, string updatesText, string title)
    {
        return persona switch
        {
            AudienceType.Executive => $"""
                Create an executive summary presentation for the following Azure updates:

                {updatesText}

                Focus on:
                1. Business impact and strategic implications
                2. Cost implications and ROI considerations
                3. Risk management and compliance
                4. High-level timeline and resource requirements
                5. Decision points and recommendations

                Keep it business-focused, avoid technical jargon, and emphasize outcomes.
                """,

            AudienceType.Technical => $"""
                Create a technical presentation for the following Azure updates:

                {updatesText}

                Focus on:
                1. Technical implementation details
                2. Architecture changes and considerations
                3. Migration steps and best practices
                4. Testing and validation requirements
                5. Performance and security implications

                Include specific technical guidance and actionable implementation steps.
                """,

            AudienceType.CustomerFacing => $"""
                Create a customer-facing presentation for the following Azure updates:

                {updatesText}

                Focus on:
                1. Customer benefits and improvements
                2. What's changing and when
                3. Required customer actions in simple terms
                4. Support resources and next steps
                5. Timeline and communication plan

                Use clear, non-technical language and emphasize customer value.
                """,

            AudienceType.Internal => $"""
                Create an internal team presentation for the following Azure updates:

                {updatesText}

                Focus on:
                1. Operational impact and process changes
                2. Team responsibilities and action items
                3. Training and skill development needs
                4. Communication and rollout strategy
                5. Success metrics and monitoring

                Include practical next steps and team coordination details.
                """,

            AudienceType.Partner => $"""
                Create a partner presentation for the following Azure updates:

                {updatesText}

                Focus on:
                1. Partner opportunity and market impact
                2. Solution and service implications
                3. Go-to-market considerations
                4. Technical enablement needs
                5. Partnership development opportunities

                Emphasize collaboration opportunities and mutual benefits.
                """,

            _ => $"""
                Create a general presentation for the following Azure updates:

                {updatesText}

                Provide a balanced overview covering business impact, technical considerations, and next steps.
                """
        };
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