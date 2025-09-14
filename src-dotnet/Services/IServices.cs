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

public interface IContentAnalysisService
{
    Task<EnrichedContent> AnalyzeContentAsync(AzureUpdate update);
}

public interface IPowerPointService
{
    Task<string> CreatePresentationAsync(List<AzureUpdate> updates, string title);
    Task<string> SaveToSharePointAsync(byte[] presentationData, string fileName);
    Task<byte[]> GeneratePresentationBytesAsync(List<AzureUpdate> updates, string title);
}