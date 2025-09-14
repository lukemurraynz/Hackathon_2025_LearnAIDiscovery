using AzureUpdatesGenerator.Models;

namespace AzureUpdatesGenerator.Services;

public interface IRssParsingService
{
    Task<List<AzureUpdate>> GetLatestUpdatesAsync(int maxUpdates = 10, int daysLookback = 7);
    Task<AzureUpdate?> ParseUpdateItemAsync(string rssItem);
    Task<List<RssFeedResult>> GetAllFeedResultsAsync();
    Task<bool> TestFeedAsync(string feedUrl);
    Task<Dictionary<string, bool>> TestAllFeedsAsync();
    RssFeedsConfiguration GetFeedsConfiguration();
}

public interface IPresentationService
{
    Task<PresentationMetadata> CreatePresentationAsync(List<EnrichedContent> enrichedContent, AudienceType audienceType, string title, int maxSlides = 15);
    Task<string> GeneratePresentationUrlAsync(string presentationId);
    Task<bool> UploadToSharePointAsync(string presentationId, Stream presentationStream);
}

public interface INotificationService
{
    Task SendEmailNotificationAsync(string recipient, PresentationMetadata presentation);
    Task SendTeamsNotificationAsync(string channelId, PresentationMetadata presentation);
    Task<bool> ShareWithUsersAsync(string presentationId, List<string> userEmails);
}

public interface IAzureUpdatesOrchestrator
{
    Task<ProcessingResult> ProcessUpdatesAsync(int maxUpdates = 10, int daysLookback = 7);
    Task<List<PresentationMetadata>> GeneratePresentationsAsync(List<EnrichedContent> enrichedContent);
    Task<List<EnrichedContent>> EnrichContentAsync(List<AzureUpdate> updates);
}