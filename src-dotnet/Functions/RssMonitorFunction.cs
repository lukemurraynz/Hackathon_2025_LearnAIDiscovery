using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using AzureUpdatesGenerator.Services;
using System.Text.Json;

namespace AzureUpdatesGenerator.Functions;

public class RssMonitorFunction
{
    private readonly ILogger<RssMonitorFunction> _logger;
    private readonly Kernel _kernel;
    private readonly IAzureUpdatesOrchestrator _orchestrator;

    public RssMonitorFunction(ILogger<RssMonitorFunction> logger, Kernel kernel, IAzureUpdatesOrchestrator orchestrator)
    {
        _logger = logger;
        _kernel = kernel;
        _orchestrator = orchestrator;
    }

    [Function("RssMonitor")]
    public async Task RunAsync([TimerTrigger("0 */4 * * * *")] TimerInfo myTimer)
    {
        _logger.LogInformation("RSS Monitor function executed at: {DateTime}", DateTime.UtcNow);

        if (myTimer.ScheduleStatus is not null)
        {
            _logger.LogInformation("Next timer schedule at: {NextRun}", myTimer.ScheduleStatus.Next);
        }

        try
        {
            // Use Semantic Kernel to orchestrate the entire workflow
            var prompt = """
            You are an AI assistant that helps monitor Azure updates and generate presentations.
            
            Your task is to:
            1. Fetch the latest Azure updates from RSS feed
            2. Analyze and categorize each update
            3. Enrich the content with business impact analysis
            4. Generate professional PowerPoint presentations for different audiences
            
            Please start by fetching the latest Azure updates for the past 7 days, maximum 10 updates.
            """;

            var executionSettings = new Microsoft.SemanticKernel.Connectors.OpenAI.OpenAIPromptExecutionSettings()
            {
                FunctionChoiceBehavior = Microsoft.SemanticKernel.Connectors.OpenAI.FunctionChoiceBehavior.Auto()
            };

            _logger.LogInformation("Starting Semantic Kernel orchestration...");

            var result = await _kernel.InvokePromptAsync(prompt, new(executionSettings));

            _logger.LogInformation("Semantic Kernel orchestration completed: {Result}", result.GetValue<string>());

            // Alternative direct orchestration approach
            _logger.LogInformation("Starting direct orchestration as fallback...");
            
            var processingResult = await _orchestrator.ProcessUpdatesAsync(maxUpdates: 10, daysLookback: 7);

            if (processingResult.Success)
            {
                _logger.LogInformation("Successfully processed {UpdatesProcessed} updates and generated {PresentationsGenerated} presentations", 
                    processingResult.UpdatesProcessed, processingResult.PresentationsGenerated);
            }
            else
            {
                _logger.LogError("Processing failed: {ErrorMessage}", processingResult.ErrorMessage);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "RSS Monitor function failed");
        }
    }
}