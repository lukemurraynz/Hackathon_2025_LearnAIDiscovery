using System.Text.Json.Serialization;

namespace SemanticKernel.ContentDiscovery.Models;

public class ContentDiscoveryRequest
{
    [JsonPropertyName("authorName")]
    public string AuthorName { get; set; } = string.Empty;

    [JsonPropertyName("productFilter")]
    public string ProductFilter { get; set; } = "all";

    [JsonPropertyName("language")]
    public string Language { get; set; } = "en";

    [JsonPropertyName("accessibilityNeeds")]
    public List<string> AccessibilityNeeds { get; set; } = new();

    [JsonPropertyName("contentTypes")]
    public List<string> ContentTypes { get; set; } = new();
}

public class LearningJourneyRequest
{
    [JsonPropertyName("topic")]
    public string Topic { get; set; } = string.Empty;

    [JsonPropertyName("currentLevel")]
    public string CurrentLevel { get; set; } = "beginner";

    [JsonPropertyName("targetLevel")]
    public string TargetLevel { get; set; } = "advanced";

    [JsonPropertyName("learningStyle")]
    public string LearningStyle { get; set; } = "mixed";

    [JsonPropertyName("language")]
    public string Language { get; set; } = "en";

    [JsonPropertyName("accessibilityNeeds")]
    public List<string> AccessibilityNeeds { get; set; } = new();

    [JsonPropertyName("timeConstraints")]
    public string TimeConstraints { get; set; } = "flexible";
}

public class ContentQualityRequest
{
    [JsonPropertyName("contentUrl")]
    public string ContentUrl { get; set; } = string.Empty;

    [JsonPropertyName("contentType")]
    public string ContentType { get; set; } = string.Empty;

    [JsonPropertyName("targetAudience")]
    public string TargetAudience { get; set; } = "general";
}

public class MCPSearchRequest
{
    [JsonPropertyName("query")]
    public string Query { get; set; } = string.Empty;

    [JsonPropertyName("maxResults")]
    public int MaxResults { get; set; } = 10;
}

public class MCPFetchRequest
{
    [JsonPropertyName("url")]
    public string Url { get; set; } = string.Empty;
}