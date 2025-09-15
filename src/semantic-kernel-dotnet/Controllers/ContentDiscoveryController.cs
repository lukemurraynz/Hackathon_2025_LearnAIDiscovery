using Microsoft.AspNetCore.Mvc;
using SemanticKernel.ContentDiscovery.Models;
using SemanticKernel.ContentDiscovery.Services;
using SemanticKernel.ContentDiscovery.Plugins;

namespace SemanticKernel.ContentDiscovery.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ContentDiscoveryController : ControllerBase
{
    private readonly ContentDiscoveryKernelService _kernelService;
    private readonly MicrosoftLearnMCPPlugin _mcpPlugin;
    private readonly ILogger<ContentDiscoveryController> _logger;

    public ContentDiscoveryController(
        ContentDiscoveryKernelService kernelService,
        MicrosoftLearnMCPPlugin mcpPlugin,
        ILogger<ContentDiscoveryController> logger)
    {
        _kernelService = kernelService;
        _mcpPlugin = mcpPlugin;
        _logger = logger;
    }

    /// <summary>
    /// Discovers Microsoft Learn content based on author and criteria
    /// </summary>
    [HttpPost("discover")]
    public async Task<IActionResult> DiscoverContent([FromBody] ContentDiscoveryRequest request)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.AuthorName))
            {
                return BadRequest("Author name is required");
            }

            var result = await _kernelService.DiscoverContentAsync(request);
            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in content discovery");
            return StatusCode(500, new { success = false, error = "Internal server error" });
        }
    }

    /// <summary>
    /// Creates a personalized learning journey
    /// </summary>
    [HttpPost("learning-journey")]
    public async Task<IActionResult> CreateLearningJourney([FromBody] LearningJourneyRequest request)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.Topic))
            {
                return BadRequest("Learning topic is required");
            }

            var result = await _kernelService.CreateLearningJourneyAsync(request);
            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating learning journey");
            return StatusCode(500, new { success = false, error = "Internal server error" });
        }
    }

    /// <summary>
    /// Assesses content quality and accessibility
    /// </summary>
    [HttpPost("assess-quality")]
    public async Task<IActionResult> AssessContentQuality([FromBody] ContentQualityRequest request)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.ContentUrl))
            {
                return BadRequest("Content URL is required");
            }

            var result = await _kernelService.AssessContentQualityAsync(request);
            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error assessing content quality");
            return StatusCode(500, new { success = false, error = "Internal server error" });
        }
    }

    /// <summary>
    /// Searches Microsoft Learn documentation using MCP Server
    /// </summary>
    [HttpPost("mcp/search")]
    public async Task<IActionResult> SearchMicrosoftLearnMCP([FromBody] MCPSearchRequest request)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.Query))
            {
                return BadRequest("Search query is required");
            }

            var result = await _mcpPlugin.SearchMicrosoftDocsAsync(request.Query, request.MaxResults);
            return Ok(new { success = true, data = result, source = "Microsoft Learn MCP Server" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in MCP search");
            return StatusCode(500, new { success = false, error = "Internal server error" });
        }
    }

    /// <summary>
    /// Fetches specific Microsoft Learn documentation page via MCP
    /// </summary>
    [HttpPost("mcp/fetch")]
    public async Task<IActionResult> FetchMicrosoftLearnMCP([FromBody] MCPFetchRequest request)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.Url))
            {
                return BadRequest("Document URL is required");
            }

            var result = await _mcpPlugin.FetchMicrosoftDocsAsync(request.Url);
            return Ok(new { success = true, data = result, source = "Microsoft Learn MCP Server" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in MCP fetch");
            return StatusCode(500, new { success = false, error = "Internal server error" });
        }
    }

    /// <summary>
    /// Health check endpoint
    /// </summary>
    [HttpGet("health")]
    public IActionResult HealthCheck()
    {
        return Ok(new { 
            status = "healthy", 
            timestamp = DateTime.UtcNow,
            service = "Microsoft Learn Content Discovery - Semantic Kernel C#",
            features = new[] { "Content Discovery", "Learning Journeys", "Quality Assessment", "Microsoft Learn MCP Integration" }
        });
    }
}