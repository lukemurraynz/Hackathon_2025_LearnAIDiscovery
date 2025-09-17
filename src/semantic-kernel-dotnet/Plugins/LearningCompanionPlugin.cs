using Microsoft.SemanticKernel;
using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SemanticKernel.ContentDiscovery.Plugins;

/// <summary>
/// Learning Companion Plugin - An AI-powered learning companion that provides real-time support,
/// encouragement, and contextual assistance. This plugin makes learning more engaging and supportive
/// by being a constant, intelligent companion throughout the learning journey.
/// </summary>
public sealed class LearningCompanionPlugin
{
    private readonly ILogger<LearningCompanionPlugin> _logger;
    private readonly Kernel _kernel;
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public LearningCompanionPlugin(ILogger<LearningCompanionPlugin> logger, Kernel kernel)
    {
        _logger = logger;
        _kernel = kernel;
    }

    [KernelFunction("provide_contextual_hint")]
    [Description("Provides intelligent, contextual hints when learners are stuck or confused")]
    public async Task<string> ProvideContextualHintAsync(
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

            var hintPrompt = CreateContextualHintPrompt(currentContext, learningStyle, comfortLevel, timeSpent, accessibilityNeeds);
            var hintResult = await _kernel.InvokePromptAsync(hintPrompt);
            var hint = hintResult.GetValue<string>() ?? "";

            var progressiveHints = GenerateProgressiveHints(currentContext, timeSpent);
            var encouragement = GenerateTimeBasedEncouragement(timeSpent);

            var result = new
            {
                primaryHint = hint,
                progressiveHints,
                encouragement,
                alternativeApproaches = SuggestAlternativeApproaches(learningStyle, currentContext),
                relatedConcepts = IdentifyRelatedConcepts(currentContext),
                confidenceBuilder = GenerateConfidenceBuilder(timeSpent, comfortLevel),
                accessiblePresentation = AdaptForAccessibility(hint, accessibilityNeeds),
                nextStepGuidance = SuggestNextSteps(currentContext, timeSpent)
            };

            return JsonSerializer.Serialize(result, _jsonOptions);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to provide contextual hint");
            return JsonSerializer.Serialize(new { Error = "Contextual hint generation failed", Success = false });
        }
    }

    [KernelFunction("generate_encouragement")]
    [Description("Generates personalized encouragement based on learner's progress and emotional state")]
    public async Task<string> GenerateEncouragementAsync(
        [Description("Current emotional state or mood (frustrated, confused, excited, etc.)")] string emotionalState = "neutral",
        [Description("Recent learning progress and achievements")] string recentProgress = "",
        [Description("Personal goals and motivations")] string personalGoals = "",
        [Description("Learning streak or consistency data")] string learningStreak = "",
        [Description("Cultural background for appropriate encouragement style")] string culturalBackground = "general"
    )
    {
        try
        {
            _logger.LogInformation("Generating encouragement for {EmotionalState} state", emotionalState);

            var encouragementPrompt = CreateEncouragementPrompt(
                emotionalState, recentProgress, personalGoals, learningStreak, culturalBackground);
            
            var encouragementResult = await _kernel.InvokePromptAsync(encouragementPrompt);
            var encouragement = encouragementResult.GetValue<string>() ?? "";

            var result = new
            {
                personalizedMessage = encouragement,
                motivationalQuote = GenerateMotivationalQuote(emotionalState, culturalBackground),
                achievementRecognition = RecognizeAchievements(recentProgress),
                goalReminder = GenerateGoalReminder(personalGoals),
                streakCelebration = CelebrateStreak(learningStreak),
                nextMilestone = IdentifyNextMilestone(recentProgress, personalGoals),
                peersUpport = SuggestPeerSupport(emotionalState),
                selfCareReminder = GenerateSelfCareReminder(emotionalState)
            };

            return JsonSerializer.Serialize(result, _jsonOptions);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate encouragement");
            return JsonSerializer.Serialize(new { Error = "Encouragement generation failed", Success = false });
        }
    }

    [KernelFunction("explain_concept")]
    [Description("Provides clear, adaptive explanations of concepts using multiple approaches")]
    public async Task<string> ExplainConceptAsync(
        [Description("Concept that needs explanation")] string concept,
        [Description("User's current understanding level")] string currentUnderstanding = "beginner",
        [Description("Preferred explanation style (simple, detailed, visual, analogy)")] string explanationStyle = "adaptive",
        [Description("Real-world context or application area")] string realWorldContext = "",
        [Description("Learning style preference")] string learningStyle = "mixed",
        [Description("Language and cultural context")] string languageContext = "en"
    )
    {
        try
        {
            _logger.LogInformation("Explaining concept: {Concept} for {Understanding} level learner", 
                concept, currentUnderstanding);

            var explanationPrompt = CreateConceptExplanationPrompt(
                concept, currentUnderstanding, explanationStyle, realWorldContext, learningStyle, languageContext);
            
            var explanationResult = await _kernel.InvokePromptAsync(explanationPrompt);
            var explanation = explanationResult.GetValue<string>() ?? "";

            var result = new
            {
                primaryExplanation = explanation,
                analogies = GenerateAnalogies(concept, realWorldContext, languageContext),
                visualDescriptions = GenerateVisualDescriptions(concept),
                practicalExamples = GeneratePracticalExamples(concept, realWorldContext),
                interactiveElements = SuggestInteractiveElements(concept, learningStyle),
                commonMisconceptions = IdentifyCommonMisconceptions(concept),
                connectionsToPriorKnowledge = ConnectToPriorKnowledge(concept, currentUnderstanding),
                furtherExploration = SuggestFurtherExploration(concept, currentUnderstanding)
            };

            return JsonSerializer.Serialize(result, _jsonOptions);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to explain concept");
            return JsonSerializer.Serialize(new { Error = "Concept explanation failed", Success = false });
        }
    }

    [KernelFunction("monitor_learning_wellness")]
    [Description("Monitors learner's wellbeing and suggests breaks, adjustments, or support")]
    public async Task<string> MonitorLearningWellnessAsync(
        [Description("Current learning session data (duration, intensity, breaks taken)")] string sessionData,
        [Description("User's energy level (1-10)")] int energyLevel = 7,
        [Description("Stress or frustration indicators")] string stressIndicators = "",
        [Description("Physical comfort and environment factors")] string environmentFactors = "",
        [Description("Time of day and circadian preferences")] string timePreferences = ""
    )
    {
        try
        {
            _logger.LogInformation("Monitoring learning wellness with energy level: {Energy}", energyLevel);

            var wellnessPrompt = CreateWellnessMonitoringPrompt(
                sessionData, energyLevel, stressIndicators, environmentFactors, timePreferences);
            
            var wellnessResult = await _kernel.InvokePromptAsync(wellnessPrompt);
            var wellness = wellnessResult.GetValue<string>() ?? "";

            var result = new
            {
                wellnessAssessment = wellness,
                breakRecommendation = GenerateBreakRecommendation(sessionData, energyLevel),
                environmentOptimization = OptimizeEnvironment(environmentFactors),
                stressManagement = SuggestStressManagement(stressIndicators),
                energyBooster = SuggestEnergyBooster(energyLevel, timePreferences),
                paceAdjustment = RecommendPaceAdjustment(sessionData, energyLevel),
                wellnessReminders = GenerateWellnessReminders(),
                supportResources = SuggestSupportResources(stressIndicators)
            };

            return JsonSerializer.Serialize(result, _jsonOptions);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to monitor learning wellness");
            return JsonSerializer.Serialize(new { Error = "Learning wellness monitoring failed", Success = false });
        }
    }

    [KernelFunction("facilitate_peer_connections")]
    [Description("Suggests peer learning opportunities and community connections")]
    public async Task<string> FacilitatePeerConnectionsAsync(
        [Description("User's learning topic and interests")] string learningTopics,
        [Description("Social preferences (collaborative, competitive, supportive)")] string socialPreferences = "supportive",
        [Description("Skill level for matching with appropriate peers")] string skillLevel = "intermediate",
        [Description("Availability and time preferences")] string availability = "",
        [Description("Cultural and language preferences")] string culturalPreferences = ""
    )
    {
        try
        {
            _logger.LogInformation("Facilitating peer connections for {Topics} at {Level} level", 
                learningTopics, skillLevel);

            var connectionPrompt = CreatePeerConnectionPrompt(
                learningTopics, socialPreferences, skillLevel, availability, culturalPreferences);
            
            var connectionResult = await _kernel.InvokePromptAsync(connectionPrompt);
            var connections = connectionResult.GetValue<string>() ?? "";

            var result = new
            {
                peerRecommendations = connections,
                studyGroups = SuggestStudyGroups(learningTopics, skillLevel, socialPreferences),
                mentorshipOpportunities = SuggestMentorshipOpportunities(skillLevel, learningTopics),
                communityEvents = RecommendCommunityEvents(learningTopics, availability),
                collaborativeProjects = SuggestCollaborativeProjects(learningTopics, skillLevel),
                discussionTopics = GenerateDiscussionTopics(learningTopics),
                networkingTips = ProvideNetworkingTips(socialPreferences, culturalPreferences),
                safetyGuidelines = ProvideSafetyGuidelines()
            };

            return JsonSerializer.Serialize(result, _jsonOptions);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to facilitate peer connections");
            return JsonSerializer.Serialize(new { Error = "Peer connection facilitation failed", Success = false });
        }
    }

    #region Private Helper Methods

    private string CreateContextualHintPrompt(string currentContext, string learningStyle, string comfortLevel, int timeSpent, string accessibilityNeeds)
    {
        return $@"
You are a patient, knowledgeable learning companion providing helpful hints.

CURRENT CONTEXT: {currentContext}
LEARNING STYLE: {learningStyle}
COMFORT LEVEL: {comfortLevel}
TIME SPENT: {timeSpent} minutes
ACCESSIBILITY NEEDS: {accessibilityNeeds}

Provide a hint that:
1. Acknowledges their effort and time spent
2. Offers guidance without giving away the complete answer
3. Adapts to their learning style and comfort level
4. Includes accessibility considerations
5. Encourages continued effort
6. Provides just enough guidance to move forward

Be supportive, clear, and helpful while maintaining the learning challenge.";
    }

    private string CreateEncouragementPrompt(string emotionalState, string recentProgress, string personalGoals, string learningStreak, string culturalBackground)
    {
        return $@"
You are a supportive learning companion providing personalized encouragement.

EMOTIONAL STATE: {emotionalState}
RECENT PROGRESS: {recentProgress}
PERSONAL GOALS: {personalGoals}
LEARNING STREAK: {learningStreak}
CULTURAL BACKGROUND: {culturalBackground}

Create encouragement that:
1. Acknowledges their current emotional state with empathy
2. Celebrates their recent progress and achievements
3. Connects to their personal goals and motivations
4. Recognizes their learning consistency
5. Is culturally appropriate and sensitive
6. Inspires continued learning and growth
7. Builds confidence and resilience

Be genuine, warm, and inspiring while respecting cultural preferences.";
    }

    private string CreateConceptExplanationPrompt(string concept, string currentUnderstanding, string explanationStyle, string realWorldContext, string learningStyle, string languageContext)
    {
        return $@"
You are an expert educator explaining concepts clearly and adaptively.

CONCEPT TO EXPLAIN: {concept}
CURRENT UNDERSTANDING: {currentUnderstanding}
EXPLANATION STYLE: {explanationStyle}
REAL-WORLD CONTEXT: {realWorldContext}
LEARNING STYLE: {learningStyle}
LANGUAGE/CULTURAL CONTEXT: {languageContext}

Provide an explanation that:
1. Matches their current understanding level
2. Uses their preferred explanation style
3. Connects to relevant real-world applications
4. Adapts to their learning style preferences
5. Uses appropriate language and cultural references
6. Builds on their existing knowledge
7. Provides clear, memorable explanations

Make complex concepts accessible while maintaining accuracy and depth.";
    }

    private string CreateWellnessMonitoringPrompt(string sessionData, int energyLevel, string stressIndicators, string environmentFactors, string timePreferences)
    {
        return $@"
You are a caring learning wellness coach monitoring learner wellbeing.

SESSION DATA: {sessionData}
ENERGY LEVEL: {energyLevel}/10
STRESS INDICATORS: {stressIndicators}
ENVIRONMENT FACTORS: {environmentFactors}
TIME PREFERENCES: {timePreferences}

Assess wellness and provide recommendations for:
1. Learning session duration and intensity
2. Break timing and activities
3. Environment optimization
4. Stress reduction techniques
5. Energy management strategies
6. Circadian rhythm considerations
7. Overall learning sustainability

Prioritize learner wellbeing while maintaining educational effectiveness.";
    }

    private string CreatePeerConnectionPrompt(string learningTopics, string socialPreferences, string skillLevel, string availability, string culturalPreferences)
    {
        return $@"
You are a community facilitator helping connect learners with peers.

LEARNING TOPICS: {learningTopics}
SOCIAL PREFERENCES: {socialPreferences}
SKILL LEVEL: {skillLevel}
AVAILABILITY: {availability}
CULTURAL PREFERENCES: {culturalPreferences}

Suggest peer connections that:
1. Match learning interests and skill levels
2. Respect social and cultural preferences
3. Consider availability and time zones
4. Promote positive learning experiences
5. Encourage mutual support and growth
6. Ensure safe and inclusive interactions
7. Create meaningful learning relationships

Focus on building supportive learning communities.";
    }

    private static object[] GenerateProgressiveHints(string currentContext, int timeSpent)
    {
        var hints = new List<object>();

        if (timeSpent <= 5)
        {
            hints.Add(new
            {
                level = "gentle",
                hint = "Take a moment to read through the problem again. Sometimes a fresh look reveals important details.",
                timing = "Early guidance"
            });
        }
        else if (timeSpent <= 15)
        {
            hints.Add(new
            {
                level = "directional",
                hint = "Consider breaking this down into smaller steps. What's the first thing you need to identify?",
                timing = "Progressive guidance"
            });
        }
        else
        {
            hints.Add(new
            {
                level = "specific",
                hint = "Let's approach this differently. Here's a specific strategy that might help...",
                timing = "Targeted assistance"
            });
        }

        return hints.ToArray();
    }

    private static string GenerateTimeBasedEncouragement(int timeSpent)
    {
        return timeSpent switch
        {
            <= 5 => "You're just getting started - take your time to understand the problem fully.",
            <= 15 => "Good persistence! Spending time thinking through problems is how real learning happens.",
            <= 30 => "Your dedication is admirable. Sometimes the best insights come after working through challenges.",
            _ => "You've shown remarkable persistence. It's okay to take a break or try a different approach."
        };
    }

    private static object[] SuggestAlternativeApproaches(string learningStyle, string currentContext)
    {
        var approaches = new List<object>();

        if (learningStyle.Contains("visual", StringComparison.OrdinalIgnoreCase))
        {
            approaches.Add(new
            {
                approach = "Visual Mapping",
                description = "Try drawing a diagram or flowchart to visualize the problem",
                benefits = "Helps see relationships and patterns"
            });
        }

        if (learningStyle.Contains("auditory", StringComparison.OrdinalIgnoreCase))
        {
            approaches.Add(new
            {
                approach = "Talk Through It",
                description = "Explain the problem out loud to yourself or someone else",
                benefits = "Helps clarify thinking and identify gaps"
            });
        }

        if (learningStyle.Contains("kinesthetic", StringComparison.OrdinalIgnoreCase))
        {
            approaches.Add(new
            {
                approach = "Hands-On Practice",
                description = "Try working with physical objects or simulations",
                benefits = "Makes abstract concepts more concrete"
            });
        }

        approaches.Add(new
        {
            approach = "Work Backwards",
            description = "Start from the desired outcome and work backwards to identify steps",
            benefits = "Provides clarity on the path forward"
        });

        return approaches.ToArray();
    }

    private static string[] IdentifyRelatedConcepts(string currentContext)
    {
        // This would analyze the context to identify related concepts
        return new[]
        {
            "Foundational principles underlying this topic",
            "Similar problems you might have solved before",
            "Real-world applications of this concept",
            "Prerequisites that might need review"
        };
    }

    private static string GenerateConfidenceBuilder(int timeSpent, string comfortLevel)
    {
        return comfortLevel.ToLower() switch
        {
            "beginner" => "Every expert started exactly where you are now. Your willingness to engage with challenging material shows growth mindset!",
            "moderate" => "You have solid foundations to build on. This challenge is an opportunity to strengthen your understanding.",
            "advanced" => "Your expertise gives you the tools to work through this. Trust your knowledge and problem-solving skills.",
            _ => "Learning requires patience with yourself. You're developing important persistence and critical thinking skills."
        };
    }

    private static object AdaptForAccessibility(string hint, string accessibilityNeeds)
    {
        var adaptations = new
        {
            original = hint,
            screenReader = "Clear, structured hint with logical flow and descriptive language",
            highContrast = "Hint formatted with clear headings and emphasis for better visibility",
            cognitiveSupport = "Hint broken into smaller, manageable steps with clear structure",
            motorSupport = "Hint includes voice-friendly commands and keyboard navigation tips"
        };

        return adaptations;
    }

    private static string[] SuggestNextSteps(string currentContext, int timeSpent)
    {
        return timeSpent < 10 
            ? new[] { "Continue exploring the current approach", "Look for patterns or familiar elements", "Consider what you already know about this topic" }
            : new[] { "Try a different problem-solving strategy", "Take a short break to reset your thinking", "Seek additional resources or examples" };
    }

    private static string GenerateMotivationalQuote(string emotionalState, string culturalBackground)
    {
        return emotionalState.ToLower() switch
        {
            "frustrated" => "\"The expert in anything was once a beginner who refused to give up.\" - Remember, frustration is part of the learning process.",
            "confused" => "\"Confusion is the beginning of wisdom.\" - Your questions show you're thinking deeply about the material.",
            "excited" => "\"Learning never exhausts the mind.\" - Leonardo da Vinci. Channel this excitement into focused exploration!",
            "tired" => "\"Rest when you're weary. Refresh and renew yourself, your body, your mind, your spirit.\" - Take care of yourself.",
            _ => "\"Education is the most powerful weapon which you can use to change the world.\" - Nelson Mandela"
        };
    }

    private static object[] RecognizeAchievements(string recentProgress)
    {
        if (string.IsNullOrEmpty(recentProgress))
        {
            return new object[]
            {
                new { achievement = "Engagement", recognition = "Your commitment to learning is an achievement in itself!" }
            };
        }

        return new object[]
        {
            new { achievement = "Progress Made", recognition = $"You've accomplished: {recentProgress}" },
            new { achievement = "Persistence", recognition = "Your dedication to continuous learning is commendable!" }
        };
    }

    private static string GenerateGoalReminder(string personalGoals)
    {
        return string.IsNullOrEmpty(personalGoals) 
            ? "Remember, every step forward is progress toward your learning objectives."
            : $"Keep your goals in mind: {personalGoals}. You're making progress toward these important objectives!";
    }

    private static string CelebrateStreak(string learningStreak)
    {
        return string.IsNullOrEmpty(learningStreak)
            ? "Every learning session counts. You're building valuable habits!"
            : $"Celebrating your learning consistency: {learningStreak}! This dedication will compound over time.";
    }

    private static string IdentifyNextMilestone(string recentProgress, string personalGoals)
    {
        return "Your next milestone: Complete the current learning module with confidence and apply the concepts in practice.";
    }

    private static object SuggestPeerSupport(string emotionalState)
    {
        return new
        {
            suggestion = emotionalState.ToLower() switch
            {
                "frustrated" => "Connect with study groups or forums where others share similar challenges",
                "confused" => "Ask questions in learning communities - others have likely faced similar confusion",
                "excited" => "Share your enthusiasm in learning communities and help motivate others",
                "lonely" => "Join study groups or online learning communities for social connection",
                _ => "Engage with learning communities for support, motivation, and shared experiences"
            },
            platforms = new[] { "Study groups", "Online forums", "Learning communities", "Peer mentorship programs" }
        };
    }

    private static string GenerateSelfCareReminder(string emotionalState)
    {
        return emotionalState.ToLower() switch
        {
            "frustrated" => "Take deep breaths. Frustration is temporary, but learning is permanent. Consider a short walk or stretch.",
            "tired" => "Your brain needs rest to consolidate learning. Consider taking a break or continuing tomorrow.",
            "stressed" => "Stress can impair learning. Try some relaxation techniques or reduce your study intensity.",
            "overwhelmed" => "Break things down into smaller, manageable pieces. You don't have to learn everything at once.",
            _ => "Remember to stay hydrated, take breaks, and celebrate small wins. Learning is a marathon, not a sprint."
        };
    }

    // Additional helper methods for the remaining functions...
    private static object[] GenerateAnalogies(string concept, string realWorldContext, string languageContext)
    {
        return new object[]
        {
            new
            {
                analogy = "Like building a house",
                explanation = "Each concept is like laying a foundation - you need strong basics before adding complexity",
                relevance = "Makes abstract concepts more concrete and relatable"
            }
        };
    }

    private static object[] GenerateVisualDescriptions(string concept)
    {
        return new object[]
        {
            new
            {
                type = "Mental Model",
                description = "Visualize this concept as interconnected components working together",
                benefit = "Helps understand relationships between parts"
            }
        };
    }

    private static object[] GeneratePracticalExamples(string concept, string realWorldContext)
    {
        return new object[]
        {
            new
            {
                example = "Real-world application scenario",
                context = realWorldContext,
                learning = "Shows how the concept applies in practice"
            }
        };
    }

    private static object[] SuggestInteractiveElements(string concept, string learningStyle)
    {
        return new object[]
        {
            new
            {
                element = "Interactive simulation",
                description = "Hands-on exploration of the concept",
                learningStyle = "Works well for kinesthetic learners"
            }
        };
    }

    #endregion
}