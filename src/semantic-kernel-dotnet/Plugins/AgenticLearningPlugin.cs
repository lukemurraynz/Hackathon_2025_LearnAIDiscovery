using Microsoft.SemanticKernel;
using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SemanticKernel.ContentDiscovery.Plugins;

/// <summary>
/// Simplified Agentic Learning Plugin - Core intelligent learning assistance functionality
/// </summary>
public sealed class AgenticLearningPlugin
{
    private readonly ILogger<AgenticLearningPlugin> _logger;
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public AgenticLearningPlugin(ILogger<AgenticLearningPlugin> logger)
    {
        _logger = logger;
    }

    [KernelFunction("provide_contextual_hint")]
    [Description("Provides intelligent, contextual hints when learners are stuck or confused")]
    public Task<string> ProvideContextualHintAsync(
        [Description("Current learning context and where user is stuck")] string currentContext,
        [Description("User's learning style preference")] string learningStyle = "mixed",
        [Description("Difficulty level user is comfortable with")] string comfortLevel = "moderate",
        [Description("Time spent on current problem (minutes)")] int timeSpent = 5,
        [Description("User's accessibility needs")] string accessibilityNeeds = ""
    )
    {
        try
        {
            _logger.LogInformation("Providing contextual hint for {LearningStyle} learner after {TimeSpent} minutes",
                learningStyle, timeSpent);

            var result = new
            {
                primaryHint = GenerateContextualHint(currentContext, learningStyle, timeSpent),
                encouragement = GenerateEncouragement(timeSpent),
                alternativeApproaches = GetAlternativeApproaches(learningStyle),
                nextSteps = GetNextSteps(timeSpent),
                accessibilitySupport = GetAccessibilitySupport(accessibilityNeeds),
                confidenceBuilder = GenerateConfidenceMessage(comfortLevel)
            };

            return Task.FromResult(JsonSerializer.Serialize(result, _jsonOptions));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to provide contextual hint");
            return Task.FromResult(JsonSerializer.Serialize(new { Error = "Contextual hint generation failed", Success = false }));
        }
    }

    [KernelFunction("analyze_learning_patterns")]
    [Description("Analyzes user learning patterns and provides personalized recommendations")]
    public Task<string> AnalyzeLearningPatternsAsync(
        [Description("User interaction history as JSON")] string interactionHistory,
        [Description("Current learning topic")] string topic,
        [Description("User's accessibility needs")] string accessibilityNeeds = "",
        [Description("Preferred language")] string language = "en"
    )
    {
        try
        {
            _logger.LogInformation("Analyzing learning patterns for topic: {Topic}", topic);

            var analytics = ParseInteractionHistory(interactionHistory);
            var learningStyle = InferLearningStyle(analytics);
            var engagement = ComputeEngagementMetrics(analytics);
            var pace = RecommendPace(engagement, analytics);

            var result = new
            {
                learningStyle,
                engagementLevel = engagement.Level,
                engagementScore = engagement.Score,
                metrics = new
                {
                    engagement.TotalSessions,
                    engagement.TotalMinutes,
                    engagement.AverageSessionMinutes,
                    engagement.ActiveDays,
                    modalityBreakdown = analytics.ModalityCounts,
                    completionRate = engagement.CompletionRate
                },
                recommendedPace = pace,
                adaptiveRecommendations = GenerateAdaptiveRecommendations(topic, accessibilityNeeds),
                personalizedPath = CreatePersonalizedPath(topic, language),
                accessibilityOptimizations = GetAccessibilityOptimizations(accessibilityNeeds),
                nextOptimalAction = DetermineNextAction(interactionHistory, topic)
            };

            return Task.FromResult(JsonSerializer.Serialize(result, _jsonOptions));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to analyze learning patterns");
            return Task.FromResult(JsonSerializer.Serialize(new { Error = "Learning pattern analysis failed", Success = false }));
        }
    }

    [KernelFunction("generate_encouragement")]
    [Description("Generates personalized encouragement based on learner's progress and emotional state")]
    public Task<string> GenerateEncouragementAsync(
        [Description("Current emotional state or mood")] string emotionalState = "neutral",
        [Description("Recent learning progress and achievements")] string recentProgress = "",
        [Description("Personal goals and motivations")] string personalGoals = "",
        [Description("Cultural background for appropriate encouragement style")] string culturalBackground = "general"
    )
    {
        try
        {
            _logger.LogInformation("Generating encouragement for {EmotionalState} state", emotionalState);

            var result = new
            {
                personalizedMessage = CreatePersonalizedEncouragement(emotionalState, recentProgress, personalGoals),
                motivationalQuote = GetMotivationalQuote(emotionalState, culturalBackground),
                achievementRecognition = RecognizeAchievements(recentProgress),
                goalReminder = GenerateGoalReminder(personalGoals),
                nextMilestone = IdentifyNextMilestone(recentProgress),
                encouragementLevel = DetermineEncouragementLevel(emotionalState),
                culturallyAdapted = AdaptForCulture(culturalBackground)
            };

            return Task.FromResult(JsonSerializer.Serialize(result, _jsonOptions));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate encouragement");
            return Task.FromResult(JsonSerializer.Serialize(new { Error = "Encouragement generation failed", Success = false }));
        }
    }

    [KernelFunction("check_learning_wellness")]
    [Description("Monitors learner's wellbeing and suggests breaks, adjustments, or support")]
    public Task<string> CheckLearningWellnessAsync(
        [Description("Current learning session data")] string sessionData,
        [Description("User's energy level (1-10)")] int energyLevel = 7,
        [Description("Stress or frustration indicators")] string stressIndicators = "",
        [Description("Session duration in minutes")] int sessionDuration = 30
    )
    {
        try
        {
            _logger.LogInformation("Checking learning wellness with energy level: {Energy}", energyLevel);

            var result = new
            {
                wellnessScore = CalculateWellnessScore(energyLevel, sessionDuration, stressIndicators),
                breakRecommendation = ShouldTakeBreak(energyLevel, sessionDuration),
                stressLevel = AssessStressLevel(stressIndicators),
                energyManagement = GetEnergyManagementTips(energyLevel),
                sessionOptimization = OptimizeSessionLength(sessionDuration, energyLevel),
                wellnessReminders = GetWellnessReminders(),
                supportSuggestions = GetSupportSuggestions(stressIndicators)
            };

            return Task.FromResult(JsonSerializer.Serialize(result, _jsonOptions));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to check learning wellness");
            return Task.FromResult(JsonSerializer.Serialize(new { Error = "Learning wellness check failed", Success = false }));
        }
    }

    [KernelFunction("optimize_accessibility")]
    [Description("Provides accessibility optimization recommendations")]
    public Task<string> OptimizeAccessibilityAsync(
        [Description("Content to analyze")] string content,
        [Description("User's accessibility needs")] string accessibilityNeeds = "",
        [Description("Content type")] string contentType = "mixed"
    )
    {
        try
        {
            _logger.LogInformation("Optimizing accessibility for {ContentType} content", contentType);

            var result = new
            {
                accessibilityScore = CalculateAccessibilityScore(content, accessibilityNeeds),
                recommendations = GenerateAccessibilityRecommendations(accessibilityNeeds, contentType),
                alternativeFormats = SuggestAlternativeFormats(content, accessibilityNeeds),
                assistiveTechnologySupport = GetAssistiveTechnologySupport(accessibilityNeeds),
                environmentOptimization = OptimizeEnvironmentForAccessibility(accessibilityNeeds),
                inclusiveDesignSuggestions = GetInclusiveDesignSuggestions(contentType),
                wcagCompliance = CheckWCAGCompliance(content)
            };

            return Task.FromResult(JsonSerializer.Serialize(result, _jsonOptions));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to optimize accessibility");
            return Task.FromResult(JsonSerializer.Serialize(new { Error = "Accessibility optimization failed", Success = false }));
        }
    }

    #region Private Helper Methods

    private static string GenerateContextualHint(string currentContext, string learningStyle, int timeSpent)
    {
        return timeSpent switch
        {
            <= 5 => "Take a moment to read through the material carefully. Sometimes a fresh perspective helps.",
            <= 15 => "Consider breaking this down into smaller steps. What's the first thing you need to identify?",
            <= 30 => "Let's try a different approach. Here's a strategy that might help you move forward.",
            _ => "You've shown great persistence. Sometimes it helps to take a short break and return with fresh eyes."
        };
    }

    private static string GenerateEncouragement(int timeSpent)
    {
        return timeSpent switch
        {
            <= 5 => "You're just getting started - take your time to understand the problem fully.",
            <= 15 => "Good persistence! Spending time thinking through problems is how real learning happens.",
            <= 30 => "Your dedication is admirable. Sometimes the best insights come after working through challenges.",
            _ => "You've shown remarkable persistence. Remember, every expert was once a beginner."
        };
    }

    private static string[] GetAlternativeApproaches(string learningStyle)
    {
        return learningStyle.ToLower() switch
        {
            "visual" => new[] { "Draw a diagram", "Use mind mapping", "Create visual representations" },
            "auditory" => new[] { "Explain out loud", "Listen to explanations", "Discuss with others" },
            "kinesthetic" => new[] { "Try hands-on practice", "Use physical objects", "Move while thinking" },
            _ => new[] { "Try multiple approaches", "Break into smaller steps", "Use analogies" }
        };
    }

    private static string[] GetNextSteps(int timeSpent)
    {
        return timeSpent < 15
            ? new[] { "Continue with current approach", "Look for patterns", "Review examples" }
            : new[] { "Try a different strategy", "Take a short break", "Ask for help" };
    }

    private static object GetAccessibilitySupport(string accessibilityNeeds)
    {
        return new
        {
            visualSupport = accessibilityNeeds.Contains("visual") ? "High contrast mode available" : "",
            auditorySupport = accessibilityNeeds.Contains("hearing") ? "Text-to-speech available" : "",
            motorSupport = accessibilityNeeds.Contains("motor") ? "Voice commands available" : "",
            cognitiveSupport = accessibilityNeeds.Contains("cognitive") ? "Simplified interface available" : ""
        };
    }

    private static string GenerateConfidenceMessage(string comfortLevel)
    {
        return comfortLevel.ToLower() switch
        {
            "beginner" => "Every expert started exactly where you are now. You're building important skills!",
            "intermediate" => "You have solid foundations to build on. This challenge will strengthen your understanding.",
            "advanced" => "Your expertise gives you the tools to work through this. Trust your knowledge!",
            _ => "Learning requires patience with yourself. You're developing valuable problem-solving skills."
        };
    }

    private static string DetermineLearningStyle(string interactionHistory)
    {
        // Simple analysis based on interaction patterns
        return "mixed"; // Would analyze actual patterns in production
    }

    private static string CalculateEngagementLevel(string interactionHistory)
    {
        return "high"; // Would calculate based on actual interaction data
    }

    private static string RecommendLearningPace(string interactionHistory)
    {
        return "moderate - 30-45 minute sessions with 10 minute breaks";
    }

    private static string[] GenerateAdaptiveRecommendations(string topic, string accessibilityNeeds)
    {
        var recommendations = new List<string>
        {
            "Use spaced repetition for key concepts",
            "Apply knowledge through practical exercises",
            "Connect new learning to previous experiences"
        };

        if (!string.IsNullOrEmpty(accessibilityNeeds))
        {
            recommendations.Add($"Optimize for {accessibilityNeeds} accessibility needs");
        }

        return recommendations.ToArray();
    }

    private static object CreatePersonalizedPath(string topic, string language)
    {
        return new
        {
            topic,
            language,
            recommendedSequence = new[] { "Foundations", "Core Concepts", "Practical Application", "Advanced Topics" },
            estimatedDuration = "4-6 weeks",
            checkpoints = new[] { "Week 1: Basics", "Week 2: Application", "Week 3: Integration", "Week 4: Mastery" }
        };
    }

    private static string[] GetAccessibilityOptimizations(string accessibilityNeeds)
    {
        var optimizations = new List<string>();

        if (accessibilityNeeds.Contains("visual"))
            optimizations.Add("High contrast themes and scalable text");
        if (accessibilityNeeds.Contains("hearing"))
            optimizations.Add("Visual captions and transcripts");
        if (accessibilityNeeds.Contains("motor"))
            optimizations.Add("Voice navigation and extended timeouts");
        if (accessibilityNeeds.Contains("cognitive"))
            optimizations.Add("Simplified language and clear structure");

        return optimizations.Count > 0 ? optimizations.ToArray() : new[] { "Standard accessibility features" };
    }

    private static string DetermineNextAction(string interactionHistory, string topic)
    {
        return "Continue with hands-on practice to reinforce current concepts";
    }

    // Additional helper methods for other functions...
    private static string CreatePersonalizedEncouragement(string emotionalState, string recentProgress, string personalGoals)
    {
        return emotionalState.ToLower() switch
        {
            "frustrated" => "I understand this is challenging. Your persistence shows real dedication to learning!",
            "confused" => "Confusion is a natural part of learning. Let's break this down into smaller, manageable pieces.",
            "excited" => "Your enthusiasm is wonderful! Channel this energy into focused exploration.",
            "tired" => "You've been working hard. Remember that rest is an important part of the learning process.",
            _ => "You're making great progress on your learning journey. Keep up the excellent work!"
        };
    }

    private static string GetMotivationalQuote(string emotionalState, string culturalBackground)
    {
        return "\"The expert in anything was once a beginner.\" - Helen Hayes";
    }

    private static string RecognizeAchievements(string recentProgress)
    {
        return string.IsNullOrEmpty(recentProgress)
            ? "Your commitment to continuous learning is an achievement worth celebrating!"
            : $"Great work on your recent progress: {recentProgress}";
    }

    private static string GenerateGoalReminder(string personalGoals)
    {
        return string.IsNullOrEmpty(personalGoals)
            ? "Remember to set specific learning goals to track your progress."
            : $"Keep working toward your goal: {personalGoals}";
    }

    private static string IdentifyNextMilestone(string recentProgress)
    {
        return "Your next milestone: Complete the current module and apply the concepts in practice.";
    }

    private static string DetermineEncouragementLevel(string emotionalState)
    {
        return emotionalState.ToLower() switch
        {
            "frustrated" => "high",
            "confused" => "moderate",
            "excited" => "supportive",
            _ => "moderate"
        };
    }

    private static object AdaptForCulture(string culturalBackground)
    {
        return new
        {
            culturalContext = culturalBackground,
            adaptedMessage = "Learning approaches that respect your cultural background and preferences"
        };
    }

    private static int CalculateWellnessScore(int energyLevel, int sessionDuration, string stressIndicators)
    {
        var score = energyLevel * 10; // Base score from energy
        if (sessionDuration > 60) score -= 20; // Penalty for long sessions
        if (!string.IsNullOrEmpty(stressIndicators)) score -= 15; // Penalty for stress
        return Math.Max(0, Math.Min(100, score));
    }

    private static bool ShouldTakeBreak(int energyLevel, int sessionDuration)
    {
        return energyLevel < 5 || sessionDuration > 45;
    }

    private static string AssessStressLevel(string stressIndicators)
    {
        return string.IsNullOrEmpty(stressIndicators) ? "low" : "moderate";
    }

    private static string[] GetEnergyManagementTips(int energyLevel)
    {
        return energyLevel < 5
            ? new[] { "Take a 10-minute break", "Get some fresh air", "Have a healthy snack" }
            : new[] { "Maintain current pace", "Stay hydrated", "Keep up the good work" };
    }

    private static object OptimizeSessionLength(int sessionDuration, int energyLevel)
    {
        return new
        {
            currentSession = sessionDuration,
            recommendedLength = energyLevel > 7 ? 45 : 30,
            suggestion = energyLevel > 7 ? "You can continue for a bit longer" : "Consider wrapping up soon"
        };
    }

    private static string[] GetWellnessReminders()
    {
        return new[]
        {
            "Stay hydrated throughout your learning session",
            "Take regular breaks to maintain focus",
            "Practice good posture to avoid strain",
            "Celebrate small wins along the way"
        };
    }

    private static string[] GetSupportSuggestions(string stressIndicators)
    {
        return string.IsNullOrEmpty(stressIndicators)
            ? new[] { "Join study groups for peer support", "Use help resources when needed" }
            : new[] { "Take a longer break", "Try relaxation techniques", "Consider asking for help" };
    }

    private static int CalculateAccessibilityScore(string content, string accessibilityNeeds)
    {
        // Simple scoring - would be more sophisticated in production
        return 75; // Placeholder score
    }

    private static string[] GenerateAccessibilityRecommendations(string accessibilityNeeds, string contentType)
    {
        var recommendations = new List<string>
        {
            "Ensure keyboard navigation support",
            "Add appropriate alt text for images",
            "Use sufficient color contrast"
        };

        if (accessibilityNeeds.Contains("visual"))
            recommendations.Add("Implement high contrast themes");
        if (accessibilityNeeds.Contains("hearing"))
            recommendations.Add("Provide captions and transcripts");

        return recommendations.ToArray();
    }

    private static string[] SuggestAlternativeFormats(string content, string accessibilityNeeds)
    {
        return new[]
        {
            "Audio narration available",
            "Large print version available",
            "Simplified text version available",
            "Interactive format available"
        };
    }

    private static object GetAssistiveTechnologySupport(string accessibilityNeeds)
    {
        return new
        {
            screenReader = "Full ARIA support with semantic markup",
            voiceControl = "Voice command recognition available",
            keyboardNavigation = "Complete keyboard accessibility",
            magnification = "Zoom and high contrast support"
        };
    }

    private static object OptimizeEnvironmentForAccessibility(string accessibilityNeeds)
    {
        return new
        {
            lighting = "Adjustable brightness and contrast",
            sound = "Customizable audio levels and alerts",
            interaction = "Multiple input methods available",
            layout = "Simplified and consistent interface"
        };
    }

    private static string[] GetInclusiveDesignSuggestions(string contentType)
    {
        return new[]
        {
            "Use clear, simple language",
            "Provide multiple ways to access information",
            "Design for diverse abilities and needs",
            "Test with real users including those with disabilities"
        };
    }

    private static object CheckWCAGCompliance(string content)
    {
        return new
        {
            level = "AA",
            compliance = "Good",
            areas = new[]
            {
                "Perceivable: Good",
                "Operable: Good",
                "Understandable: Needs improvement",
                "Robust: Good"
            }
        };
    }

    // ---------------- Real Analytics Enhancements -----------------
    private sealed record InteractionEvent(
        DateTime Timestamp,
        string? Type,
        string? Modality,
        double? DurationMinutes,
        bool? Completed,
        string? Style);

    private sealed class InteractionAnalytics
    {
        public List<InteractionEvent> Events { get; } = new();
        public Dictionary<string, int> ModalityCounts { get; } = new(StringComparer.OrdinalIgnoreCase);
    }

    private static InteractionAnalytics ParseInteractionHistory(string json)
    {
        var analytics = new InteractionAnalytics();
        if (string.IsNullOrWhiteSpace(json)) return analytics;
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var e in doc.RootElement.EnumerateArray())
                {
                    DateTime ts = DateTime.UtcNow;
                    if (e.TryGetProperty("timestamp", out var tsProp) && tsProp.ValueKind is JsonValueKind.String && DateTime.TryParse(tsProp.GetString(), out var parsed))
                        ts = parsed;
                    string? type = e.TryGetProperty("type", out var tProp) ? tProp.GetString() : null;
                    string? modality = e.TryGetProperty("modality", out var mProp) ? mProp.GetString() : null;
                    double? duration = e.TryGetProperty("durationMinutes", out var dProp) && dProp.TryGetDouble(out var dVal) ? dVal : null;
                    bool? completed = e.TryGetProperty("completed", out var cProp) && cProp.ValueKind is JsonValueKind.True or JsonValueKind.False ? cProp.GetBoolean() : null;
                    string? style = e.TryGetProperty("style", out var sProp) ? sProp.GetString() : null;
                    var ie = new InteractionEvent(ts, type, modality, duration, completed, style);
                    analytics.Events.Add(ie);
                    if (!string.IsNullOrWhiteSpace(modality))
                    {
                        analytics.ModalityCounts[modality] = analytics.ModalityCounts.TryGetValue(modality, out var count) ? count + 1 : 1;
                    }
                }
            }
        }
        catch
        {
            // Swallow parse errors, return whatever collected (empty on failure)
        }
        return analytics;
    }

    private sealed class EngagementSummary
    {
        public string Level { get; set; } = "low";
        public double Score { get; set; }
        public int TotalSessions { get; set; }
        public double TotalMinutes { get; set; }
        public double AverageSessionMinutes { get; set; }
        public int ActiveDays { get; set; }
        public double CompletionRate { get; set; }
    }

    private static EngagementSummary ComputeEngagementMetrics(InteractionAnalytics analytics)
    {
        var summary = new EngagementSummary();
        if (analytics.Events.Count == 0) return summary;
        summary.TotalSessions = analytics.Events.Count;
        summary.TotalMinutes = analytics.Events.Sum(e => e.DurationMinutes ?? 0);
        summary.AverageSessionMinutes = summary.TotalMinutes / summary.TotalSessions;
        summary.ActiveDays = analytics.Events.Select(e => e.Timestamp.Date).Distinct().Count();
        var completed = analytics.Events.Count(e => e.Completed == true);
        summary.CompletionRate = summary.TotalSessions == 0 ? 0 : (double)completed / summary.TotalSessions;

        // Simple scoring formula
        summary.Score = Math.Min(100,
            (summary.TotalMinutes * 0.5) +
            (summary.AverageSessionMinutes * 1.2) +
            (summary.ActiveDays * 5) +
            (summary.CompletionRate * 30));

        summary.Level = summary.Score switch
        {
            >= 75 => "high",
            >= 40 => "moderate",
            _ => "low"
        };
        return summary;
    }

    private static string InferLearningStyle(InteractionAnalytics analytics)
    {
        if (analytics.ModalityCounts.Count == 0) return "mixed";
        var top = analytics.ModalityCounts
            .OrderByDescending(kv => kv.Value)
            .First().Key.ToLowerInvariant();
        return top switch
        {
            "video" => "auditory",
            "hands_on" or "lab" => "kinesthetic",
            "reading" or "article" => "reading",
            _ => "mixed"
        };
    }

    private static string RecommendPace(EngagementSummary engagement, InteractionAnalytics analytics)
    {
        if (engagement.TotalSessions == 0) return "Start with 25-30 minute focused sessions and short breaks.";
        var avg = engagement.AverageSessionMinutes;
        if (avg < 20) return "Increase session length to 30-40 minutes to deepen focus, with 5-7 minute breaks.";
        if (avg <= 50) return "Maintain 30-45 minute sessions with 8-10 minute breaks (current pace is healthy).";
        return "Consider shortening sessions to ~45 minutes to avoid cognitive fatigue and maintain retention.";
    }


    #endregion
}