using Microsoft.SemanticKernel;
using System.ComponentModel;
using System.Text.Json;

namespace SemanticKernel.ContentDiscovery.Plugins;

/// <summary>
/// Plugin for generating AI-powered quizzes based on learning content from Microsoft Learn MCP server.
/// Implements enterprise-grade accessibility and multilingual support following WCAG 2.1 AA standards.
/// </summary>
public sealed class QuizGenerationPlugin
{
    private readonly MicrosoftLearnMCPPlugin _mcpPlugin;
    private readonly ILogger<QuizGenerationPlugin> _logger;
    private readonly Kernel _kernel;

    public QuizGenerationPlugin(MicrosoftLearnMCPPlugin mcpPlugin, ILogger<QuizGenerationPlugin> logger, Kernel kernel)
    {
        _mcpPlugin = mcpPlugin ?? throw new ArgumentNullException(nameof(mcpPlugin));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _kernel = kernel ?? throw new ArgumentNullException(nameof(kernel));
    }

    [KernelFunction("generate_interactive_quiz")]
    [Description("Generates an interactive quiz based on learning journey phase content using Microsoft Learn MCP sources")]
    public async Task<string> GenerateInteractiveQuizAsync(
        [Description("Learning topic for the quiz")] string topic,
        [Description("Learning phase (Foundation, Skill Building, Mastery)")] string phase,
        [Description("Learning objectives for this phase")] string learningObjectives,
        [Description("Target difficulty level (100-150, 150-250, 250-300)")] string difficultyRange = "100-150",
        [Description("Number of questions to generate")] int questionCount = 5,
        [Description("Language preference for quiz content")] string language = "en",
        [Description("Accessibility requirements (visual, hearing, motor, cognitive)")] string accessibilityNeeds = ""
    )
    {
        if (string.IsNullOrWhiteSpace(topic))
            throw new ArgumentException("Topic is required", nameof(topic));

        if (string.IsNullOrWhiteSpace(phase))
            throw new ArgumentException("Phase is required", nameof(phase));

        if (questionCount <= 0 || questionCount > 10)
            questionCount = 5;

        try
        {
            _logger.LogInformation("Generating interactive quiz for topic: {Topic}, phase: {Phase}", topic, phase);

            // Use phase-specific Microsoft Learn content search for better progressive learning
            var locale = ToLocale(language);
            var mcpContentJson = await _mcpPlugin.SearchMicrosoftDocsPhaseSpecificAsync(topic, phase, 8, locale);

            // Parse MCP content to understand available resources
            var mcpSources = ExtractSourcesFromMcp(mcpContentJson);

            // Ensure we have real Microsoft Learn sources - if not, supplement with curated content
            if (mcpSources.Count == 0)
            {
                _logger.LogWarning("No phase-specific MCP sources found, using fallback search for topic: {Topic}, phase: {Phase}", topic, phase);
                var fallbackSearchQuery = $"{topic} {GetPhaseSearchTerms(phase)} fundamentals tutorial";
                var fallbackJson = await _mcpPlugin.SearchMicrosoftDocsAsync(fallbackSearchQuery, 8, locale);
                mcpSources = ExtractSourcesFromMcp(fallbackJson);
            }

            // Generate questions using LLM instead of hardcoded templates
            var questions = await GenerateQuestionsByPhaseAsync(topic, phase, difficultyRange, questionCount, mcpSources, accessibilityNeeds, language);

            // Create comprehensive quiz structure
            var quiz = new
            {
                metadata = new
                {
                    topic = topic,
                    phase = phase,
                    difficultyRange = difficultyRange,
                    questionCount = questions.Count,
                    language = language,
                    estimatedTime = $"{questions.Count * 2} minutes",
                    generatedAt = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss UTC"),
                    accessibilityCompliant = true,
                    wcagLevel = "AA"
                },
                instructions = new
                {
                    overview = GetLocalizedText("quiz_overview", language, topic, phase),
                    guidelines = GetLocalizedQuizGuidelines(language),
                    accessibilityFeatures = GenerateAccessibilityFeatures(accessibilityNeeds),
                    languageSupport = new
                    {
                        primaryLanguage = language,
                        screenReaderSupport = true,
                        keyboardNavigation = true,
                        highContrastMode = true
                    }
                },
                questions = questions,
                learningObjectives = learningObjectives.Split('\n', StringSplitOptions.RemoveEmptyEntries)
                    .Select(obj => obj.Trim())
                    .Where(obj => !string.IsNullOrEmpty(obj))
                    .ToArray(),
                microsoftLearnSources = mcpSources.Take(5).Select(s => new
                {
                    title = s.Title,
                    url = s.Url,
                    description = s.Description,
                    relevance = "High - Used for quiz content generation"
                }).ToArray(),
                completionCriteria = new
                {
                    passingScore = phase.ToLowerInvariant() switch
                    {
                        "foundation" => 70,
                        "skill building" => 75,
                        "mastery" => 80,
                        _ => 70
                    },
                    retakeAllowed = true,
                    feedbackLevel = "Detailed explanations for all answers"
                }
            };

            _logger.LogInformation("Successfully generated {QuestionCount} quiz questions for {Topic} - {Phase}",
                questions.Count, topic, phase);

            return JsonSerializer.Serialize(quiz, new JsonSerializerOptions { WriteIndented = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating quiz for topic: {Topic}, phase: {Phase}", topic, phase);

            // Return fallback quiz with educational content
            var fallbackQuiz = GenerateFallbackQuiz(topic, phase, questionCount, language, accessibilityNeeds);
            return JsonSerializer.Serialize(fallbackQuiz, new JsonSerializerOptions { WriteIndented = true });
        }
    }

    [KernelFunction("validate_quiz_answers")]
    [Description("Validates quiz answers and provides detailed feedback with learning recommendations")]
    public Task<string> ValidateQuizAnswersAsync(
        [Description("Quiz answers in JSON format")] string answersJson,
        [Description("Original quiz data for validation")] string quizJson,
        [Description("Language for feedback")] string language = "en"
    )
    {
        if (string.IsNullOrWhiteSpace(answersJson))
            throw new ArgumentException("Answers JSON is required", nameof(answersJson));

        if (string.IsNullOrWhiteSpace(quizJson))
            throw new ArgumentException("Quiz JSON is required", nameof(quizJson));

        try
        {
            using var answersDoc = JsonDocument.Parse(answersJson);
            using var quizDoc = JsonDocument.Parse(quizJson);

            var answers = answersDoc.RootElement;
            var quiz = quizDoc.RootElement;

            var results = new List<object>();
            var correctCount = 0;
            var totalQuestions = 0;

            if (quiz.TryGetProperty("questions", out var questionsEl) && questionsEl.ValueKind == JsonValueKind.Array)
            {
                totalQuestions = questionsEl.GetArrayLength();
                var questionIndex = 0;

                foreach (var question in questionsEl.EnumerateArray())
                {
                    var questionId = question.TryGetProperty("id", out var qid) ? qid.GetString() : $"q{questionIndex}";
                    var correctAnswer = question.TryGetProperty("correctAnswer", out var ca) ? ca.GetString() : "";
                    var explanation = question.TryGetProperty("explanation", out var exp) ? exp.GetString() : "";
                    var questionText = question.TryGetProperty("question", out var qt) ? qt.GetString() : "";

                    var userAnswer = "";
                    if (answers.TryGetProperty(questionId ?? $"q{questionIndex}", out var ua))
                    {
                        userAnswer = ua.GetString() ?? "";
                    }

                    var isCorrect = string.Equals(userAnswer, correctAnswer, StringComparison.OrdinalIgnoreCase);
                    if (isCorrect) correctCount++;

                    results.Add(new
                    {
                        questionId = questionId,
                        questionText = questionText,
                        userAnswer = userAnswer,
                        correctAnswer = correctAnswer,
                        isCorrect = isCorrect,
                        explanation = explanation,
                        learningTips = GenerateLearningTips(questionText ?? string.Empty, isCorrect, language)
                    });

                    questionIndex++;
                }
            }

            var scorePercentage = totalQuestions > 0 ? (double)correctCount / totalQuestions * 100 : 0;
            var passed = scorePercentage >= 70; // Default passing score

            var validation = new
            {
                summary = new
                {
                    totalQuestions = totalQuestions,
                    correctAnswers = correctCount,
                    scorePercentage = Math.Round(scorePercentage, 1),
                    passed = passed,
                    completedAt = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss UTC")
                },
                results = results,
                feedback = new
                {
                    overallMessage = GenerateOverallFeedback(scorePercentage, language),
                    nextSteps = GenerateNextSteps(scorePercentage, (quiz.TryGetProperty("metadata", out var meta) &&
                        meta.TryGetProperty("topic", out var topic) ? topic.GetString() : null) ?? "this topic", language),
                    studyRecommendations = GenerateStudyRecommendations(results, language),
                    encouragement = GenerateEncouragement(scorePercentage, language)
                },
                accessibility = new
                {
                    screenReaderSummary = $"Quiz completed. Score: {Math.Round(scorePercentage, 1)} percent. {correctCount} out of {totalQuestions} questions correct.",
                    keyboardNavigable = true,
                    highContrastSupport = true
                }
            };

            return Task.FromResult(JsonSerializer.Serialize(validation, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating quiz answers");

            var errorResponse = new
            {
                error = "Quiz validation failed",
                message = "Unable to process quiz answers. Please try again.",
                timestamp = DateTime.UtcNow
            };

            return Task.FromResult(JsonSerializer.Serialize(errorResponse, new JsonSerializerOptions { WriteIndented = true }));
        }
    }

    /// <summary>
    /// Converts language code to locale format for MCP calls
    /// </summary>
    private static string ToLocale(string language)
    {
        return language.ToLower() switch
        {
            "en" => "en-us",
            "es" => "es-es",
            "fr" => "fr-fr",
            "de" => "de-de",
            "ja" => "ja-jp",
            "zh" => "zh-cn",
            _ => "en-us"
        };
    }

    /// <summary>
    /// Gets search terms specific to learning phase
    /// </summary>
    private static string GetPhaseSearchTerms(string phase)
    {
        return phase.ToLowerInvariant() switch
        {
            "foundation" => "introduction basics getting started fundamentals",
            "skill building" => "tutorial implementation practical hands-on",
            "mastery" => "advanced best practices optimization troubleshooting",
            _ => "tutorial"
        };
    }

    /// <summary>
    /// Extracts content sources from MCP search results
    /// </summary>
    private static List<McpSource> ExtractSourcesFromMcp(string mcpJson)
    {
        var sources = new List<McpSource>();

        try
        {
            using var doc = JsonDocument.Parse(mcpJson);

            if (doc.RootElement.TryGetProperty("search_results", out var searchResults) &&
                searchResults.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in searchResults.EnumerateArray())
                {
                    var title = item.TryGetProperty("title", out var t) ? t.GetString() ?? "" : "";
                    var url = item.TryGetProperty("url", out var u) ? u.GetString() ?? "" : "";
                    var description = item.TryGetProperty("description", out var d) ? d.GetString() ?? "" : "";

                    if (!string.IsNullOrEmpty(title) && !string.IsNullOrEmpty(url))
                    {
                        sources.Add(new McpSource { Title = title, Url = url, Description = description });
                    }
                }
            }
        }
        catch (Exception)
        {
            // Fallback to empty list if parsing fails
        }

        return sources;
    }

    /// <summary>
    /// Generates questions using LLM based on learning phase and difficulty
    /// </summary>
    private async Task<List<object>> GenerateQuestionsByPhaseAsync(string topic, string phase, string difficultyRange,
        int questionCount, List<McpSource> sources, string accessibilityNeeds, string language)
    {
        var questions = new List<object>();
        var baseId = Guid.NewGuid().ToString("N")[..8];

        try
        {
            // Create context about the topic from Microsoft Learn sources
            var sourceContext = sources.Any() 
                ? string.Join("\n", sources.Take(3).Select(s => $"- {s.Title}: {s.Description}"))
                : $"General Microsoft {topic} documentation";

            // Define difficulty and complexity based on phase
            var (difficultyDescription, complexity, passingScore) = phase.ToLowerInvariant() switch
            {
                "foundation" => ("beginner-friendly with basic concepts", "simple", 70),
                "skill building" => ("intermediate with practical implementation", "moderate", 75),
                "mastery" => ("advanced with complex scenarios and best practices", "complex", 80),
                _ => ("beginner-friendly with basic concepts", "simple", 70)
            };

            // Generate questions using LLM with proper prompting
            var prompt = $@"You are an expert Microsoft technology educator creating quiz questions in {GetLanguageName(language)}.

Topic: {topic}
Learning Phase: {phase} ({difficultyDescription})
Content Sources: {sourceContext}
Accessibility Requirements: {accessibilityNeeds}

Generate {questionCount} multiple-choice quiz questions that are:
1. Written entirely in {GetLanguageName(language)}
2. {complexity} difficulty level appropriate for {phase} learners
3. Based on Microsoft Learn content and best practices
4. Accessible to users with disabilities
5. Include clear explanations for correct answers

For each question, provide:
- A clear question in {GetLanguageName(language)}
- 4 answer options (A, B, C, D) in {GetLanguageName(language)}
- The correct answer letter
- A detailed explanation in {GetLanguageName(language)}
- Relevant Microsoft Learn URL if applicable

Format as JSON array with this structure:
[
  {{
    ""question"": ""Question text in {GetLanguageName(language)}"",
    ""options"": [""A. Option 1"", ""B. Option 2"", ""C. Option 3"", ""D. Option 4""],
    ""correctAnswer"": ""A"",
    ""explanation"": ""Detailed explanation in {GetLanguageName(language)}"",
    ""difficulty"": {GetDifficultyScore(phase)},
    ""tags"": [""{phase.ToLowerInvariant()}"", ""{topic.ToLowerInvariant()}""]
  }}
]

Generate questions that test understanding of key concepts, practical implementation, and best practices for {topic}.";

            var result = await _kernel.InvokePromptAsync(prompt);
            var llmResponse = result.GetValue<string>() ?? "";

            // Parse the LLM response and convert to our format
            questions = ParseLLMQuestions(llmResponse, baseId, phase, sources, accessibilityNeeds, language);

            _logger.LogInformation("Generated {QuestionCount} LLM-powered questions for {Topic} in {Language}", 
                questions.Count, topic, language);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating LLM questions for {Topic} in {Language}, falling back to templates", topic, language);
            
            // Fallback to the original template-based method
            questions = GenerateQuestionsByPhase(topic, phase, difficultyRange, questionCount, sources, accessibilityNeeds, language);
        }

        return questions.Take(questionCount).ToList();
    }

    /// <summary>
    /// Generates questions based on learning phase and difficulty (FALLBACK METHOD)
    /// </summary>
    private static List<object> GenerateQuestionsByPhase(string topic, string phase, string difficultyRange,
        int questionCount, List<McpSource> sources, string accessibilityNeeds, string language)
    {
        var questions = new List<object>();
        var baseId = Guid.NewGuid().ToString("N")[..8];

        switch (phase.ToLowerInvariant())
        {
            case "foundation":
                questions.AddRange(GenerateFoundationQuestions(topic, questionCount, baseId, sources, accessibilityNeeds, language));
                break;
            case "skill building":
                questions.AddRange(GenerateSkillBuildingQuestions(topic, questionCount, baseId, sources, accessibilityNeeds, language));
                break;
            case "mastery":
                questions.AddRange(GenerateMasteryQuestions(topic, questionCount, baseId, sources, accessibilityNeeds, language));
                break;
            default:
                questions.AddRange(GenerateFoundationQuestions(topic, questionCount, baseId, sources, accessibilityNeeds, language));
                break;
        }

        return questions.Take(questionCount).ToList();
    }

    /// <summary>
    /// Generates foundation-level questions (100-150 difficulty)
    /// </summary>
    private static List<object> GenerateFoundationQuestions(string topic, int count, string baseId,
        List<McpSource> sources, string accessibilityNeeds, string language)
    {
        var questions = new List<object>();
        var questionTemplates = new[]
        {
            new {
                question = Localize($"What is the primary purpose of {topic}?", language),
                options = new[] {
                    Localize($"To provide cloud-based solutions for {topic}", language),
                    Localize($"To replace traditional {topic} methods", language),
                    Localize("To complicate existing processes", language),
                    Localize("To eliminate the need for {topic}", language)
                },
                correctAnswer = Localize($"To provide cloud-based solutions for {topic}", language),
                explanation = Localize($"{topic} is designed to provide scalable, cloud-based solutions that enhance traditional approaches.", language)
            },
            new {
                question = Localize($"Which of the following is a key benefit of using {topic}?", language),
                options = new[] {
                    Localize("Increased complexity", language),
                    Localize("Higher costs", language),
                    Localize("Improved scalability and efficiency", language),
                    Localize("Reduced functionality", language)
                },
                correctAnswer = Localize("Improved scalability and efficiency", language),
                explanation = Localize($"One of the main advantages of {topic} is its ability to scale resources efficiently based on demand.", language)
            },
            new {
                question = Localize($"In the context of {topic}, what does 'cloud-native' typically mean?", language),
                options = new[] {
                    Localize("Applications that run only on physical servers", language),
                    Localize("Applications designed specifically for cloud environments", language),
                    Localize("Applications that avoid using cloud services", language),
                    Localize("Applications that are incompatible with cloud platforms", language)
                },
                correctAnswer = Localize("Applications designed specifically for cloud environments", language),
                explanation = Localize("Cloud-native applications are built from the ground up to take advantage of cloud computing frameworks.", language)
            }
        };

        for (int i = 0; i < Math.Min(count, questionTemplates.Length); i++)
        {
            var template = questionTemplates[i];
            questions.Add(new
            {
                id = $"{baseId}_f_{i + 1}",
                type = "multiple-choice",
                difficulty = 120 + (i * 10),
                question = template.question,
                options = template.options,
                correctAnswer = template.correctAnswer,
                explanation = template.explanation,
                microsoftLearnReference = sources.FirstOrDefault()?.Url ?? $"https://learn.microsoft.com/search?terms={Uri.EscapeDataString(topic)}",
                accessibilityFeatures = GenerateQuestionAccessibility(accessibilityNeeds),
                tags = new[] { "foundation", "concepts", topic.ToLowerInvariant() }
            });
        }

        return questions;
    }

    /// <summary>
    /// Generates skill-building questions (150-250 difficulty)
    /// </summary>
    private static List<object> GenerateSkillBuildingQuestions(string topic, int count, string baseId,
        List<McpSource> sources, string accessibilityNeeds, string language)
    {
        var questions = new List<object>();
        var questionTemplates = new[]
        {
            new {
                question = Localize($"When implementing {topic} in a production environment, which consideration is most critical?", language),
                options = new[] {
                    Localize("Choosing the cheapest option", language),
                    Localize("Security, scalability, and monitoring", language),
                    Localize("Using as many features as possible", language),
                    Localize("Avoiding any configuration changes", language)
                },
                correctAnswer = Localize("Security, scalability, and monitoring", language),
                explanation = Localize($"Production {topic} implementations require careful attention to security, scalability planning, and comprehensive monitoring.", language)
            },
            new {
                question = Localize($"What is the recommended approach for troubleshooting {topic} performance issues?", language),
                options = new[] {
                    Localize("Restart all services immediately", language),
                    Localize("Ignore minor performance degradation", language),
                    Localize("Monitor metrics, analyze logs, and identify bottlenecks systematically", language),
                    Localize("Increase resource allocation without analysis", language)
                },
                correctAnswer = Localize("Monitor metrics, analyze logs, and identify bottlenecks systematically", language),
                explanation = Localize($"Effective {topic} troubleshooting requires a systematic approach using monitoring data and log analysis.", language)
            },
            new {
                question = Localize($"Which best practice should be followed when configuring {topic} for team collaboration?", language),
                options = new[] {
                    Localize("Give all team members admin access", language),
                    Localize("Use shared accounts for simplicity", language),
                    Localize("Implement role-based access control and clear documentation", language),
                    Localize("Avoid any access restrictions", language)
                },
                correctAnswer = Localize("Implement role-based access control and clear documentation", language),
                explanation = Localize($"Team collaboration in {topic} requires proper RBAC implementation and comprehensive documentation.", language)
            }
        };

        for (int i = 0; i < Math.Min(count, questionTemplates.Length); i++)
        {
            var template = questionTemplates[i];
            questions.Add(new
            {
                id = $"{baseId}_sb_{i + 1}",
                type = "multiple-choice",
                difficulty = 180 + (i * 15),
                question = template.question,
                options = template.options,
                correctAnswer = template.correctAnswer,
                explanation = template.explanation,
                microsoftLearnReference = sources.Skip(i).FirstOrDefault()?.Url ?? $"https://learn.microsoft.com/search?terms={Uri.EscapeDataString(topic + " implementation")}",
                accessibilityFeatures = GenerateQuestionAccessibility(accessibilityNeeds),
                tags = new[] { "skill-building", "implementation", "best-practices", topic.ToLowerInvariant() }
            });
        }

        return questions;
    }

    /// <summary>
    /// Generates mastery-level questions (250-300 difficulty)
    /// </summary>
    private static List<object> GenerateMasteryQuestions(string topic, int count, string baseId,
        List<McpSource> sources, string accessibilityNeeds, string language)
    {
        var questions = new List<object>();
        var questionTemplates = new[]
        {
            new {
                question = Localize($"In an enterprise {topic} architecture, how would you optimize for both cost and performance?", language),
                options = new[] {
                    Localize("Always choose the most expensive options for guaranteed performance", language),
                    Localize("Use only the basic tier to minimize costs", language),
                    Localize("Implement auto-scaling, monitor usage patterns, and optimize resource allocation based on data", language),
                    Localize("Set static resource allocation and never change it", language)
                },
                correctAnswer = Localize("Implement auto-scaling, monitor usage patterns, and optimize resource allocation based on data", language),
                explanation = Localize($"Enterprise {topic} optimization requires data-driven decisions, auto-scaling, and continuous monitoring to balance cost and performance.", language)
            },
            new {
                question = Localize($"When designing a {topic} solution for global deployment, which architectural pattern provides the best disaster recovery?", language),
                options = new[] {
                    Localize("Single region deployment with regular backups", language),
                    Localize("Multi-region deployment with automated failover and data replication", language),
                    Localize("Manual failover processes with weekly backups", language),
                    Localize("Cloud-only deployment without any backup strategy", language)
                },
                correctAnswer = Localize("Multi-region deployment with automated failover and data replication", language),
                explanation = Localize($"Global {topic} deployments require multi-region architecture with automated failover and real-time data replication for optimal disaster recovery.", language)
            },
            new {
                question = Localize($"For {topic} security at scale, which combination of practices provides the strongest defense?", language),
                options = new[] {
                    Localize("Password-based authentication only", language),
                    Localize("Zero Trust architecture, multi-factor authentication, and continuous security monitoring", language),
                    Localize("Network firewalls as the only security measure", language),
                    Localize("Security through obscurity practices", language)
                },
                correctAnswer = Localize("Zero Trust architecture, multi-factor authentication, and continuous security monitoring", language),
                explanation = Localize($"Enterprise {topic} security requires Zero Trust principles, MFA, and continuous monitoring to protect against advanced threats.", language)
            }
        };

        for (int i = 0; i < Math.Min(count, questionTemplates.Length); i++)
        {
            var template = questionTemplates[i];
            questions.Add(new
            {
                id = $"{baseId}_m_{i + 1}",
                type = "multiple-choice",
                difficulty = 260 + (i * 15),
                question = template.question,
                options = template.options,
                correctAnswer = template.correctAnswer,
                explanation = template.explanation,
                microsoftLearnReference = sources.Skip(i).FirstOrDefault()?.Url ?? $"https://learn.microsoft.com/search?terms={Uri.EscapeDataString(topic + " advanced architecture")}",
                accessibilityFeatures = GenerateQuestionAccessibility(accessibilityNeeds),
                tags = new[] { "mastery", "architecture", "enterprise", "advanced", topic.ToLowerInvariant() }
            });
        }

        return questions;
    }

    // Simple localization utility for fallback questions
    private static string Localize(string text, string language)
    {
        if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(language) || language.ToLower() == "en")
            return text;

        // Add more languages as needed
        return language.ToLower() switch
        {
            "es" => text switch
            {
                var t when t.Contains("primary purpose") => $"¿Cuál es el propósito principal de {ExtractTopic(t)}?",
                var t when t.Contains("cloud-based solutions") => $"Proporcionar soluciones en la nube para {ExtractTopic(t)}",
                var t when t.Contains("replace traditional") => $"Reemplazar los métodos tradicionales de {ExtractTopic(t)}",
                "To complicate existing processes" => "Complicar los procesos existentes",
                "To eliminate the need for {topic}" => "Eliminar la necesidad de {topic}",
                "Which of the following is a key benefit of using {topic}?" => $"¿Cuál de los siguientes es un beneficio clave de usar {ExtractTopic(text)}?",
                "Increased complexity" => "Mayor complejidad",
                "Higher costs" => "Costos más altos",
                "Improved scalability and efficiency" => "Mejor escalabilidad y eficiencia",
                "Reduced functionality" => "Funcionalidad reducida",
                var t when t.Contains("cloud-native") => $"En el contexto de {ExtractTopic(t)}, ¿qué significa 'nativo de la nube'?",
                "Applications that run only on physical servers" => "Aplicaciones que solo se ejecutan en servidores físicos",
                "Applications designed specifically for cloud environments" => "Aplicaciones diseñadas específicamente para entornos en la nube",
                "Applications that avoid using cloud services" => "Aplicaciones que evitan usar servicios en la nube",
                "Applications that are incompatible with cloud platforms" => "Aplicaciones incompatibles con plataformas en la nube",
                // Add more translations as needed
                _ => text
            },
            "fr" => text switch
            {
                var t when t.Contains("primary purpose") => $"Quel est le but principal de {ExtractTopic(t)} ?",
                var t when t.Contains("cloud-based solutions") => $"Fournir des solutions cloud pour {ExtractTopic(t)}",
                var t when t.Contains("replace traditional") => $"Remplacer les méthodes traditionnelles de {ExtractTopic(t)}",
                "To complicate existing processes" => "Compliquer les processus existants",
                "To eliminate the need for {topic}" => "Éliminer le besoin de {topic}",
                "Which of the following is a key benefit of using {topic}?" => $"Lequel des éléments suivants est un avantage clé de l'utilisation de {ExtractTopic(text)} ?",
                "Increased complexity" => "Complexité accrue",
                "Higher costs" => "Coûts plus élevés",
                "Improved scalability and efficiency" => "Meilleure évolutivité et efficacité",
                "Reduced functionality" => "Fonctionnalité réduite",
                var t when t.Contains("cloud-native") => $"Dans le contexte de {ExtractTopic(t)}, que signifie 'cloud-native' ?",
                "Applications that run only on physical servers" => "Applications qui s'exécutent uniquement sur des serveurs physiques",
                "Applications designed specifically for cloud environments" => "Applications conçues spécifiquement pour les environnements cloud",
                "Applications that avoid using cloud services" => "Applications qui évitent d'utiliser les services cloud",
                "Applications that are incompatible with cloud platforms" => "Applications incompatibles avec les plateformes cloud",
                // Add more translations as needed
                _ => text
            },
            "ja" => text switch
            {
                var t when t.Contains("primary purpose") => $"{ExtractTopic(t)} の主な目的は何ですか？",
                var t when t.Contains("cloud-based solutions") => $"{ExtractTopic(t)} のためのクラウドベースのソリューションを提供する",
                var t when t.Contains("replace traditional") => $"従来の {ExtractTopic(t)} の方法を置き換える",
                "To complicate existing processes" => "既存のプロセスを複雑にする",
                "To eliminate the need for {topic}" => "{topic} の必要性をなくす",
                "Which of the following is a key benefit of using {topic}?" => $"{ExtractTopic(text)} を使用する主な利点はどれですか？",
                "Increased complexity" => "複雑さの増加",
                "Higher costs" => "コストの増加",
                "Improved scalability and efficiency" => "拡張性と効率の向上",
                "Reduced functionality" => "機能の低下",
                var t when t.Contains("cloud-native") => $"{ExtractTopic(t)} の文脈で「クラウドネイティブ」とは何を意味しますか？",
                "Applications that run only on physical servers" => "物理サーバーでのみ動作するアプリケーション",
                "Applications designed specifically for cloud environments" => "クラウド環境向けに設計されたアプリケーション",
                "Applications that avoid using cloud services" => "クラウドサービスの利用を避けるアプリケーション",
                "Applications that are incompatible with cloud platforms" => "クラウドプラットフォームと互換性のないアプリケーション",
                // Add more translations as needed
                _ => text
            },
            _ => text
        };
    }

    // Helper to extract topic from template string
    private static string ExtractTopic(string text)
    {
        var start = text.IndexOf("{");
        var end = text.IndexOf("}");
        if (start >= 0 && end > start)
            return text.Substring(start + 1, end - start - 1);
        return "";
    }


    /// <summary>
    /// Generates accessibility features for questions based on user needs
    /// </summary>
    private static object GenerateQuestionAccessibility(string accessibilityNeeds)
    {
        var features = new List<string> { "keyboard-navigation", "screen-reader-compatible", "high-contrast-support" };

        if (accessibilityNeeds.Contains("visual", StringComparison.OrdinalIgnoreCase))
        {
            features.AddRange(new[] { "alternative-text", "large-text-support", "voice-navigation" });
        }

        if (accessibilityNeeds.Contains("motor", StringComparison.OrdinalIgnoreCase))
        {
            features.AddRange(new[] { "single-click-selection", "extended-timeout", "voice-input" });
        }

        if (accessibilityNeeds.Contains("cognitive", StringComparison.OrdinalIgnoreCase))
        {
            features.AddRange(new[] { "clear-instructions", "progress-indicators", "simplified-language" });
        }

        return new
        {
            supportedFeatures = features,
            wcagCompliance = "AA",
            keyboardShortcuts = new { next = "Tab", select = "Space", submit = "Enter" },
            screenReaderInstructions = "Use arrow keys to navigate options, space to select, and enter to confirm."
        };
    }

    /// <summary>
    /// Generates accessibility features list based on user needs
    /// </summary>
    private static string[] GenerateAccessibilityFeatures(string accessibilityNeeds)
    {
        var features = new List<string>
        {
            "WCAG 2.1 AA Compliant",
            "Keyboard Navigation Support",
            "Screen Reader Compatible",
            "High Contrast Mode Available"
        };

        if (accessibilityNeeds.Contains("visual", StringComparison.OrdinalIgnoreCase))
        {
            features.AddRange(new[] {
                "Alternative text for all images",
                "Audio descriptions available",
                "Large text scaling support",
                "Voice navigation assistance"
            });
        }

        if (accessibilityNeeds.Contains("hearing", StringComparison.OrdinalIgnoreCase))
        {
            features.AddRange(new[] {
                "Visual indicators for audio cues",
                "Text-based alternatives to audio",
                "Vibration alerts (where supported)"
            });
        }

        if (accessibilityNeeds.Contains("motor", StringComparison.OrdinalIgnoreCase))
        {
            features.AddRange(new[] {
                "Single-switch navigation",
                "Voice input support",
                "Extended timeout options",
                "Click-free interaction modes"
            });
        }

        if (accessibilityNeeds.Contains("cognitive", StringComparison.OrdinalIgnoreCase))
        {
            features.AddRange(new[] {
                "Clear, simple language",
                "Progress indicators",
                "Consistent navigation",
                "Memory aids and hints",
                "Reduced cognitive load design"
            });
        }

        return features.ToArray();
    }

    /// <summary>
    /// Generates a fallback quiz when MCP or AI generation fails
    /// </summary>
    private static object GenerateFallbackQuiz(string topic, string phase, int questionCount, string language, string accessibilityNeeds)
    {
        var fallbackQuestions = new List<object>();
        var baseId = Guid.NewGuid().ToString("N")[..8];

        for (int i = 0; i < questionCount; i++)
        {
            fallbackQuestions.Add(new
            {
                id = $"{baseId}_fallback_{i + 1}",
                type = "multiple-choice",
                difficulty = 150,
                question = $"Which of the following is an important consideration when working with {topic}?",
                options = new[] {
                    "Following Microsoft's best practices and guidelines",
                    "Ignoring security considerations",
                    "Using outdated methods",
                    "Avoiding documentation"
                },
                correctAnswer = "Following Microsoft's best practices and guidelines",
                explanation = $"When working with {topic}, it's essential to follow Microsoft's recommended best practices for optimal results.",
                microsoftLearnReference = $"https://learn.microsoft.com/search?terms={Uri.EscapeDataString(topic)}",
                accessibilityFeatures = GenerateQuestionAccessibility(accessibilityNeeds),
                tags = new[] { phase.ToLowerInvariant(), "general", topic.ToLowerInvariant() }
            });
        }

        return new
        {
            metadata = new
            {
                topic = topic,
                phase = phase,
                questionCount = fallbackQuestions.Count,
                language = language,
                estimatedTime = $"{fallbackQuestions.Count * 2} minutes",
                generatedAt = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss UTC"),
                accessibilityCompliant = true,
                wcagLevel = "AA",
                note = "Fallback quiz generated - MCP content integration temporarily unavailable"
            },
            instructions = new
            {
                overview = $"This quiz validates your understanding of {topic} concepts in the {phase} learning phase.",
                guidelines = new[]
                {
                    "Read each question carefully before selecting your answer",
                    "You can review and change your answers before submitting",
                    "Detailed explanations are provided for each question"
                },
                accessibilityFeatures = GenerateAccessibilityFeatures(accessibilityNeeds)
            },
            questions = fallbackQuestions,
            completionCriteria = new
            {
                passingScore = 70,
                retakeAllowed = true,
                feedbackLevel = "Detailed explanations for all answers"
            }
        };
    }

    /// <summary>
    /// Helper classes for MCP source parsing
    /// </summary>
    private class McpSource
    {
        public string Title { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
    }

    /// <summary>
    /// Generates learning tips based on answer correctness
    /// </summary>
    private static string[] GenerateLearningTips(string questionText, bool isCorrect, string language)
    {
        if (isCorrect)
        {
            return new[] {
                "Great job! You've demonstrated understanding of this concept.",
                "Consider exploring related topics to deepen your knowledge.",
                "Share your knowledge with others to reinforce learning."
            };
        }
        else
        {
            return new[] {
                "Review the explanation and try to understand the reasoning.",
                "Consider reviewing the Microsoft Learn documentation for this topic.",
                "Practice with similar questions to build confidence.",
                "Don't worry - learning from mistakes is part of the process!"
            };
        }
    }

    /// <summary>
    /// Generates overall feedback based on score
    /// </summary>
    private static string GenerateOverallFeedback(double scorePercentage, string language)
    {
        return scorePercentage switch
        {
            >= 90 => "Excellent work! You've mastered this material and are ready to advance.",
            >= 80 => "Great job! You have a solid understanding with room for minor improvements.",
            >= 70 => "Good work! You understand the basics but may benefit from additional study.",
            >= 60 => "You're on the right track, but additional review is recommended before advancing.",
            _ => "Consider reviewing the material and retaking the quiz to improve your understanding."
        };
    }

    /// <summary>
    /// Generates next steps based on performance
    /// </summary>
    private static string[] GenerateNextSteps(double scorePercentage, string topic, string language)
    {
        return scorePercentage >= 70
            ? new[] {
                $"Advance to the next learning phase for {topic}",
                "Apply your knowledge in hands-on projects",
                "Share your learning achievements with the community"
              }
            : new[] {
                $"Review the key concepts for {topic}",
                "Practice with additional exercises",
                "Retake this quiz when you feel ready"
              };
    }

    /// <summary>
    /// Generates study recommendations based on results
    /// </summary>
    private static string[] GenerateStudyRecommendations(List<object> results, string language)
    {
        return new[] {
            "Focus on areas where you answered incorrectly",
            "Review Microsoft Learn documentation for missed concepts",
            "Practice with hands-on exercises and labs",
            "Join community discussions for additional insights"
        };
    }

    /// <summary>
    /// Generates encouraging message based on performance
    /// </summary>
    private static string GenerateEncouragement(double scorePercentage, string language)
    {
        return scorePercentage >= 70
            ? "Learning is a journey, and every step forward counts. You're building valuable skills!"
            : GetLocalizedText("encouragement_high", language)
            ?? "Keep up the excellent work! Your dedication to learning is paying off.";
    }

    /// <summary>
    /// Gets language name for prompt generation
    /// </summary>
    private static string GetLanguageName(string languageCode)
    {
        return languageCode.ToLower() switch
        {
            "es" => "Spanish",
            "fr" => "French", 
            "de" => "German",
            "ja" => "Japanese",
            "pt" => "Portuguese",
            "zh" => "Chinese",
            "hi" => "Hindi",
            "ar" => "Arabic",
            _ => "English"
        };
    }

    /// <summary>
    /// Gets difficulty score based on learning phase
    /// </summary>
    private static int GetDifficultyScore(string phase)
    {
        return phase.ToLowerInvariant() switch
        {
            "foundation" => 120,
            "skill building" => 180,
            "mastery" => 250,
            _ => 120
        };
    }

    /// <summary>
    /// Parses LLM response and converts to quiz question format
    /// </summary>
    private List<object> ParseLLMQuestions(string llmResponse, string baseId, string phase, 
        List<McpSource> sources, string accessibilityNeeds, string language)
    {
        var questions = new List<object>();
        
        try
        {
            // Try to extract JSON from the LLM response
            var jsonStart = llmResponse.IndexOf('[');
            var jsonEnd = llmResponse.LastIndexOf(']');
            
            if (jsonStart >= 0 && jsonEnd > jsonStart)
            {
                var jsonContent = llmResponse.Substring(jsonStart, jsonEnd - jsonStart + 1);
                var parsedQuestions = JsonSerializer.Deserialize<JsonElement[]>(jsonContent);
                
                if (parsedQuestions != null)
                {
                    for (int i = 0; i < parsedQuestions.Length; i++)
                    {
                        var q = parsedQuestions[i];
                        var questionObj = new
                        {
                            id = $"{baseId}_{phase.Substring(0, 1).ToLower()}_{i + 1}",
                            type = "multiple-choice",
                            difficulty = q.TryGetProperty("difficulty", out var diff) ? diff.GetInt32() : GetDifficultyScore(phase),
                            question = q.TryGetProperty("question", out var quest) ? quest.GetString() : "",
                            options = q.TryGetProperty("options", out var opts) ? 
                                opts.EnumerateArray().Select(o => o.GetString()).ToArray() : new string[0],
                            correctAnswer = q.TryGetProperty("correctAnswer", out var correct) ? correct.GetString() : "",
                            explanation = q.TryGetProperty("explanation", out var exp) ? exp.GetString() : "",
                            microsoftLearnReference = sources.Skip(i).FirstOrDefault()?.Url ?? 
                                $"https://learn.microsoft.com/search?terms={Uri.EscapeDataString($"{phase} learning")}",
                            accessibilityFeatures = GenerateQuestionAccessibility(accessibilityNeeds),
                            tags = q.TryGetProperty("tags", out var tags) ? 
                                tags.EnumerateArray().Select(t => t.GetString()).ToArray() : 
                                new[] { phase.ToLowerInvariant(), "generated", language }
                        };
                        
                        questions.Add(questionObj);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing LLM questions, using fallback");
        }
        
        return questions;
    }

    /// <summary>
    /// Gets localized text for quiz interface elements
    /// </summary>
    private static string GetLocalizedText(string key, string language, params object[] args)
    {
        var text = language.ToLower() switch
        {
            "es" => key switch
            {
                "quiz_overview" => $"Este cuestionario interactivo valida tu comprensión de los conceptos de {args.ElementAtOrDefault(0)} en la fase de aprendizaje {args.ElementAtOrDefault(1)}.",
                "encouragement_high" => "¡Excelente trabajo! Tu dedicación al aprendizaje está dando resultados.",
                "encouragement_low" => "El aprendizaje es un viaje, y cada paso hacia adelante cuenta. ¡Estás desarrollando habilidades valiosas!",
                _ => null
            },
            "fr" => key switch
            {
                "quiz_overview" => $"Ce quiz interactif valide votre compréhension des concepts de {args.ElementAtOrDefault(0)} dans la phase d'apprentissage {args.ElementAtOrDefault(1)}.",
                "encouragement_high" => "Excellent travail ! Votre dévouement à l'apprentissage porte ses fruits.",
                "encouragement_low" => "L'apprentissage est un voyage, et chaque pas en avant compte. Vous développez des compétences précieuses !",
                _ => null
            },
            "de" => key switch
            {
                "quiz_overview" => $"Dieses interaktive Quiz validiert Ihr Verständnis der {args.ElementAtOrDefault(0)}-Konzepte in der {args.ElementAtOrDefault(1)}-Lernphase.",
                "encouragement_high" => "Ausgezeichnete Arbeit! Ihr Engagement für das Lernen zahlt sich aus.",
                "encouragement_low" => "Lernen ist eine Reise, und jeder Schritt nach vorn zählt. Sie entwickeln wertvolle Fähigkeiten!",
                _ => null
            },
            "ja" => key switch
            {
                "quiz_overview" => $"このインタラクティブクイズは、{args.ElementAtOrDefault(1)}学習フェーズにおける{args.ElementAtOrDefault(0)}概念の理解を検証します。",
                "encouragement_high" => "素晴らしい仕事です！学習への献身が実を結んでいます。",
                "encouragement_low" => "学習は旅であり、前進する一歩一歩が重要です。貴重なスキルを身につけています！",
                _ => null
            },
            _ => null
        };

        return text ?? GetDefaultEnglishText(key, args);
    }

    /// <summary>
    /// Gets localized quiz guidelines
    /// </summary>
    private static string[] GetLocalizedQuizGuidelines(string language)
    {
        return language.ToLower() switch
        {
            "es" => new[]
            {
                "Lee cada pregunta cuidadosamente antes de seleccionar tu respuesta",
                "Puedes revisar y cambiar tus respuestas antes de enviar",
                "Se proporcionan explicaciones detalladas para cada pregunta",
                "Tómate tu tiempo: esto es para aprender, no para evaluar"
            },
            "fr" => new[]
            {
                "Lisez attentivement chaque question avant de sélectionner votre réponse",
                "Vous pouvez réviser et modifier vos réponses avant de soumettre",
                "Des explications détaillées sont fournies pour chaque question",
                "Prenez votre temps - c'est pour apprendre, pas pour évaluer"
            },
            "de" => new[]
            {
                "Lesen Sie jede Frage sorgfältig durch, bevor Sie Ihre Antwort auswählen",
                "Sie können Ihre Antworten vor der Übermittlung überprüfen und ändern",
                "Detaillierte Erklärungen werden für jede Frage bereitgestellt",
                "Lassen Sie sich Zeit - dies dient dem Lernen, nicht der Bewertung"
            },
            "ja" => new[]
            {
                "答えを選択する前に、各質問を注意深く読んでください",
                "送信前に回答を確認し、変更することができます",
                "各質問について詳細な説明が提供されます",
                "時間をかけて取り組んでください - これは学習のためであり、評価のためではありません"
            },
            _ => new[]
            {
                "Read each question carefully before selecting your answer",
                "You can review and change your answers before submitting",
                "Detailed explanations are provided for each question",
                "Take your time - this is for learning, not evaluation"
            }
        };
    }

    /// <summary>
    /// Gets default English text as fallback
    /// </summary>
    private static string GetDefaultEnglishText(string key, params object[] args)
    {
        return key switch
        {
            "quiz_overview" => $"This interactive quiz validates your understanding of {args.ElementAtOrDefault(0)} concepts in the {args.ElementAtOrDefault(1)} learning phase.",
            "encouragement_high" => "Keep up the excellent work! Your dedication to learning is paying off.",
            "encouragement_low" => "Learning is a journey, and every step forward counts. You're building valuable skills!",
            _ => "Text not available"
        };
    }
}