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
    private readonly IPowerPointService _powerPointService;
    private readonly ILogger<AzureUpdatesService> _logger;

    public AzureUpdatesService(
        IRssParsingService rssParsingService,
        IContentAnalysisService contentAnalysisService,
        IPowerPointService powerPointService,
        ILogger<AzureUpdatesService> logger)
    {
        _rssParsingService = rssParsingService;
        _contentAnalysisService = contentAnalysisService;
        _powerPointService = powerPointService;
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

            // Step 1: Fetch Azure updates from RSS feeds
            var updates = await _rssParsingService.GetLatestUpdatesAsync(maxUpdates, daysLookback);
            result.UpdatesProcessed = updates.Count;

            if (!updates.Any())
            {
                _logger.LogWarning("No updates found for processing");
                result.Success = true;
                result.ExecutionTime = DateTime.UtcNow - startTime;
                return result;
            }

            _logger.LogInformation("Processing {Count} updates for comprehensive presentation generation", updates.Count);

            // Step 2: Generate single comprehensive presentation
            var presentation = await GeneratePresentationForUpdatesAsync(updates);
            result.PresentationsGenerated = 1;
            result.GeneratedPresentations = new List<PresentationMetadata> { presentation };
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

    public async Task<string> GeneratePresentationAsync(List<AzureUpdate> updates, string title = "Azure Updates Summary")
    {
        try
        {
            _logger.LogInformation("Generating comprehensive presentation for {Count} updates", updates.Count);
            
            var sharePointUrl = await _powerPointService.CreatePresentationAsync(updates, title);
            
            _logger.LogInformation("Successfully generated comprehensive presentation");
            return sharePointUrl;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate comprehensive presentation");
            return $"Error generating presentation: {ex.Message}";
        }
    }

    private async Task<PresentationMetadata> GeneratePresentationForUpdatesAsync(List<AzureUpdate> updates)
    {
        var title = "Azure Updates - Comprehensive Summary";
        
        // Generate comprehensive PowerPoint presentation
        var sharePointUrl = await _powerPointService.CreatePresentationAsync(updates, title);
        
        // Generate text content for metadata description
        var textContent = await GeneratePresentationAsync(updates, title);
        
        return new PresentationMetadata
        {
            PresentationId = Guid.NewGuid().ToString(),
            Title = title,
            AudienceType = AudienceType.Technical, // Keep for backward compatibility, but not used in generation
            Description = "Comprehensive presentation with Executive Summary, Event Information, and Technical Details",
            CreatedDate = DateTime.UtcNow,
            SlideCount = CalculateSlideCount(updates),
            UpdateIds = updates.Select(u => u.Id).ToList(),
            TemplateUsed = "ComprehensiveTemplate",
            SharePointUrl = sharePointUrl,
            DownloadUrl = sharePointUrl // Same as SharePoint URL for now
        };
    }

    private int CalculateSlideCount(List<AzureUpdate> updates)
    {
        // Base slides: title, executive summary, event information summary, technical summary, conclusion
        var baseSlides = 5;
        
        // Content slides based on update count and categories
        var executiveSlides = Math.Min(Math.Max(updates.Count(u => u.Priority >= UpdatePriority.High) / 2, 1), 3);
        var eventSlides = Math.Min(updates.GroupBy(u => u.Category).Count(), 6);
        var technicalSlides = Math.Min(updates.Count(u => u.CustomerActionRequired || u.BreakingChanges), 8);
        
        return baseSlides + executiveSlides + eventSlides + technicalSlides;
    }
}