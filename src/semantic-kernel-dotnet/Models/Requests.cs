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

    // Deprecated: tool selection handled by SK function-calling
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

/// <summary>
/// Request to discover content by author with optional product/language/accessibility filters.
/// </summary>
public class ContentDiscoveryRequest
{
    public string AuthorName { get; set; } = string.Empty;
    public string ProductFilter { get; set; } = "all"; // e.g., Azure, M365, Power Platform
    public string Language { get; set; } = "en";
    public List<string> AccessibilityNeeds { get; set; } = new();
}

/// <summary>
/// MVP profile info result
/// </summary>
public class AuthorMvpInfo
{
    public bool? IsMvp { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ProfileUrl { get; set; } = string.Empty;
    public List<ExternalLink> Links { get; set; } = new();
}

/// <summary>
/// External link entry from MVP profile
/// </summary>
public class ExternalLink
{
    public string Platform { get; set; } = string.Empty; // YouTube, Blog, GitHub, Twitter, LinkedIn, Website
    public string Url { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;     // video, blog, code, social
}

/// <summary>
/// Discovery response for author-based lookup
/// </summary>
public class ContentDiscoveryResponse
{
    public AuthorMvpInfo? Mvp { get; set; }
    public List<ContentSource> Sources { get; set; } = new();
}

/// <summary>
/// Request to generate an AI-powered interactive quiz based on learning journey content
/// </summary>
public class QuizGenerationRequest
{
    [JsonPropertyName("topic")]
    public string Topic { get; set; } = string.Empty;

    [JsonPropertyName("phase")]
    public string Phase { get; set; } = string.Empty; // Foundation, Skill Building, Mastery

    [JsonPropertyName("learningObjectives")]
    public string? LearningObjectives { get; set; }

    [JsonPropertyName("difficultyRange")]
    public string? DifficultyRange { get; set; } = "100-150";

    [JsonPropertyName("questionCount")]
    public int? QuestionCount { get; set; } = 5;

    [JsonPropertyName("language")]
    public string? Language { get; set; } = "en";

    [JsonPropertyName("accessibilityNeeds")]
    public string? AccessibilityNeeds { get; set; } = string.Empty;
}

/// <summary>
/// Request to validate quiz answers and provide feedback
/// </summary>
public class QuizValidationRequest
{
    [JsonPropertyName("answersJson")]
    public string AnswersJson { get; set; } = string.Empty;

    [JsonPropertyName("quizJson")]
    public string QuizJson { get; set; } = string.Empty;

    [JsonPropertyName("language")]
    public string? Language { get; set; } = "en";
}

/// <summary>
/// Request for contextual learning hints from the AI companion
/// </summary>
public class ContextualHintRequest
{
    [JsonPropertyName("currentContext")]
    public string CurrentContext { get; set; } = string.Empty;

    [JsonPropertyName("learningStyle")]
    public string? LearningStyle { get; set; } = "mixed";

    [JsonPropertyName("comfortLevel")]
    public string? ComfortLevel { get; set; } = "moderate";

    [JsonPropertyName("timeSpent")]
    public int TimeSpent { get; set; } = 5;

    [JsonPropertyName("accessibilityNeeds")]
    public string? AccessibilityNeeds { get; set; } = "";
}

/// <summary>
/// Request for learning pattern analysis and personalization
/// </summary>
public class LearningPatternRequest
{
    [JsonPropertyName("interactionHistory")]
    public string InteractionHistory { get; set; } = string.Empty;

    [JsonPropertyName("topic")]
    public string? Topic { get; set; } = "general";

    [JsonPropertyName("accessibilityNeeds")]
    public string? AccessibilityNeeds { get; set; } = "";

    [JsonPropertyName("language")]
    public string? Language { get; set; } = "en";
}

/// <summary>
/// Request models for new agentic improvements
/// </summary>

/// <summary>
/// Request for accessibility assessment functionality
/// </summary>
public class AccessibilityAssessmentRequest
{
    [JsonPropertyName("content")]
    public string Content { get; set; } = string.Empty;

    [JsonPropertyName("accessibilityProfile")]
    public string? AccessibilityProfile { get; set; } = "";

    [JsonPropertyName("wcagLevel")]
    public string? WcagLevel { get; set; } = "AA";
}

/// <summary>
/// Request for accessibility tools recommendation
/// </summary>
public class AccessibilityToolsRequest
{
    [JsonPropertyName("accessibilityNeeds")]
    public string? AccessibilityNeeds { get; set; } = "";

    [JsonPropertyName("platform")]
    public string? Platform { get; set; } = "web";

    [JsonPropertyName("learningContext")]
    public string? LearningContext { get; set; } = "general";
}

/// <summary>
/// Request for cognitive load optimization
/// </summary>
public class CognitiveLoadRequest
{
    [JsonPropertyName("content")]
    public string Content { get; set; } = string.Empty;

    [JsonPropertyName("cognitiveProfile")]
    public string? CognitiveProfile { get; set; } = "";

    [JsonPropertyName("complexityTolerance")]
    public int? ComplexityTolerance { get; set; } = 5;
}

/// <summary>
/// Request for cultural context adaptation
/// </summary>
public class CulturalAdaptationRequest
{
    [JsonPropertyName("content")]
    public string Content { get; set; } = string.Empty;

    [JsonPropertyName("targetCulture")]
    public string? TargetCulture { get; set; } = "";

    [JsonPropertyName("userCulture")]
    public string? UserCulture { get; set; } = "";

    [JsonPropertyName("learningContext")]
    public string? LearningContext { get; set; } = "business";
}

/// <summary>
/// Request for technical translation with cultural context
/// </summary>
public class TechnicalTranslationRequest
{
    [JsonPropertyName("content")]
    public string Content { get; set; } = string.Empty;

    [JsonPropertyName("targetLanguage")]
    public string? TargetLanguage { get; set; } = "en";

    [JsonPropertyName("domain")]
    public string? Domain { get; set; } = "microsoft-technologies";

    [JsonPropertyName("preserveTechnicalTerms")]
    public bool? PreserveTechnicalTerms { get; set; } = true;

    [JsonPropertyName("includeCulturalAdaptation")]
    public bool? IncludeCulturalAdaptation { get; set; } = true;
}

/// <summary>
/// Request for cultural bias detection
/// </summary>
public class BiasDetectionRequest
{
    [JsonPropertyName("content")]
    public string Content { get; set; } = string.Empty;

    [JsonPropertyName("culturalPerspectives")]
    public string? CulturalPerspectives { get; set; } = "";

    [JsonPropertyName("sensitivity")]
    public double? Sensitivity { get; set; } = 0.8;
}

/// <summary>
/// Request for cultural learning style adaptation
/// </summary>
public class CulturalLearningStyleRequest
{
    [JsonPropertyName("content")]
    public string Content { get; set; } = string.Empty;

    [JsonPropertyName("culturalBackground")]
    public string? CulturalBackground { get; set; } = "";

    [JsonPropertyName("regionalPreferences")]
    public string? RegionalPreferences { get; set; } = "";

    [JsonPropertyName("educationalContext")]
    public string? EducationalContext { get; set; } = "";

    [JsonPropertyName("professionalContext")]
    public string? ProfessionalContext { get; set; } = "";
}

/// <summary>
/// Request for accessibility analysis of content
/// </summary>
public class AccessibilityAnalysisRequest
{
    [JsonPropertyName("content")]
    public string Content { get; set; } = string.Empty;

    [JsonPropertyName("accessibilityNeeds")]
    public string? AccessibilityNeeds { get; set; } = "";

    [JsonPropertyName("contentType")]
    public string? ContentType { get; set; } = "mixed";

    [JsonPropertyName("targetLevel")]
    public string? TargetLevel { get; set; } = "AA";
}

/// <summary>
/// Request for learning wellness monitoring
/// </summary>
public class WellnessMonitoringRequest
{
    [JsonPropertyName("sessionData")]
    public string? SessionData { get; set; } = "{}";

    [JsonPropertyName("energyLevel")]
    public int EnergyLevel { get; set; } = 7;

    [JsonPropertyName("stressIndicators")]
    public string? StressIndicators { get; set; } = "";

    [JsonPropertyName("environmentFactors")]
    public string? EnvironmentFactors { get; set; } = "";

    [JsonPropertyName("timePreferences")]
    public string? TimePreferences { get; set; } = "";
}

/// <summary>
/// Request for personalized encouragement generation
/// </summary>
public class EncouragementRequest
{
    [JsonPropertyName("emotionalState")]
    public string? EmotionalState { get; set; } = "neutral";

    [JsonPropertyName("recentProgress")]
    public string? RecentProgress { get; set; } = "";

    [JsonPropertyName("personalGoals")]
    public string? PersonalGoals { get; set; } = "";

    [JsonPropertyName("learningStreak")]
    public string? LearningStreak { get; set; } = "";

    [JsonPropertyName("culturalBackground")]
    public string? CulturalBackground { get; set; } = "general";
}

/// <summary>
/// Request for learning environment optimization
/// </summary>
public class EnvironmentOptimizationRequest
{
    [JsonPropertyName("currentEnvironment")]
    public string? CurrentEnvironment { get; set; } = "{}";

    [JsonPropertyName("accessibilityProfile")]
    public string? AccessibilityProfile { get; set; } = "";

    [JsonPropertyName("sessionDuration")]
    public int SessionDuration { get; set; } = 60;

    [JsonPropertyName("energyLevel")]
    public int EnergyLevel { get; set; } = 7;
}