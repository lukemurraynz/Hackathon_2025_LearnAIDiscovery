using Microsoft.SemanticKernel;
using SemanticKernel.ContentDiscovery.Models;

namespace SemanticKernel.ContentDiscovery.Services;

/// <summary>
/// Service for AI-powered knowledge discovery using Semantic Kernel orchestration.
/// Implements ISE Playbook standards for error handling, logging, and security.
/// </summary>
public sealed class ContentDiscoveryKernelService
{
    private readonly Kernel _kernel;
    private readonly ILogger<ContentDiscoveryKernelService> _logger;

    public ContentDiscoveryKernelService(Kernel kernel, ILogger<ContentDiscoveryKernelService> logger)
    {
        _kernel = kernel ?? throw new ArgumentNullException(nameof(kernel));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Processes chat request using Semantic Kernel to orchestrate knowledge discovery.
    /// The kernel automatically determines which plugins/tools to use (MCP, community sources, etc.)
    /// </summary>
    public async Task<ChatResponse> ProcessChatRequestAsync(ChatRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        
        if (string.IsNullOrWhiteSpace(request.Message))
            throw new ArgumentException("Message cannot be empty", nameof(request));

        try
        {
            _logger.LogInformation("Processing chat request with message length: {MessageLength}", request.Message.Length);

            // Create a comprehensive prompt that instructs Semantic Kernel to:
            // 1. Analyze the user's knowledge need
            // 2. Use MCP plugin for official Microsoft Learn content
            // 3. Consider cultural context and accessibility
            // 4. Provide multilingual summaries if needed
            var prompt = PromptTemplateService.CreateKnowledgeDiscoveryPrompt(
                request.Message,
                request.Preferences);
            
            // Let Semantic Kernel orchestrate - it will decide which plugins to invoke
            var result = await _kernel.InvokePromptAsync(prompt);
            
            // Parse the AI response into structured format
            var response = ParseAIResponse(result.ToString(), request.Preferences);
            
            _logger.LogInformation("Chat request processed successfully, found {SourceCount} sources", 
                response.Sources.Count);
            
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing chat request");
            throw;
        }
    }

    /// <summary>
    /// Parses AI response into structured format with sources and cultural context
    /// </summary>
    private static ChatResponse ParseAIResponse(string aiResponse, UserPreferences? preferences)
    {
        // In a real implementation, this would use more sophisticated parsing
        // For now, we'll create a structured response based on the AI output
        
        return new ChatResponse
        {
            Response = aiResponse,
            Sources = ExtractSourcesFromResponse(aiResponse),
            CulturalContext = CreateCulturalContext(preferences),
            AccessibilityNotes = ExtractAccessibilityNotes(aiResponse),
            MultilingualOptions = CreateMultilingualOptions(preferences)
        };
    }

    private static List<ContentSource> ExtractSourcesFromResponse(string response)
    {
        // Placeholder implementation - in production this would parse actual sources
        // from the AI response or track which plugins were invoked
        return new List<ContentSource>
        {
            new()
            {
                Type = "documentation",
                Title = "Microsoft Learn Documentation",
                Url = "https://learn.microsoft.com",
                Description = "Official Microsoft documentation and tutorials",
                Source = "Microsoft Learn MCP Server",
                RelevanceScore = 95,
                AccessibilityFeatures = new List<string> { "Screen reader compatible", "High contrast support", "Keyboard navigation" }
            }
        };
    }

    private static CulturalContextInfo? CreateCulturalContext(UserPreferences? preferences)
    {
        if (preferences?.CulturalContext == "global") return null;
        
        return new CulturalContextInfo
        {
            Region = preferences?.CulturalContext ?? "global",
            LocalizedExamples = new List<string> { "Region-specific business practices", "Local compliance requirements" },
            RegionalConsiderations = new List<string> { "Time zone considerations", "Local data protection laws" },
            BusinessContext = "Enterprise deployment considerations for the region"
        };
    }

    private static List<string> ExtractAccessibilityNotes(string response)
    {
        return new List<string>
        {
            "All recommended content includes screen reader support",
            "High contrast mode available for visual content",
            "Keyboard navigation supported throughout learning materials",
            "Alternative text provided for all images and diagrams"
        };
    }

    private static MultilingualOptions? CreateMultilingualOptions(UserPreferences? preferences)
    {
        var language = preferences?.Language ?? "en";
        if (language == "en") return null;

        return new MultilingualOptions
        {
            AvailableLanguages = new List<string> { "en", "es", "fr", "de", "ja", "zh", "hi", "ar" },
            TranslatedSummaries = new Dictionary<string, string>
            {
                [language] = "Content summary available in your preferred language"
            },
            CulturalAdaptations = new List<string> 
            { 
                "Examples adapted for local business practices",
                "Currency and date formats localized",
                "Regional compliance considerations included"
            }
        };
    }
}