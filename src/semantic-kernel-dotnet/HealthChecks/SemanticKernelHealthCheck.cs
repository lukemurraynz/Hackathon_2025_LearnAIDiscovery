using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using System.Diagnostics;

namespace SemanticKernel.ContentDiscovery.HealthChecks;

/// <summary>
/// Health check for Semantic Kernel AI services and plugin functionality
/// </summary>
public class SemanticKernelHealthCheck : IHealthCheck
{
    private readonly Kernel _kernel;
    private readonly IChatCompletionService? _chatService;
    private readonly ILogger<SemanticKernelHealthCheck> _logger;

    public SemanticKernelHealthCheck(
        Kernel kernel,
        IServiceProvider serviceProvider,
        ILogger<SemanticKernelHealthCheck> logger)
    {
        _kernel = kernel ?? throw new ArgumentNullException(nameof(kernel));
        _chatService = serviceProvider.GetService<IChatCompletionService>();
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var healthData = new Dictionary<string, object>();
        var stopwatch = Stopwatch.StartNew();

        try
        {
            // Check if Kernel is properly initialized
            if (_kernel == null)
            {
                return HealthCheckResult.Unhealthy("Semantic Kernel is not initialized", 
                    data: healthData);
            }

            healthData["kernel_initialized"] = true;
            healthData["plugins_count"] = _kernel.Plugins.Count();

            // Check AI service availability
            if (_chatService != null)
            {
                healthData["chat_service_available"] = true;
                healthData["chat_service_type"] = _chatService.GetType().Name;

                // Perform a lightweight AI service test
                try
                {
                    var testResult = await _chatService.GetChatMessageContentAsync(
                        "Test connectivity", 
                        cancellationToken: cancellationToken);
                    
                    healthData["ai_service_responsive"] = true;
                    healthData["test_response_length"] = testResult.Content?.Length ?? 0;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "AI service health check failed");
                    healthData["ai_service_responsive"] = false;
                    healthData["ai_service_error"] = ex.Message;
                    
                    return HealthCheckResult.Degraded(
                        "AI service is not responsive", ex, healthData);
                }
            }
            else
            {
                healthData["chat_service_available"] = false;
                return HealthCheckResult.Degraded(
                    "No chat completion service configured", data: healthData);
            }

            // Check plugin health
            var pluginNames = _kernel.Plugins.Select(p => p.Name).ToList();
            healthData["plugin_names"] = pluginNames;

            stopwatch.Stop();
            healthData["health_check_duration_ms"] = stopwatch.ElapsedMilliseconds;

            return HealthCheckResult.Healthy(
                "Semantic Kernel is operational", healthData);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            healthData["health_check_duration_ms"] = stopwatch.ElapsedMilliseconds;
            healthData["error"] = ex.Message;

            _logger.LogError(ex, "Semantic Kernel health check failed");
            return HealthCheckResult.Unhealthy(
                "Semantic Kernel health check failed", ex, healthData);
        }
    }
}