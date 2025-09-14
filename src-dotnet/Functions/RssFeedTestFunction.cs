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
                    isWorking = isWorking,
                    priority = feed.Priority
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
            _logger.LogError(ex, "RSS feed testing failed");
            
            var response = req.CreateResponse(HttpStatusCode.InternalServerError);
            response.Headers.Add("Content-Type", "application/json");
            
            var errorResult = new 
            { 
                success = false, 
                error = ex.Message, 
                timestamp = DateTime.UtcNow 
            };
            
            await response.WriteStringAsync(JsonSerializer.Serialize(errorResult));
            return response;
        }
    }

    [Function("GetFeedSample")]
    public async Task<HttpResponseData> GetFeedSample(
        [HttpTrigger(AuthorizationLevel.Function, "get")] HttpRequestData req)
    {
        _logger.LogInformation("Getting RSS feed sample data");

        try
        {
            var updates = await _rssParsingService.GetLatestUpdatesAsync(5, 7);
            
            var response = req.CreateResponse(HttpStatusCode.OK);
            response.Headers.Add("Content-Type", "application/json");
            
            var result = new
            {
                success = true,
                timestamp = DateTime.UtcNow,
                sampleSize = updates.Count,
                updates = updates
            };

            await response.WriteStringAsync(JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Getting RSS feed sample failed");
            
            var response = req.CreateResponse(HttpStatusCode.InternalServerError);
            response.Headers.Add("Content-Type", "application/json");
            
            var errorResult = new 
            { 
                success = false, 
                error = ex.Message, 
                timestamp = DateTime.UtcNow 
            };
            
            await response.WriteStringAsync(JsonSerializer.Serialize(errorResult));
            return response;
        }
    }
}