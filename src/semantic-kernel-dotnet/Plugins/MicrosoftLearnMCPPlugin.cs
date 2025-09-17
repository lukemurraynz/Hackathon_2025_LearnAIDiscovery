using System.ComponentModel;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;

namespace SemanticKernel.ContentDiscovery.Plugins;

public class MicrosoftLearnMCPPlugin
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<MicrosoftLearnMCPPlugin> _logger;
    private readonly string _mcpEndpoint;
    private readonly JsonSerializerOptions _jsonOptions;

    public MicrosoftLearnMCPPlugin(
        HttpClient httpClient,
        ILogger<MicrosoftLearnMCPPlugin> logger,
        IConfiguration configuration)
    {
        _httpClient = httpClient;
        _logger = logger;
        _mcpEndpoint = configuration["MicrosoftLearn:McpEndpoint"] ?? "https://learn.microsoft.com/api/mcp";
        _jsonOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
    }

    [KernelFunction("search_microsoft_docs")]
    [Description("Searches official Microsoft Learn documentation (returns English content for LLM translation)")]
    public async Task<string> SearchMicrosoftDocsAsync(
        [Description("Search query")] string query,
        [Description("Max results")] int maxResults = 5,
        [Description("Language hint (not used by MCP, used by LLM for translation)")] string locale = "en-us")
    {
        try
        {
            _logger.LogInformation("Searching Microsoft Learn for '{Query}' (will return English content)", query);

            var request = new
            {
                jsonrpc = "2.0",
                id = Guid.NewGuid().ToString(),
                method = "tools/call",
                @params = new
                {
                    name = "microsoft_docs_search",
                    arguments = new
                    {
                        query = query,
                        maxResults = maxResults
                        // Always use English from MCP - let LLM handle translation
                    }
                }
            };

            var jsonContent = JsonSerializer.Serialize(request, _jsonOptions);
            _logger.LogDebug("MCP Request: {Request}", jsonContent);

            var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

            var httpRequest = new HttpRequestMessage(HttpMethod.Post, _mcpEndpoint)
            {
                Content = content
            };
            httpRequest.Headers.Accept.Clear();
            httpRequest.Headers.Accept.ParseAdd("application/json");
            httpRequest.Headers.Accept.ParseAdd("text/event-stream");
            httpRequest.Headers.Add("User-Agent", "SemanticKernel-ContentDiscovery/1.0");
            // Remove Accept-Language header - always get English content

            var response = await _httpClient.SendAsync(httpRequest);
            var responseContent = await response.Content.ReadAsStringAsync();

            _logger.LogInformation("MCP Response Status: {StatusCode}, Content Length: {Length}",
                response.StatusCode, responseContent.Length);
            _logger.LogDebug("MCP Response Content: {Content}",
                responseContent.Length > 1000 ? responseContent[..1000] + "..." : responseContent);

            if (response.IsSuccessStatusCode)
            {
                return responseContent;
            }
            else
            {
                _logger.LogWarning("MCP server returned error {StatusCode}: {Content}", response.StatusCode, responseContent);
                var fallback = new
                {
                    success = false,
                    error = $"MCP server error: {response.StatusCode}",
                    query = query,
                    requestedLocale = locale,
                    details = responseContent
                };
                return JsonSerializer.Serialize(fallback, _jsonOptions);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching Microsoft Learn for '{Query}'", query);
            var fallback = new
            {
                success = false,
                error = ex.Message,
                query = query,
                requestedLocale = locale
            };
            return JsonSerializer.Serialize(fallback, _jsonOptions);
        }
    }

    [KernelFunction("fetch_microsoft_docs")]
    [Description("Fetches full content from a Microsoft Learn documentation page")]
    public async Task<string> FetchMicrosoftDocsAsync(
        [Description("URL of the Microsoft Learn page")] string url)
    {
        try
        {
            _logger.LogInformation("Fetching Microsoft Learn page: {Url}", url);

            var request = new
            {
                jsonrpc = "2.0",
                id = Guid.NewGuid().ToString(),
                method = "tools/call",
                @params = new
                {
                    name = "microsoft_docs_fetch",
                    arguments = new { url }
                }
            };

            var jsonContent = JsonSerializer.Serialize(request, _jsonOptions);
            _logger.LogDebug("MCP Fetch Request: {Request}", jsonContent);

            var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

            var httpRequest = new HttpRequestMessage(HttpMethod.Post, _mcpEndpoint)
            {
                Content = content
            };
            httpRequest.Headers.Accept.Clear();
            httpRequest.Headers.Accept.ParseAdd("application/json");
            httpRequest.Headers.Accept.ParseAdd("text/event-stream");
            httpRequest.Headers.Add("User-Agent", "SemanticKernel-ContentDiscovery/1.0");

            var response = await _httpClient.SendAsync(httpRequest);
            var responseContent = await response.Content.ReadAsStringAsync();

            _logger.LogInformation("MCP Fetch Response Status: {StatusCode}, Content Length: {Length}",
                response.StatusCode, responseContent.Length);
            _logger.LogDebug("MCP Fetch Response: {Content}",
                responseContent.Length > 1000 ? responseContent[..1000] + "..." : responseContent);

            if (response.IsSuccessStatusCode)
            {
                return responseContent;
            }
            else
            {
                _logger.LogWarning("MCP server fetch returned error {StatusCode}: {Content}", response.StatusCode, responseContent);
                var fallback = new
                {
                    success = false,
                    error = $"MCP server fetch error: {response.StatusCode}",
                    url = url,
                    details = responseContent
                };
                return JsonSerializer.Serialize(fallback, _jsonOptions);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching Microsoft Learn page: {Url}", url);
            var fallback = new
            {
                success = false,
                error = ex.Message,
                url = url
            };
            return JsonSerializer.Serialize(fallback, _jsonOptions);
        }
    }

    [KernelFunction("search_microsoft_docs_phase_specific")]
    [Description("Searches Microsoft Learn documentation for specific learning phase (returns English content for LLM translation)")]
    public async Task<string> SearchMicrosoftDocsPhaseSpecificAsync(
        [Description("Search query")] string query,
        [Description("Learning phase (Foundation, Skill Building, Mastery)")] string phase,
        [Description("Max results")] int maxResults = 5,
        [Description("Language hint (not used by MCP, used by LLM for translation)")] string locale = "en-us")
    {
        // Enhance query with phase-specific terms for better content targeting
        var phaseTerms = phase.ToLowerInvariant() switch
        {
            "foundation" => "fundamentals basics introduction getting started overview concepts",
            "skill building" => "tutorial guide implementation hands-on practical how-to step-by-step",
            "mastery" => "advanced expert best practices optimization troubleshooting architecture",
            _ => ""
        };

        var enhancedQuery = $"{query} {phaseTerms}";

        _logger.LogInformation("Phase-specific search for '{Query}' enhanced to '{EnhancedQuery}' for phase '{Phase}' (English content will be returned)",
            query, enhancedQuery, phase);

        return await SearchMicrosoftDocsAsync(enhancedQuery, maxResults, locale);
    }

    [KernelFunction("search_microsoft_docs_learning_style")]
    [Description("Searches Microsoft Learn documentation optimized for specific learning styles")]
    public async Task<string> SearchMicrosoftDocsLearningStyleAsync(
        [Description("Search query")] string query,
        [Description("Learning style (visual, auditory, kinesthetic, reading)")] string learningStyle,
        [Description("Learning phase (Foundation, Skill Building, Mastery)")] string phase = "",
        [Description("Max results")] int maxResults = 8,
        [Description("Language hint (not used by MCP, used by LLM for translation)")] string locale = "en-us")
    {
        // Enhance query with learning style-specific terms
        var styleTerms = learningStyle.ToLowerInvariant() switch
        {
            "visual" => "diagram visual chart architecture overview infographic visualization",
            "auditory" => "video tutorial walkthrough explanation narrated presentation",
            "kinesthetic" => "hands-on lab exercise quickstart practice step-by-step interactive",
            "reading" => "documentation guide reference comprehensive detailed complete",
            _ => "tutorial guide documentation"
        };

        // Add phase-specific terms if provided
        var phaseTerms = phase.ToLowerInvariant() switch
        {
            "foundation" => "fundamentals basics introduction getting started",
            "skill building" => "tutorial implementation practical how-to",
            "mastery" => "advanced expert best practices optimization",
            _ => ""
        };

        var enhancedQuery = $"{query} {styleTerms} {phaseTerms}".Trim();

        _logger.LogInformation("Learning style search for '{Query}' enhanced to '{EnhancedQuery}' for style '{LearningStyle}' and phase '{Phase}'",
            query, enhancedQuery, learningStyle, phase);

        return await SearchMicrosoftDocsAsync(enhancedQuery, maxResults, locale);
    }
}