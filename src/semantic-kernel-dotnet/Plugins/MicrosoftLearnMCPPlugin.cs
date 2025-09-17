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

    public MicrosoftLearnMCPPlugin(
        HttpClient httpClient,
        ILogger<MicrosoftLearnMCPPlugin> logger,
        IConfiguration configuration)
    {
        _httpClient = httpClient;
        _logger = logger;
        _mcpEndpoint = configuration["MicrosoftLearn:McpEndpoint"] ?? "https://learn.microsoft.com/api/mcp";
    }

    [KernelFunction("search_microsoft_docs")]
    [Description("Searches official Microsoft Learn documentation")]
    public async Task<string> SearchMicrosoftDocsAsync(
        [Description("Search query")] string query,
        [Description("Max results")] int maxResults = 5,
        [Description("Locale")] string locale = "en-us")
    {
        try
        {
            var request = new
            {
                jsonrpc = "2.0",
                id = Guid.NewGuid().ToString(),
                method = "tools/call",
                @params = new
                {
                    name = "microsoft_docs_search",
                    arguments = new { query, maxResults, locale }
                }
            };

            var jsonContent = JsonSerializer.Serialize(request);
            var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");
            
            var httpRequest = new HttpRequestMessage(HttpMethod.Post, _mcpEndpoint)
            {
                Content = content
            };
            httpRequest.Headers.Accept.Clear();
            httpRequest.Headers.Accept.ParseAdd("application/json");
            httpRequest.Headers.Accept.ParseAdd("text/event-stream");
            
            var response = await _httpClient.SendAsync(httpRequest);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsStringAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching Microsoft Learn");
            var fallback = new { success = false, error = ex.Message };
            return JsonSerializer.Serialize(fallback);
        }
    }

    [KernelFunction("fetch_microsoft_docs")]
    [Description("Fetches full content from a Microsoft Learn documentation page")]
    public async Task<string> FetchMicrosoftDocsAsync(
        [Description("URL of the Microsoft Learn page")] string url)
    {
        try
        {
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

            var jsonContent = JsonSerializer.Serialize(request);
            var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");
            
            var httpRequest = new HttpRequestMessage(HttpMethod.Post, _mcpEndpoint)
            {
                Content = content
            };
            httpRequest.Headers.Accept.Clear();
            httpRequest.Headers.Accept.ParseAdd("application/json");
            httpRequest.Headers.Accept.ParseAdd("text/event-stream");
            
            var response = await _httpClient.SendAsync(httpRequest);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsStringAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching Microsoft Learn page");
            var fallback = new { success = false, error = ex.Message, url };
            return JsonSerializer.Serialize(fallback);
        }
    }

    [KernelFunction("search_microsoft_docs_phase_specific")]
    [Description("Searches Microsoft Learn documentation for specific learning phase")]
    public async Task<string> SearchMicrosoftDocsPhaseSpecificAsync(
        [Description("Search query")] string query,
        [Description("Learning phase")] string phase,
        [Description("Max results")] int maxResults = 5,
        [Description("Locale")] string locale = "en-us")
    {
        // Enhance query with phase-specific terms
        var enhancedQuery = $"{query} {phase}";
        return await SearchMicrosoftDocsAsync(enhancedQuery, maxResults, locale);
    }
}