using System.Text.Json.Serialization;

namespace AzureUpdatesGenerator.Models;

public class RssFeedsConfiguration
{
    [JsonPropertyName("feeds")]
    public List<RssFeedDefinition> Feeds { get; set; } = new();

    [JsonPropertyName("globalSettings")]
    public GlobalSettings GlobalSettings { get; set; } = new();

    [JsonPropertyName("categories")]
    public Dictionary<string, CategorySettings> Categories { get; set; } = new();
}

public class RssFeedDefinition
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    [JsonPropertyName("url")]
    public string Url { get; set; } = string.Empty;

    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; } = true;

    [JsonPropertyName("priority")]
    public string Priority { get; set; } = "medium";

    [JsonPropertyName("category")]
    public string Category { get; set; } = string.Empty;

    [JsonPropertyName("updateFrequency")]
    public string UpdateFrequency { get; set; } = "daily";

    [JsonPropertyName("maxItems")]
    public int MaxItems { get; set; } = 10;

    [JsonPropertyName("tags")]
    public List<string> Tags { get; set; } = new();
}

public class GlobalSettings
{
    [JsonPropertyName("userAgent")]
    public string UserAgent { get; set; } = "Azure Updates PowerPoint Generator/1.0";

    [JsonPropertyName("timeout")]
    public int Timeout { get; set; } = 30;

    [JsonPropertyName("retryCount")]
    public int RetryCount { get; set; } = 3;

    [JsonPropertyName("retryDelay")]
    public int RetryDelay { get; set; } = 5;

    [JsonPropertyName("defaultMaxItems")]
    public int DefaultMaxItems { get; set; } = 10;

    [JsonPropertyName("cacheDuration")]
    public int CacheDuration { get; set; } = 3600;

    [JsonPropertyName("enableParallelFetching")]
    public bool EnableParallelFetching { get; set; } = true;

    [JsonPropertyName("filterKeywords")]
    public FilterKeywords FilterKeywords { get; set; } = new();
}

public class FilterKeywords
{
    [JsonPropertyName("include")]
    public List<string> Include { get; set; } = new();

    [JsonPropertyName("exclude")]
    public List<string> Exclude { get; set; } = new();
}

public class CategorySettings
{
    [JsonPropertyName("displayName")]
    public string DisplayName { get; set; } = string.Empty;

    [JsonPropertyName("color")]
    public string Color { get; set; } = "#0078d4";

    [JsonPropertyName("icon")]
    public string Icon { get; set; } = "📄";

    [JsonPropertyName("weight")]
    public int Weight { get; set; } = 50;
}

public class RssFeedResult
{
    public string FeedId { get; set; } = string.Empty;
    public string FeedName { get; set; } = string.Empty;
    public List<AzureUpdate> Updates { get; set; } = new();
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime FetchedAt { get; set; } = DateTime.UtcNow;
    public TimeSpan ProcessingTime { get; set; }
}