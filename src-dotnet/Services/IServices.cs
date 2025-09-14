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
    Task<ProcessingResult> ProcessUpdatesAsync(int maxUpdates = 10, int daysLookback = 7, AudienceType? audienceType = null);
    Task<string> GeneratePresentationAsync(List<AzureUpdate> updates, AudienceType audienceType = AudienceType.Technical, string title = "Azure Updates Summary");
}



public interface IContentAnalysisService
{
    Task<EnrichedContent> AnalyzeContentAsync(AzureUpdate update);
    Task<string> GeneratePersonaContentAsync(List<AzureUpdate> updates, AudienceType audienceType, string title);
}

public interface IPowerPointService
{
    Task<string> CreatePresentationAsync(List<AzureUpdate> updates, AudienceType audienceType, string title);
    Task<string> SaveToSharePointAsync(byte[] presentationData, string fileName, AudienceType audienceType);
    Task<byte[]> GeneratePresentationBytesAsync(List<AzureUpdate> updates, AudienceType audienceType, string title);
}