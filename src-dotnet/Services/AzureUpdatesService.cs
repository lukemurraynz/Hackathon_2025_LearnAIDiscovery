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
    private readonly Kernel _kernel;
    private readonly ILogger<AzureUpdatesService> _logger;

    public AzureUpdatesService(
        IRssParsingService rssParsingService,
        Kernel kernel,
        ILogger<AzureUpdatesService> logger)
    {
        _rssParsingService = rssParsingService;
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

            // Step 2: Generate presentation
            var presentationContent = await GeneratePresentationAsync(updates);
            result.PresentationsGenerated = 1;
            result.GeneratedPresentations = new List<PresentationMetadata>
            {
                new PresentationMetadata
                {
                    PresentationId = Guid.NewGuid().ToString(),
                    Title = "Azure Updates Summary",
                    AudienceType = AudienceType.Technical,
                    Description = presentationContent,
                    CreatedDate = DateTime.UtcNow,
                    SlideCount = updates.Count + 2 // title + summary + updates
                }
            };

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
            _logger.LogInformation("Generating presentation for {Count} updates", updates.Count);

            var chatCompletionService = _kernel.GetRequiredService<IChatCompletionService>();

            // Create a summary of updates
            var updatesText = new StringBuilder();
            foreach (var update in updates)
            {
                updatesText.AppendLine($"- {update.Title} ({update.Category})");
                updatesText.AppendLine($"  Priority: {update.Priority}");
                updatesText.AppendLine($"  Services: {string.Join(", ", update.Services)}");
                if (update.BreakingChanges)
                    updatesText.AppendLine("  ⚠️ Contains breaking changes");
                updatesText.AppendLine();
            }

            var prompt = $"""
            Create a professional PowerPoint presentation summary for the following Azure updates:

            {updatesText}

            Please provide:
            1. Executive Summary (key highlights)
            2. Priority items that need immediate attention
            3. Breaking changes summary (if any)
            4. Recommended actions

            Keep it concise and business-focused.
            """;

            var response = await chatCompletionService.GetChatMessageContentAsync(prompt, kernel: _kernel);
            
            _logger.LogInformation("Successfully generated presentation content");
            return response.Content ?? "Unable to generate presentation content";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate presentation");
            return $"Error generating presentation: {ex.Message}";
        }
    }
}