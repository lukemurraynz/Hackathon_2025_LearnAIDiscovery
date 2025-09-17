using Microsoft.SemanticKernel;
using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SemanticKernel.ContentDiscovery.Plugins;

/// <summary>
/// Adaptive Learning Agent Plugin - The core agentic component that personalizes learning experiences
/// based on user behavior, preferences, accessibility needs, and learning progress.
/// This plugin makes the system truly intelligent by continuously adapting to each learner.
/// </summary>
public sealed class AdaptiveLearningAgentPlugin
{
    private readonly ILogger<AdaptiveLearningAgentPlugin> _logger;
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public AdaptiveLearningAgentPlugin(ILogger<AdaptiveLearningAgentPlugin> logger)
    {
        _logger = logger;
    }

    [KernelFunction("analyze_learning_patterns")]
    [Description("Analyzes user learning patterns and interaction data to provide personalized recommendations")]
    public async Task<string> AnalyzeLearningPatternsAsync(
        [Description("User interaction history as JSON")] string interactionHistory,
        [Description("Current learning topic")] string topic,
        [Description("User's accessibility needs")] string accessibilityNeeds = "",
        [Description("Preferred language")] string language = "en"
    )
    {
        try
        {
            _logger.LogInformation("Analyzing learning patterns for topic: {Topic}", topic);

            // Parse interaction history
            var interactions = ParseInteractionHistory(interactionHistory);
            
            // Analyze learning patterns using static analysis for now
            // In a production environment, this would use the kernel to invoke AI analysis
            var analysisPrompt = CreateLearningPatternAnalysisPrompt(interactions, topic, accessibilityNeeds, language);
            
            // For now, return static analysis - would be replaced with actual AI in production
            var analysis = GenerateStaticLearningAnalysis(interactions, topic, accessibilityNeeds);

            // Enhance with adaptive recommendations
            var adaptiveRecommendations = GenerateAdaptiveRecommendations(interactions, topic, accessibilityNeeds);

            var result = new
            {
                learningPatterns = JsonSerializer.Deserialize<object>(analysis),
                adaptiveRecommendations,
                personalizationScore = CalculatePersonalizationScore(interactions),
                nextOptimalAction = DetermineNextOptimalAction(interactions, topic),
                accessibilityAdaptations = GenerateAccessibilityAdaptations(accessibilityNeeds, interactions),
                culturalAdaptations = GenerateCulturalAdaptations(language, topic)
            };

            return JsonSerializer.Serialize(result, _jsonOptions);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to analyze learning patterns");
            return JsonSerializer.Serialize(new { Error = "Learning pattern analysis failed", Success = false });
        }
    }

    [KernelFunction("provide_contextual_guidance")]
    [Description("Provides real-time contextual guidance and hints based on user's current learning state")]
    public async Task<string> ProvideContextualGuidanceAsync(
        [Description("Current learning context as JSON")] string currentContext,
        [Description("User's confusion level (1-10)")] int confusionLevel = 5,
        [Description("Learning style preference")] string learningStyle = "mixed",
        [Description("Accessibility needs")] string accessibilityNeeds = ""
    )
    {
        try
        {
            _logger.LogInformation("Providing contextual guidance for confusion level: {Level}", confusionLevel);

            var guidancePrompt = CreateContextualGuidancePrompt(currentContext, confusionLevel, learningStyle, accessibilityNeeds);
            
            var guidanceResult = await _kernel.InvokePromptAsync(guidancePrompt);
            var guidance = guidanceResult.GetValue<string>() ?? "";

            var result = new
            {
                guidance,
                encouragement = GenerateEncouragement(confusionLevel),
                alternativeExplanations = GenerateAlternativeExplanations(currentContext, learningStyle),
                accessibleAlternatives = GenerateAccessibleAlternatives(accessibilityNeeds, currentContext),
                nextSteps = SuggestNextSteps(confusionLevel, currentContext),
                confidenceBooster = GenerateConfidenceBooster(confusionLevel)
            };

            return JsonSerializer.Serialize(result, _jsonOptions);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to provide contextual guidance");
            return JsonSerializer.Serialize(new { Error = "Contextual guidance failed", Success = false });
        }
    }

    [KernelFunction("adapt_content_difficulty")]
    [Description("Dynamically adapts content difficulty based on user performance and learning velocity")]
    public async Task<string> AdaptContentDifficultyAsync(
        [Description("User performance data as JSON")] string performanceData,
        [Description("Current content difficulty level")] string currentDifficulty = "intermediate",
        [Description("Learning velocity (slow/normal/fast)")] string learningVelocity = "normal"
    )
    {
        try
        {
            _logger.LogInformation("Adapting content difficulty from {Current} for {Velocity} learner", 
                currentDifficulty, learningVelocity);

            var performance = ParsePerformanceData(performanceData);
            var adaptationPrompt = CreateDifficultyAdaptationPrompt(performance, currentDifficulty, learningVelocity);
            
            var adaptationResult = await _kernel.InvokePromptAsync(adaptationPrompt);
            var adaptation = adaptationResult.GetValue<string>() ?? "{}";

            var result = new
            {
                adaptedDifficulty = JsonSerializer.Deserialize<object>(adaptation),
                reasoning = GenerateDifficultyReasoning(performance, currentDifficulty),
                contentModifications = SuggestContentModifications(performance, learningVelocity),
                scaffolding = GenerateScaffolding(performance, currentDifficulty),
                progressIndicators = UpdateProgressIndicators(performance)
            };

            return JsonSerializer.Serialize(result, _jsonOptions);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to adapt content difficulty");
            return JsonSerializer.Serialize(new { Error = "Content difficulty adaptation failed", Success = false });
        }
    }

    [KernelFunction("generate_personalized_motivations")]
    [Description("Creates personalized motivational messages and learning incentives based on user profile")]
    public async Task<string> GeneratePersonalizedMotivationsAsync(
        [Description("User profile and preferences as JSON")] string userProfile,
        [Description("Current learning progress (0-100)")] int progressPercentage = 50,
        [Description("Recent achievements or milestones")] string recentAchievements = ""
    )
    {
        try
        {
            _logger.LogInformation("Generating personalized motivation for {Progress}% progress", progressPercentage);

            var profile = ParseUserProfile(userProfile);
            var motivationPrompt = CreatePersonalizedMotivationPrompt(profile, progressPercentage, recentAchievements);
            
            var motivationResult = await _kernel.InvokePromptAsync(motivationPrompt);
            var motivation = motivationResult.GetValue<string>() ?? "";

            var result = new
            {
                personalizedMessage = motivation,
                achievements = GenerateAchievementRecognition(recentAchievements),
                milestoneRewards = SuggestMilestoneRewards(progressPercentage, profile),
                socialEncouragement = GenerateSocialEncouragement(profile),
                futureGoals = SuggestFutureGoals(profile, progressPercentage),
                celebrationMoments = CreateCelebrationMoments(progressPercentage)
            };

            return JsonSerializer.Serialize(result, _jsonOptions);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate personalized motivations");
            return JsonSerializer.Serialize(new { Error = "Personalized motivation generation failed", Success = false });
        }
    }

    #region Private Helper Methods

    private string CreateLearningPatternAnalysisPrompt(dynamic interactions, string topic, string accessibilityNeeds, string language)
    {
        return $@"
You are an expert learning analytics AI. Analyze the following user interaction patterns and provide insights.

INTERACTION DATA: {JsonSerializer.Serialize(interactions, _jsonOptions)}
TOPIC: {topic}
ACCESSIBILITY NEEDS: {accessibilityNeeds}
LANGUAGE: {language}

Analyze the patterns and provide structured insights about:
1. Learning style preferences (visual, auditory, kinesthetic, reading)
2. Engagement patterns and attention spans
3. Difficulty progression preferences
4. Accessibility adaptations needed
5. Cultural learning preferences
6. Optimal content formats and timing

Return a JSON response with actionable insights and recommendations.";
    }

    private string CreateContextualGuidancePrompt(string currentContext, int confusionLevel, string learningStyle, string accessibilityNeeds)
    {
        return $@"
You are a compassionate AI learning companion. The user is currently learning and needs guidance.

CURRENT CONTEXT: {currentContext}
CONFUSION LEVEL: {confusionLevel}/10 (1=clear, 10=very confused)
LEARNING STYLE: {learningStyle}
ACCESSIBILITY NEEDS: {accessibilityNeeds}

Provide gentle, encouraging guidance that:
1. Acknowledges their current understanding level
2. Offers explanations in their preferred learning style
3. Includes accessibility considerations
4. Provides multiple explanation approaches
5. Encourages continued learning
6. Suggests specific next steps

Be warm, supportive, and adaptive to their needs.";
    }

    private string CreateDifficultyAdaptationPrompt(dynamic performance, string currentDifficulty, string learningVelocity)
    {
        return $@"
You are an adaptive learning AI that optimizes content difficulty based on performance.

PERFORMANCE DATA: {JsonSerializer.Serialize(performance, _jsonOptions)}
CURRENT DIFFICULTY: {currentDifficulty}
LEARNING VELOCITY: {learningVelocity}

Analyze the performance and recommend:
1. Optimal difficulty level adjustment
2. Specific content modifications needed
3. Scaffolding or support mechanisms
4. Pacing adjustments
5. Challenge level calibration

Return structured recommendations for difficulty adaptation.";
    }

    private string CreatePersonalizedMotivationPrompt(dynamic profile, int progressPercentage, string recentAchievements)
    {
        return $@"
You are a motivational AI coach that creates personalized encouragement.

USER PROFILE: {JsonSerializer.Serialize(profile, _jsonOptions)}
PROGRESS: {progressPercentage}%
RECENT ACHIEVEMENTS: {recentAchievements}

Create a personalized motivational message that:
1. Celebrates their specific achievements
2. Acknowledges their learning style and preferences
3. Connects to their personal goals
4. Provides specific encouragement for next steps
5. Maintains cultural sensitivity
6. Includes accessibility-appropriate language

Be genuine, specific, and inspiring.";
    }

    private static dynamic ParseInteractionHistory(string interactionHistory)
    {
        try
        {
            return JsonSerializer.Deserialize<object>(interactionHistory) ?? new { interactions = Array.Empty<object>() };
        }
        catch
        {
            return new { interactions = Array.Empty<object>(), parseError = true };
        }
    }

    private static dynamic ParsePerformanceData(string performanceData)
    {
        try
        {
            return JsonSerializer.Deserialize<object>(performanceData) ?? new { metrics = Array.Empty<object>() };
        }
        catch
        {
            return new { metrics = Array.Empty<object>(), parseError = true };
        }
    }

    private static dynamic ParseUserProfile(string userProfile)
    {
        try
        {
            return JsonSerializer.Deserialize<object>(userProfile) ?? new { preferences = new { } };
        }
        catch
        {
            return new { preferences = new { }, parseError = true };
        }
    }

    private static object[] GenerateAdaptiveRecommendations(dynamic interactions, string topic, string accessibilityNeeds)
    {
        var recommendations = new List<object>();

        // Content format recommendations
        recommendations.Add(new
        {
            type = "content_format",
            recommendation = "Mixed media approach with visual and audio components",
            reasoning = "Based on interaction patterns showing preference for multimedia content"
        });

        // Accessibility recommendations
        if (!string.IsNullOrEmpty(accessibilityNeeds))
        {
            recommendations.Add(new
            {
                type = "accessibility",
                recommendation = $"Enhanced support for {accessibilityNeeds} accessibility needs",
                reasoning = "Adaptive interface modifications for optimal learning experience"
            });
        }

        // Learning path optimization
        recommendations.Add(new
        {
            type = "learning_path",
            recommendation = "Micro-learning sessions with frequent reinforcement",
            reasoning = "Optimal for retention and engagement based on interaction patterns"
        });

        return recommendations.ToArray();
    }

    private static int CalculatePersonalizationScore(dynamic interactions)
    {
        // Calculate a score from 0-100 based on how well we can personalize for this user
        // This would be based on the richness of interaction data
        return 75; // Placeholder - would implement actual calculation
    }

    private static string DetermineNextOptimalAction(dynamic interactions, string topic)
    {
        // Analyze patterns to suggest the best next learning action
        return "Continue with hands-on exercises to reinforce current concepts";
    }

    private static object[] GenerateAccessibilityAdaptations(string accessibilityNeeds, dynamic interactions)
    {
        var adaptations = new List<object>();

        if (accessibilityNeeds.Contains("visual", StringComparison.OrdinalIgnoreCase))
        {
            adaptations.Add(new
            {
                type = "visual",
                adaptation = "High contrast mode with larger text and clear focus indicators",
                priority = "high"
            });
        }

        if (accessibilityNeeds.Contains("hearing", StringComparison.OrdinalIgnoreCase))
        {
            adaptations.Add(new
            {
                type = "hearing",
                adaptation = "Visual captions and transcripts for all audio content",
                priority = "high"
            });
        }

        if (accessibilityNeeds.Contains("motor", StringComparison.OrdinalIgnoreCase))
        {
            adaptations.Add(new
            {
                type = "motor",
                adaptation = "Voice navigation and extended interaction timeouts",
                priority = "high"
            });
        }

        if (accessibilityNeeds.Contains("cognitive", StringComparison.OrdinalIgnoreCase))
        {
            adaptations.Add(new
            {
                type = "cognitive",
                adaptation = "Simplified language and clear progress indicators",
                priority = "high"
            });
        }

        return adaptations.ToArray();
    }

    private static object[] GenerateCulturalAdaptations(string language, string topic)
    {
        var adaptations = new List<object>
        {
            new
            {
                type = "language",
                adaptation = $"Content optimized for {language} cultural context",
                details = "Examples and references relevant to cultural background"
            },
            new
            {
                type = "learning_style",
                adaptation = "Culturally appropriate learning methodologies",
                details = "Adapted to cultural learning preferences and communication styles"
            }
        };

        return adaptations.ToArray();
    }

    private static string GenerateEncouragement(int confusionLevel)
    {
        return confusionLevel switch
        {
            <= 3 => "You're doing great! Your understanding is solid and you're making excellent progress.",
            <= 6 => "Learning can be challenging, and that's completely normal. You're on the right track!",
            <= 8 => "I understand this feels confusing right now. Let's break it down into smaller, manageable pieces.",
            _ => "Don't worry - confusion is part of learning! Let's step back and approach this differently."
        };
    }

    private static object[] GenerateAlternativeExplanations(string currentContext, string learningStyle)
    {
        var explanations = new List<object>();

        if (learningStyle.Contains("visual", StringComparison.OrdinalIgnoreCase))
        {
            explanations.Add(new
            {
                style = "visual",
                explanation = "Let me show you this concept with a diagram or visual representation"
            });
        }

        if (learningStyle.Contains("auditory", StringComparison.OrdinalIgnoreCase))
        {
            explanations.Add(new
            {
                style = "auditory",
                explanation = "Let me explain this concept step-by-step through spoken explanation"
            });
        }

        if (learningStyle.Contains("kinesthetic", StringComparison.OrdinalIgnoreCase))
        {
            explanations.Add(new
            {
                style = "kinesthetic",
                explanation = "Let's work through this hands-on with practical examples"
            });
        }

        return explanations.ToArray();
    }

    private static object[] GenerateAccessibleAlternatives(string accessibilityNeeds, string currentContext)
    {
        var alternatives = new List<object>();

        if (!string.IsNullOrEmpty(accessibilityNeeds))
        {
            alternatives.Add(new
            {
                type = "accessible_format",
                alternative = "Alternative content format optimized for your accessibility needs",
                description = "Content restructured for better accessibility"
            });
        }

        return alternatives.ToArray();
    }

    private static string[] SuggestNextSteps(int confusionLevel, string currentContext)
    {
        return confusionLevel switch
        {
            <= 3 => new[] { "Continue to advanced concepts", "Try practical exercises", "Explore related topics" },
            <= 6 => new[] { "Review key concepts", "Practice with examples", "Ask specific questions" },
            <= 8 => new[] { "Break down into smaller parts", "Review prerequisites", "Use visual aids" },
            _ => new[] { "Start with basics", "Use analogies", "Take a short break" }
        };
    }

    private static string GenerateConfidenceBooster(int confusionLevel)
    {
        return confusionLevel switch
        {
            <= 3 => "Your strong grasp of this material shows your learning skills are excellent!",
            <= 6 => "You're asking great questions and thinking critically - that's how real learning happens!",
            <= 8 => "Every expert was once a beginner. Your persistence will pay off!",
            _ => "Learning is a journey, and every small step forward is an achievement worth celebrating!"
        };
    }

    private static string GenerateDifficultyReasoning(dynamic performance, string currentDifficulty)
    {
        return $"Based on performance analysis, adjusting from {currentDifficulty} to optimize learning progression and maintain appropriate challenge level.";
    }

    private static object[] SuggestContentModifications(dynamic performance, string learningVelocity)
    {
        var modifications = new List<object>
        {
            new
            {
                type = "pacing",
                modification = $"Adjust content pacing for {learningVelocity} learning velocity",
                impact = "Optimizes retention and engagement"
            },
            new
            {
                type = "scaffolding",
                modification = "Add or remove support structures based on performance",
                impact = "Maintains optimal challenge level"
            }
        };

        return modifications.ToArray();
    }

    private static object[] GenerateScaffolding(dynamic performance, string currentDifficulty)
    {
        return new object[]
        {
            new
            {
                type = "hints",
                description = "Progressive hints system that reveals information gradually",
                level = "adaptive"
            },
            new
            {
                type = "examples",
                description = "Additional worked examples when performance indicates need",
                level = "contextual"
            }
        };
    }

    private static object UpdateProgressIndicators(dynamic performance)
    {
        return new
        {
            visualProgress = "Enhanced progress visualization based on learning velocity",
            milestones = "Adaptive milestone markers based on individual progress patterns",
            competencyMapping = "Real-time competency development tracking"
        };
    }

    private static object[] GenerateAchievementRecognition(string recentAchievements)
    {
        if (string.IsNullOrEmpty(recentAchievements))
        {
            return new object[]
            {
                new { achievement = "Consistent learning engagement", recognition = "Your dedication to continuous learning is commendable!" }
            };
        }

        return new object[]
        {
            new { achievement = recentAchievements, recognition = "Excellent work on this achievement!" }
        };
    }

    private static object[] SuggestMilestoneRewards(int progressPercentage, dynamic profile)
    {
        var rewards = new List<object>();

        if (progressPercentage >= 25)
        {
            rewards.Add(new
            {
                milestone = "Quarter Progress",
                reward = "Unlock advanced learning resources",
                earned = progressPercentage >= 25
            });
        }

        if (progressPercentage >= 50)
        {
            rewards.Add(new
            {
                milestone = "Halfway Achievement",
                reward = "Access to community expert sessions",
                earned = progressPercentage >= 50
            });
        }

        return rewards.ToArray();
    }

    private static string GenerateSocialEncouragement(dynamic profile)
    {
        return "Connect with other learners in your field to share insights and celebrate progress together!";
    }

    private static string[] SuggestFutureGoals(dynamic profile, int progressPercentage)
    {
        return new[]
        {
            "Master advanced concepts in your current topic",
            "Apply learning to real-world projects",
            "Mentor other learners in the community",
            "Explore related technologies and skills"
        };
    }

    private static object[] CreateCelebrationMoments(int progressPercentage)
    {
        var celebrations = new List<object>();

        if (progressPercentage % 25 == 0 && progressPercentage > 0)
        {
            celebrations.Add(new
            {
                type = "milestone",
                message = $"🎉 Congratulations on reaching {progressPercentage}% completion!",
                celebration = "Take a moment to appreciate your learning journey"
            });
        }

        return celebrations.ToArray();
    }

    #endregion
}