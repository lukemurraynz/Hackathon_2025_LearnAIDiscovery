using System.Text.Json.Serialization;

namespace SemanticKernel.ContentDiscovery.Models;

public class LearningJourneyRequest
{
    [JsonPropertyName("topic")]
    public string Topic { get; set; } = string.Empty;

    [JsonPropertyName("currentLevel")]
    public string CurrentLevel { get; set; } = "beginner"; // beginner|intermediate|advanced

    [JsonPropertyName("targetLevel")]
    public string TargetLevel { get; set; } = "advanced";

    [JsonPropertyName("learningStyle")]
    public string LearningStyle { get; set; } = "mixed"; // visual|auditory|kinesthetic|reading|mixed

    [JsonPropertyName("language")]
    public string Language { get; set; } = "en";

    [JsonPropertyName("accessibilityNeeds")]
    public List<string> AccessibilityNeeds { get; set; } = new();

    [JsonPropertyName("timeConstraints")]
    public string TimeConstraints { get; set; } = "Flexible"; // e.g., "6 weeks", "3 months"
}

public class LearningJourneyResponse
{
    [JsonPropertyName("learningJourney")]
    public LearningJourneyPlan LearningJourney { get; set; } = new();

    [JsonPropertyName("sources")]
    public List<ContentSource> Sources { get; set; } = new();
}

public class LearningJourneyPlan
{
    [JsonPropertyName("topic")]
    public string Topic { get; set; } = string.Empty;

    [JsonPropertyName("totalEstimatedTime")]
    public string TotalEstimatedTime { get; set; } = "TBD";

    [JsonPropertyName("phases")]
    public List<LearningPhase> Phases { get; set; } = new();

    [JsonPropertyName("prerequisites")]
    public List<string> Prerequisites { get; set; } = new();

    [JsonPropertyName("nextSteps")]
    public List<string> NextSteps { get; set; } = new();

    [JsonPropertyName("confidenceLevel")]
    public string ConfidenceLevel { get; set; } = "Medium"; // High|Medium|Low
}

public class LearningPhase
{
    [JsonPropertyName("phase")]
    public string Phase { get; set; } = string.Empty; // Foundation|Intermediate|Advanced

    [JsonPropertyName("difficultyRange")]
    public string DifficultyRange { get; set; } = string.Empty; // e.g., 100-150

    [JsonPropertyName("estimatedDuration")]
    public string EstimatedDuration { get; set; } = string.Empty;

    [JsonPropertyName("learningObjectives")]
    public List<string> LearningObjectives { get; set; } = new();

    [JsonPropertyName("contentTypes")]
    public List<string> ContentTypes { get; set; } = new();

    [JsonPropertyName("assessmentMethods")]
    public List<string> AssessmentMethods { get; set; } = new();

    [JsonPropertyName("accessibilityFeatures")]
    public List<string> AccessibilityFeatures { get; set; } = new();
}
