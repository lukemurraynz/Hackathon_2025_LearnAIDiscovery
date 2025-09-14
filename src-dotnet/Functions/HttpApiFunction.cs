using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using AzureUpdatesGenerator.Services;
using AzureUpdatesGenerator.Models;
using System.Net;
using System.Text.Json;

namespace AzureUpdatesGenerator.Functions;

public class HttpApiFunction
{
    private readonly ILogger<HttpApiFunction> _logger;
    private readonly IAzureUpdatesService _azureUpdatesService;
    private readonly IRssParsingService _rssParsingService;
    private readonly IContentAnalysisService _contentAnalysisService;
    private readonly IPowerPointService _powerPointService;

    public HttpApiFunction(
        ILogger<HttpApiFunction> logger, 
        IAzureUpdatesService azureUpdatesService, 
        IRssParsingService rssParsingService,
        IContentAnalysisService contentAnalysisService,
        IPowerPointService powerPointService)
    {
        _logger = logger;
        _azureUpdatesService = azureUpdatesService;
        _rssParsingService = rssParsingService;
        _contentAnalysisService = contentAnalysisService;
        _powerPointService = powerPointService;
    }

    [Function("GeneratePresentations")]
    public async Task<HttpResponseData> GeneratePresentationsAsync([HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequestData req)
    {
        _logger.LogInformation("Generate presentations API called");

        try
        {
            var requestBody = await new StreamReader(req.Body).ReadToEndAsync();
            var requestData = string.IsNullOrEmpty(requestBody) ? new GeneratePresentationsRequest() : 
                JsonSerializer.Deserialize<GeneratePresentationsRequest>(requestBody);

            var maxUpdates = requestData?.MaxUpdates ?? 10;
            var daysLookback = requestData?.DaysLookback ?? 7;
            var audienceType = requestData?.AudienceType;

            _logger.LogInformation("Processing request: MaxUpdates={MaxUpdates}, DaysLookback={DaysLookback}, Audience={Audience}", 
                maxUpdates, daysLookback, audienceType?.ToString() ?? "All");

            var result = await _azureUpdatesService.ProcessUpdatesAsync(maxUpdates, daysLookback, audienceType);

            var response = req.CreateResponse(HttpStatusCode.OK);
            response.Headers.Add("Content-Type", "application/json");
            
            var responseData = new
            {
                success = result.Success,
                updatesProcessed = result.UpdatesProcessed,
                presentationsGenerated = result.PresentationsGenerated,
                executionTimeMs = result.ExecutionTime.TotalMilliseconds,
                presentations = result.GeneratedPresentations,
                warnings = result.Warnings,
                errorMessage = result.ErrorMessage
            };

            await response.WriteStringAsync(JsonSerializer.Serialize(responseData, new JsonSerializerOptions { WriteIndented = true }));
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Generate presentations API failed");
            return await CreateErrorResponse(req, HttpStatusCode.InternalServerError, ex.Message);
        }
    }

    [Function("GetLatestUpdates")]
    public async Task<HttpResponseData> GetLatestUpdatesAsync([HttpTrigger(AuthorizationLevel.Function, "get")] HttpRequestData req)
    {
        _logger.LogInformation("Get latest updates API called");

        try
        {
            var queryParams = System.Web.HttpUtility.ParseQueryString(req.Url.Query);
            var maxUpdates = int.TryParse(queryParams["maxUpdates"], out var max) ? max : 10;
            var daysLookback = int.TryParse(queryParams["daysLookback"], out var days) ? days : 7;

            var updates = await _rssParsingService.GetLatestUpdatesAsync(maxUpdates, daysLookback);

            var response = req.CreateResponse(HttpStatusCode.OK);
            response.Headers.Add("Content-Type", "application/json");
            
            await response.WriteStringAsync(JsonSerializer.Serialize(updates, new JsonSerializerOptions { WriteIndented = true }));
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Get latest updates API failed");
            return await CreateErrorResponse(req, HttpStatusCode.InternalServerError, ex.Message);
        }
    }

    [Function("TestFeeds")]
    public async Task<HttpResponseData> TestFeedsAsync([HttpTrigger(AuthorizationLevel.Function, "get")] HttpRequestData req)
    {
        _logger.LogInformation("Test feeds API called");

        try
        {
            var config = _rssParsingService.GetFeedsConfiguration();
            var testResults = new List<object>();

            foreach (var feed in config.Feeds.Where(f => f.Enabled))
            {
                var isWorking = await _rssParsingService.TestFeedAsync(feed.Url);
                testResults.Add(new
                {
                    feedId = feed.Id,
                    feedName = feed.Name,
                    url = feed.Url,
                    isWorking = isWorking
                });
            }

            var response = req.CreateResponse(HttpStatusCode.OK);
            response.Headers.Add("Content-Type", "application/json");

            var result = new
            {
                success = true,
                timestamp = DateTime.UtcNow,
                totalFeeds = config.Feeds.Count,
                enabledFeeds = config.Feeds.Count(f => f.Enabled),
                workingFeeds = testResults.Count(r => (bool)r.GetType().GetProperty("isWorking")!.GetValue(r)!),
                feeds = testResults
            };

            await response.WriteStringAsync(JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Test feeds API failed");
            return await CreateErrorResponse(req, HttpStatusCode.InternalServerError, ex.Message);
        }
    }

    [Function("EnrichContent")]
    public async Task<HttpResponseData> EnrichContentAsync([HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequestData req)
    {
        _logger.LogInformation("Enrich content API called");

        try
        {
            var requestBody = await new StreamReader(req.Body).ReadToEndAsync();
            var update = JsonSerializer.Deserialize<AzureUpdate>(requestBody);

            if (update == null)
            {
                return await CreateErrorResponse(req, HttpStatusCode.BadRequest, "Invalid update data");
            }

            var enrichedContent = await _contentAnalysisService.AnalyzeContentAsync(update);

            var response = req.CreateResponse(HttpStatusCode.OK);
            response.Headers.Add("Content-Type", "application/json");
            
            await response.WriteStringAsync(JsonSerializer.Serialize(enrichedContent, new JsonSerializerOptions { WriteIndented = true }));
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Enrich content API failed");
            return await CreateErrorResponse(req, HttpStatusCode.InternalServerError, ex.Message);
        }
    }



    [Function("DownloadPresentation")]
    public async Task<HttpResponseData> DownloadPresentationAsync([HttpTrigger(AuthorizationLevel.Function, "get")] HttpRequestData req)
    {
        _logger.LogInformation("Download presentation API called");

        try
        {
            var queryParams = System.Web.HttpUtility.ParseQueryString(req.Url.Query);
            var maxUpdates = int.TryParse(queryParams["maxUpdates"], out var max) ? max : 10;
            var daysLookback = int.TryParse(queryParams["daysLookback"], out var days) ? days : 7;
            var audienceType = Enum.TryParse<AudienceType>(queryParams["audienceType"], out var audience) ? audience : AudienceType.Technical;
            var title = queryParams["title"] ?? "Azure Updates Summary";

            var updates = await _rssParsingService.GetLatestUpdatesAsync(maxUpdates, daysLookback);
            var presentationBytes = await _powerPointService.GeneratePresentationBytesAsync(updates, audienceType, title);

            var response = req.CreateResponse(HttpStatusCode.OK);
            response.Headers.Add("Content-Type", "application/vnd.openxmlformats-officedocument.presentationml.presentation");
            response.Headers.Add("Content-Disposition", $"attachment; filename=\"Azure_Updates_{audienceType}_{DateTime.UtcNow:yyyyMMdd}.pptx\"");
            
            await response.WriteBytesAsync(presentationBytes);
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Download presentation API failed");
            return await CreateErrorResponse(req, HttpStatusCode.InternalServerError, ex.Message);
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
                rss_parsing = "available",
                azure_updates = "available"
            }
        };

        await response.WriteStringAsync(JsonSerializer.Serialize(healthData, new JsonSerializerOptions { WriteIndented = true }));
        return response;
    }

    private async Task<HttpResponseData> CreateErrorResponse(HttpRequestData req, HttpStatusCode statusCode, string message)
    {
        var response = req.CreateResponse(statusCode);
        response.Headers.Add("Content-Type", "application/json");
        
        var errorData = new { error = message, timestamp = DateTime.UtcNow };
        await response.WriteStringAsync(JsonSerializer.Serialize(errorData));
        
        return response;
    }
}

public class GeneratePresentationsRequest
{
    public int? MaxUpdates { get; set; }
    public int? DaysLookback { get; set; }
    public AudienceType? AudienceType { get; set; }
}