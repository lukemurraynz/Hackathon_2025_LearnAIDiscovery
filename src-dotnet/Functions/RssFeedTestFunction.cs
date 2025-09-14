using System.Net;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using AzureUpdatesGenerator.Services;
using System.Text.Json;

namespace AzureUpdatesGenerator.Functions;

public class RssFeedTestFunction
{
    private readonly ILogger<RssFeedTestFunction> _logger;
    private readonly IRssParsingService _rssParsingService;

    public RssFeedTestFunction(ILogger<RssFeedTestFunction> logger, IRssParsingService rssParsingService)
    {
        _logger = logger;
        _rssParsingService = rssParsingService;
    }

    [Function("TestRssFeeds")]
    public async Task<HttpResponseData> TestRssFeeds(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post")] HttpRequestData req)
    {
        _logger.LogInformation("Testing RSS feeds functionality");

        try
        {
            var response = req.CreateResponse(HttpStatusCode.OK);
            response.Headers.Add("Content-Type", "application/json");

            var config = _rssParsingService.GetFeedsConfiguration();
            var testResults = await _rssParsingService.TestAllFeedsAsync();
            var feedResults = await _rssParsingService.GetAllFeedResultsAsync();

            var result = new
            {
                success = true,
                timestamp = DateTime.UtcNow,
                configuration = new
                {
                    totalFeeds = config.Feeds.Count,
                    enabledFeeds = config.Feeds.Count(f => f.Enabled),
                    globalSettings = config.GlobalSettings,
                    categories = config.Categories
                },
                feedTests = testResults.Select(kvp => new
                {
                    feedId = kvp.Key,
                    feedName = config.Feeds.FirstOrDefault(f => f.Id == kvp.Key)?.Name ?? "Unknown",
                    url = config.Feeds.FirstOrDefault(f => f.Id == kvp.Key)?.Url ?? "Unknown",
                    isWorking = kvp.Value,
                    enabled = config.Feeds.FirstOrDefault(f => f.Id == kvp.Key)?.Enabled ?? false
                }),
                feedData = feedResults.Select(fr => new
                {
                    feedId = fr.FeedId,
                    feedName = fr.FeedName,
                    success = fr.Success,
                    updateCount = fr.Updates.Count,
                    processingTimeMs = fr.ProcessingTime.TotalMilliseconds,
                    errorMessage = fr.ErrorMessage,
                    sampleUpdates = fr.Updates.Take(3).Select(u => new
                    {
                        title = u.Title.Length > 100 ? u.Title[..100] + "..." : u.Title,
                        category = u.Category.ToString(),
                        priority = u.Priority.ToString(),
                        publicationDate = u.PublicationDate,
                        services = u.Services,
                        customerActionRequired = u.CustomerActionRequired,
                        breakingChanges = u.BreakingChanges,
                        source = u.Source
                    })
                }),
                summary = new
                {
                    totalFeeds = config.Feeds.Count,
                    workingFeeds = testResults.Count(kvp => kvp.Value),
                    failedFeeds = testResults.Count(kvp => !kvp.Value),
                    totalUpdatesFound = feedResults.Sum(fr => fr.Updates.Count),
                    successfulFeedFetches = feedResults.Count(fr => fr.Success),
                    averageProcessingTimeMs = feedResults.Where(fr => fr.Success).Any() 
                        ? feedResults.Where(fr => fr.Success).Average(fr => fr.ProcessingTime.TotalMilliseconds)
                        : 0
                }
            };

            await response.WriteStringAsync(JsonSerializer.Serialize(result, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = true
            }));

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error testing RSS feeds");
            
            var errorResponse = req.CreateResponse(HttpStatusCode.InternalServerError);
            errorResponse.Headers.Add("Content-Type", "application/json");
            
            var errorResult = new
            {
                success = false,
                error = ex.Message,
                timestamp = DateTime.UtcNow
            };
            
            await errorResponse.WriteStringAsync(JsonSerializer.Serialize(errorResult));
            return errorResponse;
        }
    }

    [Function("ImportLatestUpdates")]
    public async Task<HttpResponseData> ImportLatestUpdates(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post")] HttpRequestData req)
    {
        _logger.LogInformation("Importing latest updates from all RSS feeds");

        try
        {
            // Parse query parameters
            var query = System.Web.HttpUtility.ParseQueryString(req.Url.Query);
            if (!int.TryParse(query["maxUpdates"], out int maxUpdates))
                maxUpdates = 20;
            if (!int.TryParse(query["daysLookback"], out int daysLookback))
                daysLookback = 7;

            var updates = await _rssParsingService.GetLatestUpdatesAsync(maxUpdates, daysLookback);

            var response = req.CreateResponse(HttpStatusCode.OK);
            response.Headers.Add("Content-Type", "application/json");

            var result = new
            {
                success = true,
                timestamp = DateTime.UtcNow,
                parameters = new { maxUpdates, daysLookback },
                totalUpdates = updates.Count,
                updates = updates.Select(u => new
                {
                    id = u.Id,
                    title = u.Title,
                    description = u.Description.Length > 200 ? u.Description[..200] + "..." : u.Description,
                    link = u.Link,
                    publicationDate = u.PublicationDate,
                    category = u.Category.ToString(),
                    priority = u.Priority.ToString(),
                    services = u.Services,
                    regions = u.Regions,
                    customerActionRequired = u.CustomerActionRequired,
                    breakingChanges = u.BreakingChanges,
                    source = u.Source,
                    sourceCategory = u.SourceCategory,
                    tags = u.Tags
                }),
                categorySummary = updates.GroupBy(u => u.Category)
                    .Select(g => new { category = g.Key.ToString(), count = g.Count() }),
                prioritySummary = updates.GroupBy(u => u.Priority)
                    .Select(g => new { priority = g.Key.ToString(), count = g.Count() }),
                serviceSummary = updates.SelectMany(u => u.Services)
                    .GroupBy(s => s)
                    .OrderByDescending(g => g.Count())
                    .Take(10)
                    .Select(g => new { service = g.Key, count = g.Count() }),
                sourceSummary = updates.GroupBy(u => u.Source)
                    .Select(g => new { source = g.Key, count = g.Count() }),
                actionRequiredCount = updates.Count(u => u.CustomerActionRequired),
                breakingChangesCount = updates.Count(u => u.BreakingChanges)
            };

            await response.WriteStringAsync(JsonSerializer.Serialize(result, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = true
            }));

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error importing latest updates");
            
            var errorResponse = req.CreateResponse(HttpStatusCode.InternalServerError);
            errorResponse.Headers.Add("Content-Type", "application/json");
            
            var errorResult = new
            {
                success = false,
                error = ex.Message,
                timestamp = DateTime.UtcNow
            };
            
            await errorResponse.WriteStringAsync(JsonSerializer.Serialize(errorResult));
            return errorResponse;
        }
    }

    [Function("GetFeedConfiguration")]
    public async Task<HttpResponseData> GetFeedConfiguration(
        [HttpTrigger(AuthorizationLevel.Function, "get")] HttpRequestData req)
    {
        _logger.LogInformation("Getting RSS feed configuration");

        try
        {
            var config = _rssParsingService.GetFeedsConfiguration();
            
            var response = req.CreateResponse(HttpStatusCode.OK);
            response.Headers.Add("Content-Type", "application/json");

            await response.WriteStringAsync(JsonSerializer.Serialize(config, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = true
            }));

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting feed configuration");
            
            var errorResponse = req.CreateResponse(HttpStatusCode.InternalServerError);
            await errorResponse.WriteStringAsync($"{{\"error\": \"{ex.Message}\"}}");
            return errorResponse;
        }
    }
}