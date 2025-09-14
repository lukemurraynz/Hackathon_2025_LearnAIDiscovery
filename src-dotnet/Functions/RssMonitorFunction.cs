using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using AzureUpdatesGenerator.Services;

namespace AzureUpdatesGenerator.Functions;

public class RssMonitorFunction
{
    private readonly ILogger<RssMonitorFunction> _logger;
    private readonly IAzureUpdatesService _azureUpdatesService;

    public RssMonitorFunction(ILogger<RssMonitorFunction> logger, IAzureUpdatesService azureUpdatesService)
    {
        _logger = logger;
        _azureUpdatesService = azureUpdatesService;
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
            var result = await _azureUpdatesService.ProcessUpdatesAsync(maxUpdates: 10, daysLookback: 7);

            if (result.Success)
            {
                _logger.LogInformation("Successfully processed {UpdatesProcessed} updates and generated {PresentationsGenerated} presentations in {Duration}ms", 
                    result.UpdatesProcessed, result.PresentationsGenerated, result.ExecutionTime.TotalMilliseconds);
            }
            else
            {
                _logger.LogError("Processing failed: {ErrorMessage}", result.ErrorMessage);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "RSS Monitor function failed");
        }
    }
}