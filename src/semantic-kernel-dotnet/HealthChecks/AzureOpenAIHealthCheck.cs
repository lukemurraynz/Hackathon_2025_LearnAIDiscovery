using Microsoft.Extensions.Diagnostics.HealthChecks;
using Azure.Identity;
using System.Diagnostics;

namespace SemanticKernel.ContentDiscovery.HealthChecks;

/// <summary>
/// Health check for Azure OpenAI connectivity and authentication
/// </summary>
public class AzureOpenAIHealthCheck : IHealthCheck
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<AzureOpenAIHealthCheck> _logger;

    public AzureOpenAIHealthCheck(
        IConfiguration configuration,
        ILogger<AzureOpenAIHealthCheck> logger)
    {
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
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
            var azureOpenAIEndpoint = _configuration["AzureOpenAI:Endpoint"];
            var openAIApiKey = _configuration["OpenAI:ApiKey"];

            if (string.IsNullOrEmpty(azureOpenAIEndpoint) && string.IsNullOrEmpty(openAIApiKey))
            {
                healthData["configuration_status"] = "No AI service configured";
                return HealthCheckResult.Degraded(
                    "No Azure OpenAI endpoint or OpenAI API key configured", data: healthData);
            }

            // Check Azure OpenAI if configured
            if (!string.IsNullOrEmpty(azureOpenAIEndpoint))
            {
                healthData["azure_openai_endpoint"] = azureOpenAIEndpoint;
                healthData["authentication_method"] = "managed_identity";

                try
                {
                    var credential = new DefaultAzureCredential();
                    // Simple connectivity test by creating a credential and checking endpoint
                    var tokenRequest = new Azure.Core.TokenRequestContext(new[] { "https://cognitiveservices.azure.com/.default" });
                    var token = await credential.GetTokenAsync(tokenRequest, cancellationToken);
                    
                    healthData["azure_openai_accessible"] = true;
                    healthData["token_expiry"] = token.ExpiresOn.ToString();
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Azure OpenAI health check failed");
                    healthData["azure_openai_accessible"] = false;
                    healthData["azure_openai_error"] = ex.Message;
                    
                    return HealthCheckResult.Degraded(
                        "Azure OpenAI is not accessible", ex, healthData);
                }
            }

            // Check OpenAI API if configured
            if (!string.IsNullOrEmpty(openAIApiKey))
            {
                healthData["openai_api_configured"] = true;
                healthData["authentication_method"] = "api_key";

                try
                {
                    // Simple HTTP test to OpenAI API
                    using var httpClient = new HttpClient();
                    httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {openAIApiKey}");
                    var response = await httpClient.GetAsync("https://api.openai.com/v1/models", cancellationToken);
                    
                    healthData["openai_api_accessible"] = response.IsSuccessStatusCode;
                    healthData["status_code"] = response.StatusCode.ToString();
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "OpenAI API health check failed");
                    healthData["openai_api_accessible"] = false;
                    healthData["openai_api_error"] = ex.Message;
                    
                    return HealthCheckResult.Degraded(
                        "OpenAI API is not accessible", ex, healthData);
                }
            }

            stopwatch.Stop();
            healthData["health_check_duration_ms"] = stopwatch.ElapsedMilliseconds;

            return HealthCheckResult.Healthy(
                "AI services are accessible", healthData);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            healthData["health_check_duration_ms"] = stopwatch.ElapsedMilliseconds;
            healthData["error"] = ex.Message;

            _logger.LogError(ex, "Azure OpenAI health check failed");
            return HealthCheckResult.Unhealthy(
                "Azure OpenAI health check failed", ex, healthData);
        }
    }
}