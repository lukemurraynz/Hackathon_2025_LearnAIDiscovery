using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using AzureUpdatesGenerator.Models;
using System.Net;

namespace AzureUpdatesGenerator.Services;

/// <summary>
/// Service for managing data persistence in Azure Cosmos DB.
/// Handles storage and retrieval of Azure updates and presentations.
/// </summary>
public class CosmosDbService : ICosmosDbService
{
    private readonly CosmosClient _cosmosClient;
    private readonly Database _database;
    private readonly Container _updatesContainer;
    private readonly Container _presentationsContainer;
    private readonly ILogger<CosmosDbService> _logger;

    public CosmosDbService(
        CosmosClient cosmosClient,
        IConfiguration configuration,
        ILogger<CosmosDbService> logger)
    {
        _cosmosClient = cosmosClient;
        _logger = logger;

        var databaseName = configuration["CosmosDB:DatabaseName"] ?? "AzureUpdatesDB";
        var containerName = configuration["CosmosDB:ContainerName"] ?? "AzureUpdates";
        var presentationsContainerName = configuration["CosmosDB:PresentationsContainerName"] ?? "Presentations";

        _database = _cosmosClient.GetDatabase(databaseName);
        _updatesContainer = _database.GetContainer(containerName);
        _presentationsContainer = _database.GetContainer(presentationsContainerName);
    }

    /// <summary>
    /// Stores an Azure update in Cosmos DB with deduplication.
    /// </summary>
    /// <param name="update">The Azure update to store.</param>
    /// <returns>True if the update was stored or already existed, false if an error occurred.</returns>
    public async Task<bool> StoreUpdateAsync(AzureUpdate update)
    {
        try
        {
            // Create a document with consistent ID format
            var document = new AzureUpdateDocument
            {
                Id = update.Id,
                Title = update.Title,
                Description = update.Description,
                PublishedDate = update.PublicationDate,
                Link = update.Link,
                Category = update.Category.ToString(),
                Services = update.Services,
                Priority = (int)update.Priority,
                CreatedDate = DateTime.UtcNow,
                LastModified = DateTime.UtcNow
            };

            await _updatesContainer.UpsertItemAsync(document, new PartitionKey(document.Id));
            _logger.LogInformation("Successfully stored Azure update: {UpdateId}", update.Id);
            return true;
        }
        catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.Conflict)
        {
            _logger.LogDebug("Azure update already exists: {UpdateId}", update.Id);
            return true; // Already exists, which is fine
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to store Azure update: {UpdateId}", update.Id);
            return false;
        }
    }

    /// <summary>
    /// Retrieves recent Azure updates from Cosmos DB.
    /// </summary>
    /// <param name="daysLookback">Number of days to look back for updates.</param>
    /// <param name="maxUpdates">Maximum number of updates to retrieve.</param>
    /// <returns>List of recent Azure updates.</returns>
    public async Task<List<AzureUpdate>> GetRecentUpdatesAsync(int daysLookback = 7, int maxUpdates = 50)
    {
        try
        {
            var cutoffDate = DateTime.UtcNow.AddDays(-daysLookback);
            
            var query = new QueryDefinition(
                "SELECT * FROM c WHERE c.publishedDate >= @cutoffDate ORDER BY c.publishedDate DESC, c.priority ASC OFFSET 0 LIMIT @maxUpdates")
                .WithParameter("@cutoffDate", cutoffDate)
                .WithParameter("@maxUpdates", maxUpdates);

            var results = new List<AzureUpdate>();
            using var iterator = _updatesContainer.GetItemQueryIterator<AzureUpdateDocument>(query);

            while (iterator.HasMoreResults)
            {
                var response = await iterator.ReadNextAsync();
                foreach (var document in response)
                {
                    results.Add(MapToAzureUpdate(document));
                }
            }

            _logger.LogInformation("Retrieved {Count} Azure updates from Cosmos DB", results.Count);
            return results;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve Azure updates from Cosmos DB");
            return new List<AzureUpdate>();
        }
    }

    /// <summary>
    /// Stores a presentation metadata in Cosmos DB.
    /// </summary>
    /// <param name="presentation">The presentation metadata to store.</param>
    /// <returns>True if successful, false otherwise.</returns>
    public async Task<bool> StorePresentationAsync(PresentationMetadata presentation)
    {
        try
        {
            var document = new PresentationDocument
            {
                Id = presentation.PresentationId,
                Title = presentation.Title,
                AudienceType = presentation.AudienceType.ToString(),
                Description = presentation.Description,
                CreatedDate = presentation.CreatedDate,
                SlideCount = presentation.SlideCount,
                UpdateIds = presentation.UpdateIds,
                TemplateUsed = presentation.TemplateUsed,
                Status = "Generated",
                LastModified = DateTime.UtcNow
            };

            await _presentationsContainer.UpsertItemAsync(document, new PartitionKey(document.AudienceType));
            _logger.LogInformation("Successfully stored presentation: {PresentationId}", presentation.PresentationId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to store presentation: {PresentationId}", presentation.PresentationId);
            return false;
        }
    }

    /// <summary>
    /// Retrieves presentations by audience type.
    /// </summary>
    /// <param name="audienceType">The audience type to filter by.</param>
    /// <param name="maxResults">Maximum number of results to return.</param>
    /// <returns>List of presentation metadata.</returns>
    public async Task<List<PresentationMetadata>> GetPresentationsByAudienceAsync(AudienceType audienceType, int maxResults = 20)
    {
        try
        {
            var query = new QueryDefinition(
                "SELECT * FROM c WHERE c.audienceType = @audienceType ORDER BY c.createdDate DESC OFFSET 0 LIMIT @maxResults")
                .WithParameter("@audienceType", audienceType.ToString())
                .WithParameter("@maxResults", maxResults);

            var results = new List<PresentationMetadata>();
            using var iterator = _presentationsContainer.GetItemQueryIterator<PresentationDocument>(query);

            while (iterator.HasMoreResults)
            {
                var response = await iterator.ReadNextAsync();
                foreach (var document in response)
                {
                    results.Add(MapToPresentationMetadata(document));
                }
            }

            _logger.LogInformation("Retrieved {Count} presentations for audience {Audience}", results.Count, audienceType);
            return results;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve presentations for audience {Audience}", audienceType);
            return new List<PresentationMetadata>();
        }
    }

    /// <summary>
    /// Checks if an Azure update already exists in the database.
    /// </summary>
    /// <param name="updateId">The update ID to check.</param>
    /// <returns>True if the update exists, false otherwise.</returns>
    public async Task<bool> UpdateExistsAsync(string updateId)
    {
        try
        {
            var response = await _updatesContainer.ReadItemAsync<AzureUpdateDocument>(updateId, new PartitionKey(updateId));
            return response.Resource != null;
        }
        catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error checking if update exists: {UpdateId}", updateId);
            return false;
        }
    }

    private static AzureUpdate MapToAzureUpdate(AzureUpdateDocument document)
    {
        return new AzureUpdate
        {
            Id = document.Id,
            Title = document.Title,
            Description = document.Description,
            PublicationDate = document.PublishedDate,
            Link = document.Link,
            Category = Enum.Parse<UpdateCategory>(document.Category),
            Services = document.Services,
            Priority = (UpdatePriority)document.Priority
        };
    }

    private static PresentationMetadata MapToPresentationMetadata(PresentationDocument document)
    {
        return new PresentationMetadata
        {
            PresentationId = document.Id,
            Title = document.Title,
            AudienceType = Enum.Parse<AudienceType>(document.AudienceType),
            Description = document.Description,
            CreatedDate = document.CreatedDate,
            SlideCount = document.SlideCount,
            UpdateIds = document.UpdateIds,
            TemplateUsed = document.TemplateUsed
        };
    }
}

/// <summary>
/// Document model for storing Azure updates in Cosmos DB.
/// </summary>
public class AzureUpdateDocument
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime PublishedDate { get; set; }
    public string Link { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public List<string> Services { get; set; } = new();
    public int Priority { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime LastModified { get; set; }
}

/// <summary>
/// Document model for storing presentation metadata in Cosmos DB.
/// </summary>
public class PresentationDocument
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string AudienceType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedDate { get; set; }
    public int SlideCount { get; set; }
    public List<string> UpdateIds { get; set; } = new();
    public string TemplateUsed { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime LastModified { get; set; }
}