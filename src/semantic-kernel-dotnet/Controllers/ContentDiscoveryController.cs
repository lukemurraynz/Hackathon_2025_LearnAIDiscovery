using Microsoft.AspNetCore.Mvc;
using SemanticKernel.ContentDiscovery.Models;
using SemanticKernel.ContentDiscovery.Services;
using Microsoft.SemanticKernel;

namespace SemanticKernel.ContentDiscovery.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ContentDiscoveryController : ControllerBase
{
    private readonly ContentDiscoveryKernelService _kernelService;
    private readonly ILogger<ContentDiscoveryController> _logger;

    public ContentDiscoveryController(
        ContentDiscoveryKernelService kernelService,
        ILogger<ContentDiscoveryController> logger)
    {
        _kernelService = kernelService;
        _logger = logger;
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
            
            return Ok(new { 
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
    /// Health check endpoint with system capabilities
    /// </summary>
    [HttpGet("health")]
    public IActionResult HealthCheck()
    {
        return Ok(new { 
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
                "/api/contentdiscovery/health - System health and capabilities"
            }
        });
    }
}