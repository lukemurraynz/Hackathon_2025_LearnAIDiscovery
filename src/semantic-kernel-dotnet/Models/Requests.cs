using System.Text.Json.Serialization;

namespace SemanticKernel.ContentDiscovery.Models;

/// <summary>
/// Request for intelligent chat-based content discovery and learning guidance
/// </summary>
public class ChatRequest
{
    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;

    [JsonPropertyName("preferences")]
    public UserPreferences? Preferences { get; set; }
}

/// <summary>
/// User preferences for content discovery and cultural adaptation
/// </summary>
public class UserPreferences
{
    [JsonPropertyName("language")]
    public string Language { get; set; } = "en";

    [JsonPropertyName("culturalContext")]
    public string CulturalContext { get; set; } = "global";

    [JsonPropertyName("accessibilityNeeds")]
    public List<string> AccessibilityNeeds { get; set; } = new();

    [JsonPropertyName("learningStyle")]
    public string LearningStyle { get; set; } = "mixed";

    [JsonPropertyName("experienceLevel")]
    public string ExperienceLevel { get; set; } = "intermediate";

    [JsonPropertyName("contentTypes")]
    public List<string> PreferredContentTypes { get; set; } = new();
}

/// <summary>
/// Response from the chat endpoint with comprehensive knowledge discovery
/// </summary>
public class ChatResponse
{
    public string Response { get; set; } = string.Empty;
    public List<ContentSource> Sources { get; set; } = new();
    public CulturalContextInfo? CulturalContext { get; set; }
    public List<string> AccessibilityNotes { get; set; } = new();
    public MultilingualOptions? MultilingualOptions { get; set; }
}

/// <summary>
/// Information about content sources discovered
/// </summary>
public class ContentSource
{
    public string Type { get; set; } = string.Empty; // "documentation", "video", "tutorial", "community"
    public string Title { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty; // "Microsoft Learn", "YouTube", "GitHub", etc.
    public int RelevanceScore { get; set; }
    public List<string> AccessibilityFeatures { get; set; } = new();
}

/// <summary>
/// Cultural context and adaptation information
/// </summary>
public class CulturalContextInfo
{
    public string Region { get; set; } = string.Empty;
    public List<string> LocalizedExamples { get; set; } = new();
    public List<string> RegionalConsiderations { get; set; } = new();
    public string BusinessContext { get; set; } = string.Empty;
}

/// <summary>
/// Multilingual support and translation options
/// </summary>
public class MultilingualOptions
{
    public List<string> AvailableLanguages { get; set; } = new();
    public Dictionary<string, string> TranslatedSummaries { get; set; } = new();
    public List<string> CulturalAdaptations { get; set; } = new();
}