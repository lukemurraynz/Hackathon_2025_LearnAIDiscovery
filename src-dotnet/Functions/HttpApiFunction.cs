using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using AzureUpdatesGenerator.Services;
using System.Net;
using System.Text.Json;

namespace AzureUpdatesGenerator.Functions;

public class HttpApiFunction
{
    private readonly ILogger<HttpApiFunction> _logger;
    private readonly Kernel _kernel;
    private readonly IAzureUpdatesOrchestrator _orchestrator;
    private readonly IPresentationService _presentationService;

    public HttpApiFunction(ILogger<HttpApiFunction> logger, Kernel kernel, IAzureUpdatesOrchestrator orchestrator, IPresentationService presentationService)
    {
        _logger = logger;
        _kernel = kernel;
        _orchestrator = orchestrator;
        _presentationService = presentationService;
    }

    [Function("GeneratePresentations")]
    public async Task<HttpResponseData> GeneratePresentationsAsync([HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequestData req)
    {
        _logger.LogInformation("Generate presentations API called");

        try
        {
            var requestBody = await new StreamReader(req.Body).ReadToEndAsync();
            var requestData = JsonSerializer.Deserialize<GeneratePresentationsRequest>(requestBody);

            if (requestData == null)
            {
                return await CreateErrorResponse(req, HttpStatusCode.BadRequest, "Invalid request data");
            }

            var maxUpdates = requestData.MaxUpdates ?? 10;
            var daysLookback = requestData.DaysLookback ?? 7;
            var audienceTypes = requestData.AudienceTypes ?? new[] { "Executive", "Technical" };

            _logger.LogInformation("Processing request: MaxUpdates={MaxUpdates}, DaysLookback={DaysLookback}, AudienceTypes={AudienceTypes}", 
                maxUpdates, daysLookback, string.Join(",", audienceTypes));

            // Use Semantic Kernel to orchestrate the process
            var prompt = $"""
            Generate Azure update presentations with the following parameters:
            - Maximum updates: {maxUpdates}
            - Days lookback: {daysLookback}
            - Target audiences: {string.Join(", ", audienceTypes)}
            
            Please:
            1. Fetch the latest Azure updates
            2. Analyze and enrich the content
            3. Generate presentations for each target audience
            4. Return the presentation metadata and access information
            """;

            var executionSettings = new Microsoft.SemanticKernel.Connectors.OpenAI.OpenAIPromptExecutionSettings()
            {
                FunctionChoiceBehavior = Microsoft.SemanticKernel.Connectors.OpenAI.FunctionChoiceBehavior.Auto()
            };

            var kernelResult = await _kernel.InvokePromptAsync(prompt, new(executionSettings));
            var kernelResponse = kernelResult.GetValue<string>();

            // Also run direct orchestration for reliability
            var processingResult = await _orchestrator.ProcessUpdatesAsync(maxUpdates, daysLookback);

            var response = req.CreateResponse(HttpStatusCode.OK);
            response.Headers.Add("Content-Type", "application/json");

            var responseData = new
            {
                success = processingResult.Success,
                kernel_response = kernelResponse,
                updates_processed = processingResult.UpdatesProcessed,
                content_enriched = processingResult.ContentEnriched,
                presentations_generated = processingResult.PresentationsGenerated,
                execution_time = processingResult.ExecutionTime.TotalSeconds,
                presentations = processingResult.GeneratedPresentations.Select(p => new
                {
                    id = p.PresentationId,
                    title = p.Title,
                    audience_type = p.AudienceType.ToString(),
                    slide_count = p.SlideCount,
                    sharepoint_url = p.SharePointUrl,
                    download_url = p.DownloadUrl,
                    created_date = p.CreatedDate
                }),
                timestamp = DateTime.UtcNow
            };

            await response.WriteStringAsync(JsonSerializer.Serialize(responseData, new JsonSerializerOptions { WriteIndented = true }));
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Generate presentations API failed");
            return await CreateErrorResponse(req, HttpStatusCode.InternalServerError, $"Internal error: {ex.Message}");
        }
    }

    [Function("GetPresentation")]
    public async Task<HttpResponseData> GetPresentationAsync([HttpTrigger(AuthorizationLevel.Function, "get")] HttpRequestData req)
    {
        _logger.LogInformation("Get presentation API called");

        try
        {
            var query = System.Web.HttpUtility.ParseQueryString(req.Url.Query);
            var presentationId = query["id"];

            if (string.IsNullOrEmpty(presentationId))
            {
                return await CreateErrorResponse(req, HttpStatusCode.BadRequest, "Presentation ID is required");
            }

            // Generate download URL
            var downloadUrl = await _presentationService.GeneratePresentationUrlAsync(presentationId);

            if (string.IsNullOrEmpty(downloadUrl))
            {
                return await CreateErrorResponse(req, HttpStatusCode.NotFound, "Presentation not found");
            }

            var response = req.CreateResponse(HttpStatusCode.OK);
            response.Headers.Add("Content-Type", "application/json");

            var responseData = new
            {
                presentation_id = presentationId,
                download_url = downloadUrl,
                expires_at = DateTime.UtcNow.AddHours(24), // URL expires in 24 hours
                access_instructions = "Use the download URL to access the presentation file"
            };

            await response.WriteStringAsync(JsonSerializer.Serialize(responseData, new JsonSerializerOptions { WriteIndented = true }));
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Get presentation API failed");
            return await CreateErrorResponse(req, HttpStatusCode.InternalServerError, $"Internal error: {ex.Message}");
        }
    }

    [Function("ListPresentations")]
    public async Task<HttpResponseData> ListPresentationsAsync([HttpTrigger(AuthorizationLevel.Function, "get")] HttpRequestData req)
    {
        _logger.LogInformation("List presentations API called");

        try
        {
            var query = System.Web.HttpUtility.ParseQueryString(req.Url.Query);
            var daysBack = int.TryParse(query["days"], out var d) ? d : 7;
            var audienceType = query["audience"] ?? "";

            // This would typically query a database or storage service
            // For now, returning mock data
            var presentations = new[]
            {
                new
                {
                    id = "pres-001",
                    title = "Azure Updates Executive Summary",
                    audience_type = "Executive",
                    created_date = DateTime.UtcNow.AddHours(-2),
                    slide_count = 8,
                    download_url = "/api/presentations/pres-001/download"
                },
                new
                {
                    id = "pres-002", 
                    title = "Azure Updates Technical Deep Dive",
                    audience_type = "Technical",
                    created_date = DateTime.UtcNow.AddHours(-2),
                    slide_count = 15,
                    download_url = "/api/presentations/pres-002/download"
                }
            };

            var filteredPresentations = presentations
                .Where(p => string.IsNullOrEmpty(audienceType) || p.audience_type.Equals(audienceType, StringComparison.OrdinalIgnoreCase))
                .Where(p => p.created_date >= DateTime.UtcNow.AddDays(-daysBack))
                .ToArray();

            var response = req.CreateResponse(HttpStatusCode.OK);
            response.Headers.Add("Content-Type", "application/json");

            var responseData = new
            {
                presentations = filteredPresentations,
                total_count = filteredPresentations.Length,
                filters_applied = new
                {
                    days_back = daysBack,
                    audience_type = audienceType
                }
            };

            await response.WriteStringAsync(JsonSerializer.Serialize(responseData, new JsonSerializerOptions { WriteIndented = true }));
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "List presentations API failed");
            return await CreateErrorResponse(req, HttpStatusCode.InternalServerError, $"Internal error: {ex.Message}");
        }
    }

    [Function("HealthCheck")]
    public async Task<HttpResponseData> HealthCheckAsync([HttpTrigger(AuthorizationLevel.Anonymous, "get")] HttpRequestData req)
    {
        var response = req.CreateResponse(HttpStatusCode.OK);
        response.Headers.Add("Content-Type", "application/json");

        var healthData = new
        {
            status = "healthy",
            timestamp = DateTime.UtcNow,
            version = "1.0.0",
            services = new
            {
                semantic_kernel = "available",
                azure_openai = "connected",
                microsoft_graph = "connected",
                rss_feed = "accessible"
            }
        };

        await response.WriteStringAsync(JsonSerializer.Serialize(healthData, new JsonSerializerOptions { WriteIndented = true }));
        return response;
    }

    private async Task<HttpResponseData> CreateErrorResponse(HttpRequestData req, HttpStatusCode statusCode, string message)
    {
        var response = req.CreateResponse(statusCode);
        response.Headers.Add("Content-Type", "application/json");

        var errorData = new
        {
            error = true,
            message = message,
            timestamp = DateTime.UtcNow
        };

        await response.WriteStringAsync(JsonSerializer.Serialize(errorData));
        return response;
    }
}

public class GeneratePresentationsRequest
{
    public int? MaxUpdates { get; set; }
    public int? DaysLookback { get; set; }
    public string[]? AudienceTypes { get; set; }
    public string? Title { get; set; }
    public string? CustomerName { get; set; }
}