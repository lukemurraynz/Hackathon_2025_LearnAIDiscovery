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
    private readonly MvpDirectoryPlugin _mvpPlugin;
    private readonly BraveSearchPlugin _bravePlugin;

    public ContentDiscoveryController(
        ContentDiscoveryKernelService kernelService,
        ILogger<ContentDiscoveryController> logger,
        MicrosoftLearnMCPPlugin mcpPlugin,
        MvpDirectoryPlugin mvpPlugin,
        BraveSearchPlugin bravePlugin)
    {
        _kernelService = kernelService;
        _logger = logger;
        _mcpPlugin = mcpPlugin;
        _mvpPlugin = mvpPlugin;
        _bravePlugin = bravePlugin;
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
    /// </summary>
    [HttpGet("author")]
    public async Task<IActionResult> DiscoverAuthor([FromQuery] string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return BadRequest(new { success = false, error = "Name is required" });

        try
        {
            var mvpJson = await _mvpPlugin.LookupAuthorAsync(name);
            using var doc = JsonDocument.Parse(mvpJson);
            var root = doc.RootElement;
            var isMvp = root.TryGetProperty("IsMvp", out var im) && im.ValueKind == JsonValueKind.True;
            var profileUrl = root.TryGetProperty("ProfileUrl", out var pu) ? pu.GetString() ?? string.Empty : string.Empty;
            var links = new List<object>();
            if (root.TryGetProperty("Links", out var linksEl) && linksEl.ValueKind == JsonValueKind.Array)
            {
                foreach (var l in linksEl.EnumerateArray())
                {
                    var platform = l.TryGetProperty("Platform", out var pl) ? pl.GetString() ?? string.Empty : string.Empty;
                    var url = l.TryGetProperty("Url", out var ur) ? ur.GetString() ?? string.Empty : string.Empty;
                    var type = l.TryGetProperty("Type", out var ty) ? ty.GetString() ?? string.Empty : string.Empty;
                    if (string.IsNullOrWhiteSpace(url)) continue;
                    string? metaJson = null;
                    try { metaJson = await _bravePlugin.FetchUrlAsync(url); } catch { /* best effort */ }
                    links.Add(new { Platform = platform, Url = url, Type = type, PreviewJson = metaJson });
                }
            }

            return Ok(new
            {
                success = true,
                mvp = new { isMvp, profileUrl, name },
                links
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Author discovery failed for {Name}", name);
            return StatusCode(500, new { success = false, error = "Author discovery failed" });
        }
    }
}