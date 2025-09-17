using Microsoft.AspNetCore.Mvc;
using SemanticKernel.ContentDiscovery.Models;
using SemanticKernel.ContentDiscovery.Services;
using Microsoft.SemanticKernel;
using SemanticKernel.ContentDiscovery.Plugins;
using System.Text.Json;

namespace SemanticKernel.ContentDiscovery.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ContentDiscoveryController : ControllerBase
{
    private readonly ContentDiscoveryKernelService _kernelService;
    private readonly ILogger<ContentDiscoveryController> _logger;
    private readonly MicrosoftLearnMCPPlugin _mcpPlugin;
    private readonly QuizGenerationPlugin _quizPlugin;
    private readonly AdaptiveLearningAgentPlugin _adaptiveLearningPlugin;
    private readonly AccessibilityIntelligencePlugin _accessibilityPlugin;
    private readonly LearningCompanionPlugin _companionPlugin;

    public ContentDiscoveryController(
        ContentDiscoveryKernelService kernelService,
        ILogger<ContentDiscoveryController> logger,
        MicrosoftLearnMCPPlugin mcpPlugin,
        QuizGenerationPlugin quizPlugin,
        AdaptiveLearningAgentPlugin adaptiveLearningPlugin,
        AccessibilityIntelligencePlugin accessibilityPlugin,
        LearningCompanionPlugin companionPlugin)
    {
        _kernelService = kernelService;
        _logger = logger;
        _mcpPlugin = mcpPlugin;
        _quizPlugin = quizPlugin;
        _adaptiveLearningPlugin = adaptiveLearningPlugin;
        _accessibilityPlugin = accessibilityPlugin;
        _companionPlugin = companionPlugin;
    }

    /// <summary>
    /// Primary endpoint: Intelligent knowledge discovery using Semantic Kernel orchestration.
    /// Automatically uses Microsoft Learn MCP, community sources, and cultural adaptation.
    /// </summary>
    [HttpPost("chat")]
    public async Task<IActionResult> Chat([FromBody] ChatRequest request)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(request);

            if (string.IsNullOrWhiteSpace(request.Message))
            {
                return BadRequest(new { success = false, error = "Message is required" });
            }

            // Validate message length for security
            if (request.Message.Length > 2000)
            {
                return BadRequest(new { success = false, error = "Message too long (max 2000 characters)" });
            }

            // Let Semantic Kernel orchestrate the response using MCP and other plugins
            var result = await _kernelService.ProcessChatRequestAsync(request);

            return Ok(new
            {
                success = true,
                response = result.Response,
                sources = result.Sources,
                culturalContext = result.CulturalContext,
                accessibilityNotes = result.AccessibilityNotes,
                multilingualOptions = result.MultilingualOptions
            });
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning("Invalid request: {Error}", ex.Message);
            return BadRequest(new { success = false, error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing chat request");
            return StatusCode(500, new { success = false, error = "Internal server error" });
        }
    }

    /// <summary>
    /// Create a structured learning journey backed by Microsoft Learn sources (via MCP) where possible.
    /// </summary>
    [HttpPost("learning-journey")]
    public async Task<IActionResult> CreateLearningJourney([FromBody] LearningJourneyRequest request)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(request);
            if (string.IsNullOrWhiteSpace(request.Topic))
                return BadRequest(new { success = false, error = "Topic is required" });

            var result = await _kernelService.CreateLearningJourneyAsync(request);
            return Ok(new { success = true, result });
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning("Invalid learning journey request: {Error}", ex.Message);
            return BadRequest(new { success = false, error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating learning journey");
            return StatusCode(500, new { success = false, error = "Internal server error" });
        }
    }

    /// <summary>
    /// Health check endpoint with system capabilities
    /// </summary>
    [HttpGet("health")]
    public IActionResult HealthCheck()
    {
        return Ok(new
        {
            status = "healthy",
            timestamp = DateTime.UtcNow,
            service = "Microsoft Learn AI Knowledge Discovery",
            version = "2.0",
            architecture = "Simplified Semantic Kernel Orchestration",
            features = new[] {
                "AI-Powered Knowledge Discovery",
                "Semantic Kernel Orchestration",
                "Microsoft Learn MCP Integration",
                "Cultural Context Adaptation",
                "Multilingual Content Discovery",
                "Accessibility-First Design",
                "Real-time Learning Guidance"
            },
            endpoints = new[] {
                "/api/contentdiscovery/chat - Primary knowledge discovery interface",
                "/api/contentdiscovery/health - System health and capabilities",
                "/api/contentdiscovery/mcp/search?query=... - Search Microsoft Learn",
                "/api/contentdiscovery/mcp/fetch?url=... - Fetch a Microsoft Learn page",
                "/api/contentdiscovery/author?name=... - Validate MVP and harvest profile links"
            }
        });
    }

    /// <summary>
    /// Direct Microsoft Learn search endpoint (bypasses LLM to avoid hallucinations).
    /// </summary>
    [HttpGet("mcp/search")]
    public async Task<IActionResult> MicrosoftLearnSearch([FromQuery] string query, [FromQuery] int maxResults = 5, [FromQuery] string locale = "en-us")
    {
        if (string.IsNullOrWhiteSpace(query))
            return BadRequest(new { success = false, error = "Query is required" });

        try
        {
            var json = await _mcpPlugin.SearchMicrosoftDocsAsync(query, maxResults, locale);
            return Content(json, "application/json");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Microsoft Learn search failed for query: {Query}", query);
            return StatusCode(500, new { success = false, error = "Learn search failed" });
        }
    }

    /// <summary>
    /// Fetch and minimally convert a Microsoft Learn page to markdown.
    /// </summary>
    [HttpGet("mcp/fetch")]
    public async Task<IActionResult> MicrosoftLearnFetch([FromQuery] string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return BadRequest(new { success = false, error = "Url is required" });

        try
        {
            var json = await _mcpPlugin.FetchMicrosoftDocsAsync(url);
            return Content(json, "application/json");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Microsoft Learn fetch failed for url: {Url}", url);
            return StatusCode(500, new { success = false, error = "Learn fetch failed" });
        }
    }

    /// <summary>
    /// Validates an MVP author by name and collects external links (blog, GitHub, YouTube, etc.).
    /// Also fetches minimal metadata for each link via Brave fetch_url for quick previews.
    /// If a valid MVP and productFilter is provided, uses Brave search for enhanced content discovery.
    /// Supports language preferences for content filtering and response localization.
    /// </summary>
    [HttpGet("author")]
    public async Task<IActionResult> DiscoverAuthor(
        [FromQuery] string name,
        [FromQuery] string? productFilter = null,
        [FromQuery] string language = "en")
    {
        if (string.IsNullOrWhiteSpace(name))
            return BadRequest(new { success = false, error = "Name is required" });

        try
        {
            var result = await _kernelService.DiscoverAuthorAsync(name, productFilter, language);
            return Ok(new { success = true, mvp = result.Mvp, sources = result.Sources });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Author discovery failed for {Name}", name);
            return StatusCode(500, new { success = false, error = "Author discovery failed" });
        }
    }

    /// <summary>
    /// Generates an AI-powered interactive quiz based on learning journey phase content using Microsoft Learn MCP sources.
    /// Supports accessibility requirements and multilingual content generation.
    /// </summary>
    [HttpPost("generate-quiz")]
    public async Task<IActionResult> GenerateQuiz([FromBody] QuizGenerationRequest request)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(request);

            if (string.IsNullOrWhiteSpace(request.Topic))
                return BadRequest(new { success = false, error = "Topic is required" });

            if (string.IsNullOrWhiteSpace(request.Phase))
                return BadRequest(new { success = false, error = "Phase is required" });

            var quiz = await _quizPlugin.GenerateInteractiveQuizAsync(
                request.Topic,
                request.Phase,
                request.LearningObjectives ?? string.Empty,
                request.DifficultyRange ?? "100-150",
                request.QuestionCount ?? 5,
                request.Language ?? "en",
                request.AccessibilityNeeds ?? string.Empty
            );

            return Content(quiz, "application/json");
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning("Invalid quiz generation request: {Error}", ex.Message);
            return BadRequest(new { success = false, error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating quiz for topic: {Topic}", request?.Topic);
            return StatusCode(500, new { success = false, error = "Quiz generation failed" });
        }
    }

    /// <summary>
    /// Validates quiz answers and provides detailed feedback with learning recommendations.
    /// Supports accessibility-compliant feedback and multilingual responses.
    /// </summary>
    [HttpPost("validate-quiz")]
    public async Task<IActionResult> ValidateQuiz([FromBody] QuizValidationRequest request)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(request);

            if (string.IsNullOrWhiteSpace(request.AnswersJson))
                return BadRequest(new { success = false, error = "Answers are required" });

            if (string.IsNullOrWhiteSpace(request.QuizJson))
                return BadRequest(new { success = false, error = "Quiz data is required" });

            var validation = await _quizPlugin.ValidateQuizAnswersAsync(
                request.AnswersJson,
                request.QuizJson,
                request.Language ?? "en"
            );

            return Content(validation, "application/json");
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning("Invalid quiz validation request: {Error}", ex.Message);
            return BadRequest(new { success = false, error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating quiz answers");
            return StatusCode(500, new { success = false, error = "Quiz validation failed" });
        }
    }

    /// <summary>
    /// Agentic Learning Assistance - Provides intelligent, adaptive learning support
    /// </summary>
    [HttpPost("learning-companion/hint")]
    public async Task<IActionResult> GetContextualHint([FromBody] ContextualHintRequest request)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(request);

            if (string.IsNullOrWhiteSpace(request.CurrentContext))
            {
                return BadRequest(new { success = false, error = "Current context is required" });
            }

            var result = await _companionPlugin.ProvideContextualHintAsync(
                request.CurrentContext,
                request.LearningStyle ?? "mixed",
                request.ComfortLevel ?? "moderate",
                request.TimeSpent,
                request.AccessibilityNeeds ?? ""
            );

            var parsedResult = JsonSerializer.Deserialize<object>(result);
            return Ok(new { success = true, result = parsedResult });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error providing contextual hint");
            return StatusCode(500, new { success = false, error = "Contextual hint generation failed" });
        }
    }

    /// <summary>
    /// Adaptive Learning Analysis - Analyzes learning patterns for personalization
    /// </summary>
    [HttpPost("adaptive-learning/analyze-patterns")]
    public async Task<IActionResult> AnalyzeLearningPatterns([FromBody] LearningPatternRequest request)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(request);

            if (string.IsNullOrWhiteSpace(request.InteractionHistory))
            {
                return BadRequest(new { success = false, error = "Interaction history is required" });
            }

            var result = await _adaptiveLearningPlugin.AnalyzeLearningPatternsAsync(
                request.InteractionHistory,
                request.Topic ?? "general",
                request.AccessibilityNeeds ?? "",
                request.Language ?? "en"
            );

            var parsedResult = JsonSerializer.Deserialize<object>(result);
            return Ok(new { success = true, result = parsedResult });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing learning patterns");
            return StatusCode(500, new { success = false, error = "Learning pattern analysis failed" });
        }
    }

    /// <summary>
    /// Accessibility Intelligence - Provides smart accessibility recommendations
    /// </summary>
    [HttpPost("accessibility/analyze-content")]
    public async Task<IActionResult> AnalyzeContentAccessibility([FromBody] AccessibilityAnalysisRequest request)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(request);

            if (string.IsNullOrWhiteSpace(request.Content))
            {
                return BadRequest(new { success = false, error = "Content is required for accessibility analysis" });
            }

            var result = await _accessibilityPlugin.AnalyzeContentAccessibilityAsync(
                request.Content,
                request.AccessibilityNeeds ?? "",
                request.ContentType ?? "mixed",
                request.TargetLevel ?? "AA"
            );

            var parsedResult = JsonSerializer.Deserialize<object>(result);
            return Ok(new { success = true, result = parsedResult });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing content accessibility");
            return StatusCode(500, new { success = false, error = "Accessibility analysis failed" });
        }
    }

    /// <summary>
    /// Learning Wellness Monitoring - Monitors learner wellbeing and provides support
    /// </summary>
    [HttpPost("learning-companion/wellness-check")]
    public async Task<IActionResult> MonitorLearningWellness([FromBody] WellnessMonitoringRequest request)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(request);

            var result = await _companionPlugin.MonitorLearningWellnessAsync(
                request.SessionData ?? "{}",
                request.EnergyLevel,
                request.StressIndicators ?? "",
                request.EnvironmentFactors ?? "",
                request.TimePreferences ?? ""
            );

            var parsedResult = JsonSerializer.Deserialize<object>(result);
            return Ok(new { success = true, result = parsedResult });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error monitoring learning wellness");
            return StatusCode(500, new { success = false, error = "Learning wellness monitoring failed" });
        }
    }

    /// <summary>
    /// Personalized Encouragement - Generates contextual encouragement and motivation
    /// </summary>
    [HttpPost("learning-companion/encouragement")]
    public async Task<IActionResult> GenerateEncouragement([FromBody] EncouragementRequest request)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(request);

            var result = await _companionPlugin.GenerateEncouragementAsync(
                request.EmotionalState ?? "neutral",
                request.RecentProgress ?? "",
                request.PersonalGoals ?? "",
                request.LearningStreak ?? "",
                request.CulturalBackground ?? "general"
            );

            var parsedResult = JsonSerializer.Deserialize<object>(result);
            return Ok(new { success = true, result = parsedResult });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating encouragement");
            return StatusCode(500, new { success = false, error = "Encouragement generation failed" });
        }
    }

    /// <summary>
    /// Accessibility Environment Optimization - Optimizes learning environment for accessibility
    /// </summary>
    [HttpPost("accessibility/optimize-environment")]
    public async Task<IActionResult> OptimizeLearningEnvironment([FromBody] EnvironmentOptimizationRequest request)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(request);

            var result = await _accessibilityPlugin.OptimizeLearningEnvironmentAsync(
                request.CurrentEnvironment ?? "{}",
                request.AccessibilityProfile ?? "",
                request.SessionDuration,
                request.EnergyLevel
            );

            var parsedResult = JsonSerializer.Deserialize<object>(result);
            return Ok(new { success = true, result = parsedResult });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error optimizing learning environment");
            return StatusCode(500, new { success = false, error = "Environment optimization failed" });
        }
    }
}