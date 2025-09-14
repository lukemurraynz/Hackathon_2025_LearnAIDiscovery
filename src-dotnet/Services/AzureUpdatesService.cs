using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using AzureUpdatesGenerator.Models;
using System.Text.Json;
using System.Text;

namespace AzureUpdatesGenerator.Services;

public class AzureUpdatesService : IAzureUpdatesService
{
    private readonly IRssParsingService _rssParsingService;
    private readonly IContentAnalysisService _contentAnalysisService;
    private readonly ICosmosDbService _cosmosDbService;
    private readonly ILogger<AzureUpdatesService> _logger;

    public AzureUpdatesService(
        IRssParsingService rssParsingService,
        IContentAnalysisService contentAnalysisService,
        ICosmosDbService cosmosDbService,
        ILogger<AzureUpdatesService> logger)
    {
        _rssParsingService = rssParsingService;
        _contentAnalysisService = contentAnalysisService;
        _cosmosDbService = cosmosDbService;
        _logger = logger;
    }

    public async Task<ProcessingResult> ProcessUpdatesAsync(int maxUpdates = 10, int daysLookback = 7, AudienceType? audienceType = null)
    {
        var startTime = DateTime.UtcNow;
        var result = new ProcessingResult();

        try
        {
            _logger.LogInformation("Starting Azure Updates processing: maxUpdates={MaxUpdates}, daysLookback={DaysLookback}, audience={Audience}", 
                maxUpdates, daysLookback, audienceType?.ToString() ?? "All");

            // Step 1: Fetch Azure updates from RSS feeds
            var rssUpdates = await _rssParsingService.GetLatestUpdatesAsync(maxUpdates, daysLookback);
            
            // Step 2: Store new updates in Cosmos DB and get recent updates from database
            var newUpdatesStored = 0;
            foreach (var update in rssUpdates)
            {
                if (!await _cosmosDbService.UpdateExistsAsync(update.Id))
                {
                    if (await _cosmosDbService.StoreUpdateAsync(update))
                    {
                        newUpdatesStored++;
                    }
                }
            }
            
            _logger.LogInformation("Stored {NewCount} new updates in Cosmos DB", newUpdatesStored);
            
            // Step 3: Get processed updates from Cosmos DB for presentation generation
            var updates = await _cosmosDbService.GetRecentUpdatesAsync(daysLookback, maxUpdates);
            result.UpdatesProcessed = updates.Count;

            if (!updates.Any())
            {
                _logger.LogWarning("No updates found for processing");
                result.Success = true;
                result.ExecutionTime = DateTime.UtcNow - startTime;
                return result;
            }

            _logger.LogInformation("Processing {Count} updates from Cosmos DB for presentation generation", updates.Count);

            // Step 4: Generate presentations for different audiences or specific audience
            var presentations = new List<PresentationMetadata>();
            
            if (audienceType.HasValue)
            {
                // Generate for specific audience
                var presentation = await GeneratePresentationForAudienceAsync(updates, audienceType.Value);
                presentations.Add(presentation);
                
                // Store presentation metadata in Cosmos DB
                await _cosmosDbService.StorePresentationAsync(presentation);
            }
            else
            {
                // Generate for key audiences
                var audiences = new[] { AudienceType.Executive, AudienceType.Technical, AudienceType.CustomerFacing };
                
                foreach (var audience in audiences)
                {
                    try
                    {
                        var presentation = await GeneratePresentationForAudienceAsync(updates, audience);
                        presentations.Add(presentation);
                        
                        // Store presentation metadata in Cosmos DB
                        await _cosmosDbService.StorePresentationAsync(presentation);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to generate presentation for {Audience}", audience);
                        result.Warnings.Add($"Failed to generate {audience} presentation: {ex.Message}");
                    }
                }
            }

            result.PresentationsGenerated = presentations.Count;
            result.GeneratedPresentations = presentations;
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

    public async Task<string> GeneratePresentationAsync(List<AzureUpdate> updates, AudienceType audienceType = AudienceType.Technical, string title = "Azure Updates Summary")
    {
        try
        {
            _logger.LogInformation("Generating {Audience} presentation for {Count} updates", audienceType, updates.Count);
            
            var content = await _contentAnalysisService.GeneratePersonaContentAsync(updates, audienceType, title);
            
            _logger.LogInformation("Successfully generated {Audience} presentation content", audienceType);
            return content;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate {Audience} presentation", audienceType);
            return $"Error generating {audienceType} presentation: {ex.Message}";
        }
    }

    private async Task<PresentationMetadata> GeneratePresentationForAudienceAsync(List<AzureUpdate> updates, AudienceType audience)
    {
        var title = $"Azure Updates - {GetAudienceDisplayName(audience)} Summary";
        var content = await GeneratePresentationAsync(updates, audience, title);
        
        return new PresentationMetadata
        {
            PresentationId = Guid.NewGuid().ToString(),
            Title = title,
            AudienceType = audience,
            Description = content,
            CreatedDate = DateTime.UtcNow,
            SlideCount = CalculateSlideCount(updates, audience),
            UpdateIds = updates.Select(u => u.Id).ToList(),
            TemplateUsed = $"{audience}Template"
        };
    }

    private string GetAudienceDisplayName(AudienceType audience)
    {
        return audience switch
        {
            AudienceType.Executive => "Executive",
            AudienceType.Technical => "Technical",
            AudienceType.CustomerFacing => "Customer",
            AudienceType.Internal => "Internal",
            AudienceType.Partner => "Partner",
            _ => "General"
        };
    }

    private int CalculateSlideCount(List<AzureUpdate> updates, AudienceType audience)
    {
        // Base slides: title + summary + conclusion
        var baseSlides = 3;
        
        // Content slides based on audience and update count
        var contentSlides = audience switch
        {
            AudienceType.Executive => Math.Min(updates.Count / 2, 5), // Consolidated view
            AudienceType.Technical => updates.Count, // Detailed view
            AudienceType.CustomerFacing => Math.Min(updates.Count, 8), // Focused view
            _ => Math.Min(updates.Count, 6) // Standard view
        };
        
        return baseSlides + contentSlides;
    }
}