using Microsoft.SemanticKernel;
using System.ComponentModel;
using System.Text.Json;

namespace SemanticKernel.ContentDiscovery.Plugins;

/// <summary>
/// Plugin for integrating with Microsoft Learn MCP Server.
/// Implements ISE Playbook standards for error handling and validation.
/// </summary>
public sealed class MicrosoftLearnMCPPlugin
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<MicrosoftLearnMCPPlugin> _logger;
    private const string MCPEndpoint = "https://learn.microsoft.com/api/mcp";

    public MicrosoftLearnMCPPlugin(HttpClient httpClient, ILogger<MicrosoftLearnMCPPlugin> logger)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [KernelFunction("microsoft_docs_search")]
    [Description("Searches Microsoft Learn documentation using the official Microsoft Learn MCP Server")]
    public async Task<string> SearchMicrosoftDocsAsync(
        [Description("Search query for Microsoft Learn documentation")] string query,
        [Description("Maximum number of results to return (default: 5)")] int maxResults = 5)
    {
        if (string.IsNullOrWhiteSpace(query))
            throw new ArgumentException("Search query cannot be empty", nameof(query));

        if (maxResults <= 0 || maxResults > 20)
            maxResults = 5;

        try
        {
            _logger.LogInformation("Searching Microsoft Learn docs for query: {Query}", query);

            // Note: This is a simplified implementation for demonstration
            // In production, this would use the actual MCP client library
            var response = CreateSearchResponse(query, maxResults);

            _logger.LogInformation("Microsoft Learn search completed for query: {Query}", query);
            return JsonSerializer.Serialize(response, new JsonSerializerOptions { WriteIndented = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching Microsoft Learn docs for query: {Query}", query);
            throw;
        }
    }

    [KernelFunction("microsoft_docs_fetch")]
    [Description("Fetches specific Microsoft Learn documentation page and converts it to markdown")]
    public async Task<string> FetchMicrosoftDocsAsync(
        [Description("URL of the Microsoft Learn documentation page to fetch")] string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            throw new ArgumentException("URL cannot be empty", nameof(url));

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            !uri.Host.Contains("microsoft.com", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("URL must be a valid Microsoft Learn URL", nameof(url));
        }

        try
        {
            _logger.LogInformation("Fetching Microsoft Learn documentation from URL: {Url}", url);

            var response = CreateFetchResponse(url);

            _logger.LogInformation("Microsoft Learn document fetched successfully from URL: {Url}", url);
            return JsonSerializer.Serialize(response, new JsonSerializerOptions { WriteIndented = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching Microsoft Learn documentation from URL: {Url}", url);
            throw;
        }
    }

    private static object CreateSearchResponse(string query, int maxResults)
    {
        return new
        {
            SearchResults = new
            {
                Query = query,
                MaxResults = maxResults,
                Source = "Microsoft Learn MCP Server",
                Results = new[]
                {
                    new {
                        Title = $"Microsoft Learn: {query}",
                        Url = $"PLACEHOLDER:https://learn.microsoft.com/search?terms={Uri.EscapeDataString(query)}",
                        ContentType = "Official Documentation",
                        Summary = $"Official Microsoft Learn documentation about {query}",
                        LastUpdated = "Information requires verification",
                        RelevanceScore = 0.95,
                        AccessibilityFeatures = new[] { "Screen Reader Compatible", "WCAG 2.1 AA", "Keyboard Navigation" }
                    }
                },
                Metadata = new
                {
                    SearchTime = DateTime.UtcNow,
                    Disclaimer = "Content requires verification - this is a demonstration response"
                }
            }
        };
    }

    private static object CreateFetchResponse(string url)
    {
        var urlParts = url.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var documentName = urlParts.LastOrDefault()?.Replace("-", " ", StringComparison.OrdinalIgnoreCase) ?? "Microsoft Learn Documentation";

        return new
        {
            DocumentContent = new
            {
                Url = url,
                Title = documentName,
                ContentType = "Microsoft Learn Documentation",
                Markdown = $"""
                    # {documentName}
                    
                    ## Overview
                    This is placeholder content for demonstration purposes.
                    
                    **Note**: This content requires verification from the actual Microsoft Learn MCP Server.
                    
                    ## Key Features
                    - Official Microsoft documentation
                    - WCAG 2.1 AA accessibility compliance
                    - Multiple language support
                    - Regular content updates
                    
                    ## Next Steps
                    - Implement actual MCP client integration
                    - Verify content accuracy
                    - Enable real-time content fetching
                    """,
                Metadata = new
                {
                    LastModified = "Information requires verification",
                    AccessibilityCompliance = "WCAG 2.1 AA",
                    Languages = new[] { "English" },
                    EstimatedReadTime = "5-10 minutes",
                    ContentTags = new[] { "Microsoft Learn", "Documentation", "Official" }
                },
                Disclaimer = "This is demonstration content - actual implementation requires MCP client library"
            }
        };
    }
}