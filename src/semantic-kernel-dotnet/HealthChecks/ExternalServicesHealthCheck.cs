using Microsoft.Extensions.Diagnostics.HealthChecks;
using System.Diagnostics;

namespace SemanticKernel.ContentDiscovery.HealthChecks;

/// <summary>
/// Health check for external services used by the application
/// </summary>
public class ExternalServicesHealthCheck : IHealthCheck
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ExternalServicesHealthCheck> _logger;

    public ExternalServicesHealthCheck(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<ExternalServicesHealthCheck> logger)
    {
        _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var healthData = new Dictionary<string, object>();
        var stopwatch = Stopwatch.StartNew();
        var services = new List<string>();
        var failures = new List<string>();

        try
        {
            var httpClient = _httpClientFactory.CreateClient();
            httpClient.Timeout = TimeSpan.FromSeconds(10);

            // Check Brave Search API if configured
            var braveApiKey = _configuration["BraveSearch:ApiKey"];
            if (!string.IsNullOrEmpty(braveApiKey))
            {
                services.Add("brave_search");
                try
                {
                    var braveRequest = new HttpRequestMessage(HttpMethod.Get, "https://api.search.brave.com/res/v1/web/search?q=test");
                    braveRequest.Headers.Add("X-Subscription-Token", braveApiKey);
                    
                    var braveResponse = await httpClient.SendAsync(braveRequest, cancellationToken);
                    if (braveResponse.IsSuccessStatusCode)
                    {
                        healthData["brave_search_status"] = "healthy";
                    }
                    else
                    {
                        healthData["brave_search_status"] = $"unhealthy_status_{braveResponse.StatusCode}";
                        failures.Add("brave_search");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Brave Search health check failed");
                    healthData["brave_search_status"] = "unhealthy_exception";
                    healthData["brave_search_error"] = ex.Message;
                    failures.Add("brave_search");
                }
            }
            else
            {
                healthData["brave_search_status"] = "not_configured";
            }

            // Check Microsoft Learn MCP endpoint if available
            services.Add("microsoft_learn_mcp");
            try
            {
                var mcpResponse = await httpClient.GetAsync("https://docs.microsoft.com", cancellationToken);
                if (mcpResponse.IsSuccessStatusCode)
                {
                    healthData["microsoft_learn_status"] = "healthy";
                }
                else
                {
                    healthData["microsoft_learn_status"] = $"unhealthy_status_{mcpResponse.StatusCode}";
                    failures.Add("microsoft_learn_mcp");
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Microsoft Learn connectivity check failed");
                healthData["microsoft_learn_status"] = "unhealthy_exception";
                healthData["microsoft_learn_error"] = ex.Message;
                failures.Add("microsoft_learn_mcp");
            }

            // Check MVP Directory service
            services.Add("mvp_directory");
            try
            {
                var mvpResponse = await httpClient.GetAsync("https://mvp.microsoft.com", cancellationToken);
                if (mvpResponse.IsSuccessStatusCode)
                {
                    healthData["mvp_directory_status"] = "healthy";
                }
                else
                {
                    healthData["mvp_directory_status"] = $"unhealthy_status_{mvpResponse.StatusCode}";
                    failures.Add("mvp_directory");
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "MVP Directory connectivity check failed");
                healthData["mvp_directory_status"] = "unhealthy_exception";
                healthData["mvp_directory_error"] = ex.Message;
                failures.Add("mvp_directory");
            }

            stopwatch.Stop();
            healthData["health_check_duration_ms"] = stopwatch.ElapsedMilliseconds;
            healthData["services_checked"] = services;
            healthData["services_healthy"] = services.Count - failures.Count;
            healthData["services_failed"] = failures;

            if (failures.Count == 0)
            {
                return HealthCheckResult.Healthy(
                    "All external services are accessible", healthData);
            }
            else if (failures.Count < services.Count)
            {
                return HealthCheckResult.Degraded(
                    $"Some external services are not accessible: {string.Join(", ", failures)}", 
                    data: healthData);
            }
            else
            {
                return HealthCheckResult.Unhealthy(
                    "All external services are not accessible", data: healthData);
            }
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            healthData["health_check_duration_ms"] = stopwatch.ElapsedMilliseconds;
            healthData["error"] = ex.Message;

            _logger.LogError(ex, "External services health check failed");
            return HealthCheckResult.Unhealthy(
                "External services health check failed", ex, healthData);
        }
    }
}