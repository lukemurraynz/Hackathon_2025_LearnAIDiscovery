using AzureUpdatesGenerator.Models;

namespace AzureUpdatesGenerator.Services;

public interface IRssParsingService
{
    Task<List<AzureUpdate>> GetLatestUpdatesAsync(int maxUpdates = 10, int daysLookback = 7);
    Task<bool> TestFeedAsync(string feedUrl);
    RssFeedsConfiguration GetFeedsConfiguration();
}

public interface IAzureUpdatesService
{
    Task<ProcessingResult> ProcessUpdatesAsync(int maxUpdates = 10, int daysLookback = 7);
    Task<string> GeneratePresentationAsync(List<AzureUpdate> updates, string title = "Azure Updates Summary");
}