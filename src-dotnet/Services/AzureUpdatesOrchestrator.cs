using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using AzureUpdatesGenerator.Models;
using System.Text.Json;

namespace AzureUpdatesGenerator.Services;

public class AzureUpdatesOrchestrator : IAzureUpdatesOrchestrator
{
    private readonly IRssParsingService _rssParsingService;
    private readonly IPresentationService _presentationService;
    private readonly Kernel _kernel;
    private readonly ILogger<AzureUpdatesOrchestrator> _logger;

    public AzureUpdatesOrchestrator(
        IRssParsingService rssParsingService,
        IPresentationService presentationService,
        Kernel kernel,
        ILogger<AzureUpdatesOrchestrator> logger)
    {
        _rssParsingService = rssParsingService;
        _presentationService = presentationService;
        _kernel = kernel;
        _logger = logger;
    }

    public async Task<ProcessingResult> ProcessUpdatesAsync(int maxUpdates = 10, int daysLookback = 7)
    {
        var startTime = DateTime.UtcNow;
        var result = new ProcessingResult();

        try
        {
            _logger.LogInformation("Starting Azure Updates processing: maxUpdates={MaxUpdates}, daysLookback={DaysLookback}", 
                maxUpdates, daysLookback);

            // Step 1: Fetch Azure updates
            var updates = await _rssParsingService.GetLatestUpdatesAsync(maxUpdates, daysLookback);
            result.UpdatesProcessed = updates.Count;

            if (!updates.Any())
            {
                _logger.LogWarning("No updates found for processing");
                result.Success = true;
                result.ExecutionTime = DateTime.UtcNow - startTime;
                return result;
            }

            _logger.LogInformation("Fetched {Count} updates for processing", updates.Count);

            // Step 2: Enrich content using Semantic Kernel
            var enrichedContent = await EnrichContentAsync(updates);
            result.ContentEnriched = enrichedContent.Count;

            _logger.LogInformation("Enriched {Count} updates with AI analysis", enrichedContent.Count);

            // Step 3: Generate presentations
            if (enrichedContent.Any())
            {
                var presentations = await GeneratePresentationsAsync(enrichedContent);
                result.PresentationsGenerated = presentations.Count;
                result.GeneratedPresentations = presentations;

                _logger.LogInformation("Generated {Count} presentations", presentations.Count);
            }

            result.Success = true;
            result.ExecutionTime = DateTime.UtcNow - startTime;

            _logger.LogInformation("Azure Updates processing completed successfully in {Duration}ms", 
                result.ExecutionTime.TotalMilliseconds);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Azure Updates processing failed");
            result.Success = false;
            result.ErrorMessage = ex.Message;
            result.ExecutionTime = DateTime.UtcNow - startTime;
            return result;
        }
    }

    public async Task<List<EnrichedContent>> EnrichContentAsync(List<AzureUpdate> updates)
    {
        var enrichedContent = new List<EnrichedContent>();

        try
        {
            _logger.LogInformation("Starting content enrichment for {Count} updates", updates.Count);

            var chatCompletionService = _kernel.GetRequiredService<IChatCompletionService>();

            foreach (var update in updates)
            {
                try
                {
                    _logger.LogDebug("Enriching content for update: {UpdateId}", update.Id);

                    // Use Semantic Kernel to enrich the content
                    var prompt = $"""
                    Analyze the following Azure update and provide comprehensive analysis:

                    Title: {update.Title}
                    Description: {update.Description}
                    Category: {update.Category}
                    Priority: {update.Priority}
                    Services: {string.Join(", ", update.Services)}
                    Breaking Changes: {update.BreakingChanges}
                    Customer Action Required: {update.CustomerActionRequired}

                    Please provide:
                    1. Executive Summary (2-3 sentences for business leaders)
                    2. Technical Details (implementation considerations)
                    3. Business Impact Assessment
                    4. Customer Action Items (specific steps if any)
                    5. Risk Assessment
                    6. Implementation Timeline suggestions

                    Format the response as JSON with these exact field names:
                    - executive_summary
                    - technical_details  
                    - business_impact
                    - customer_action_items (array)
                    - risk_assessment
                    - implementation_timeline
                    """;

                    var chatHistory = new Microsoft.SemanticKernel.ChatHistory();
                    chatHistory.AddUserMessage(prompt);

                    var response = await chatCompletionService.GetChatMessageContentAsync(
                        chatHistory,
                        kernel: _kernel);

                    var enriched = ParseEnrichedContent(update.Id, response.Content ?? "");
                    
                    if (enriched != null)
                    {
                        enrichedContent.Add(enriched);
                        _logger.LogDebug("Successfully enriched content for update: {UpdateId}", update.Id);
                    }
                    else
                    {
                        _logger.LogWarning("Failed to parse enriched content for update: {UpdateId}", update.Id);
                        // Create basic enriched content as fallback
                        enrichedContent.Add(CreateFallbackEnrichedContent(update));
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to enrich content for update: {UpdateId}", update.Id);
                    // Add fallback enriched content
                    enrichedContent.Add(CreateFallbackEnrichedContent(update));
                }
            }

            _logger.LogInformation("Completed content enrichment: {Enriched}/{Total} updates", 
                enrichedContent.Count, updates.Count);

            return enrichedContent;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Content enrichment process failed");
            throw;
        }
    }

    public async Task<List<PresentationMetadata>> GeneratePresentationsAsync(List<EnrichedContent> enrichedContent)
    {
        var presentations = new List<PresentationMetadata>();

        try
        {
            _logger.LogInformation("Starting presentation generation for {Count} enriched updates", enrichedContent.Count);

            var audienceTypes = new[] 
            { 
                AudienceType.Executive, 
                AudienceType.Technical, 
                AudienceType.CustomerFacing 
            };

            foreach (var audienceType in audienceTypes)
            {
                try
                {
                    var title = audienceType switch
                    {
                        AudienceType.Executive => "Azure Updates - Executive Summary",
                        AudienceType.Technical => "Azure Updates - Technical Analysis",
                        AudienceType.CustomerFacing => "Azure Platform Updates",
                        _ => "Azure Updates"
                    };

                    _logger.LogDebug("Generating {AudienceType} presentation", audienceType);

                    var presentation = await _presentationService.CreatePresentationAsync(
                        enrichedContent, 
                        audienceType, 
                        title);

                    presentations.Add(presentation);

                    _logger.LogDebug("Successfully generated {AudienceType} presentation: {PresentationId}", 
                        audienceType, presentation.PresentationId);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to generate {AudienceType} presentation", audienceType);
                }
            }

            _logger.LogInformation("Completed presentation generation: {Generated} presentations", presentations.Count);
            return presentations;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Presentation generation process failed");
            throw;
        }
    }

    private EnrichedContent? ParseEnrichedContent(string updateId, string aiResponse)
    {
        try
        {
            // Try to extract JSON from AI response
            var jsonStart = aiResponse.IndexOf('{');
            var jsonEnd = aiResponse.LastIndexOf('}');

            if (jsonStart >= 0 && jsonEnd > jsonStart)
            {
                var jsonContent = aiResponse.Substring(jsonStart, jsonEnd - jsonStart + 1);
                var parsed = JsonSerializer.Deserialize<Dictionary<string, object>>(jsonContent);

                if (parsed != null)
                {
                    return new EnrichedContent
                    {
                        UpdateId = updateId,
                        ExecutiveSummary = GetStringValue(parsed, "executive_summary"),
                        TechnicalDetails = GetStringValue(parsed, "technical_details"),
                        BusinessImpact = GetStringValue(parsed, "business_impact"),
                        RiskAssessment = GetStringValue(parsed, "risk_assessment"),
                        ImplementationTimeline = GetStringValue(parsed, "implementation_timeline"),
                        CustomerActionItems = GetArrayValue(parsed, "customer_action_items"),
                        ContentQualityScore = 0.8,
                        EnrichmentTimestamp = DateTime.UtcNow
                    };
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to parse AI response for update: {UpdateId}", updateId);
        }

        return null;
    }

    private string GetStringValue(Dictionary<string, object> dict, string key)
    {
        return dict.TryGetValue(key, out var value) ? value?.ToString() ?? "" : "";
    }

    private List<string> GetArrayValue(Dictionary<string, object> dict, string key)
    {
        if (dict.TryGetValue(key, out var value) && value is JsonElement element && element.ValueKind == JsonValueKind.Array)
        {
            return element.EnumerateArray().Select(item => item.GetString() ?? "").ToList();
        }
        return new List<string>();
    }

    private EnrichedContent CreateFallbackEnrichedContent(AzureUpdate update)
    {
        return new EnrichedContent
        {
            UpdateId = update.Id,
            ExecutiveSummary = $"Azure {update.Category} update affecting {string.Join(", ", update.Services)}. Priority: {update.Priority}.",
            TechnicalDetails = $"This {update.Category.ToString().ToLowerInvariant()} update may impact existing deployments. Review requirements and test in non-production environments.",
            BusinessImpact = update.Priority == UpdatePriority.Critical || update.Priority == UpdatePriority.High 
                ? "High impact - requires immediate attention and planning."
                : "Medium impact - schedule review and assessment.",
            RiskAssessment = update.BreakingChanges ? "High risk due to breaking changes" : "Low to medium risk",
            ImplementationTimeline = "Review within 1-2 weeks, implement based on priority and impact assessment",
            CustomerActionItems = update.CustomerActionRequired 
                ? new List<string> { "Review update documentation", "Assess impact on systems", "Plan implementation" }
                : new List<string> { "Monitor for additional information" },
            ContentQualityScore = 0.5,
            EnrichmentTimestamp = DateTime.UtcNow
        };
    }
}