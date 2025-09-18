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
    [Description("Searches official Microsoft Learn documentation with language preference support")]
    public async Task<string> SearchMicrosoftDocsAsync(
        [Description("Search query")] string query,
        [Description("Max results")] int maxResults = 5,
        [Description("Language locale for localized content (e.g., en-us, es-es, fr-fr)")] string locale = "en-us")
    {
        try
        {
            _logger.LogInformation("Searching Microsoft Learn for '{Query}' with locale '{Locale}'", query, locale);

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
                        maxResults = maxResults,
                        locale = locale  // Include locale for better localized content discovery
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
            // Include locale-aware headers if supported by the MCP server
            if (!string.IsNullOrEmpty(locale) && locale != "en-us")
            {
                httpRequest.Headers.AcceptLanguage.ParseAdd(locale.Replace("-", ","));
            }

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
    [Description("Searches Microsoft Learn documentation for specific learning phase and prepares content for potential translation")]
    public async Task<string> SearchMicrosoftDocsPhaseSpecificAsync(
        [Description("Search query")] string query,
        [Description("Learning phase (Foundation, Skill Building, Mastery)")] string phase,
        [Description("Max results")] int maxResults = 5,
        [Description("Target language for LLM translation (content from MCP will be in English)")] string targetLanguage = "en")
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

        _logger.LogInformation("Phase-specific search for '{Query}' enhanced to '{EnhancedQuery}' for phase '{Phase}' (English content returned for potential translation to {TargetLanguage})",
            query, enhancedQuery, phase, targetLanguage);

        // Always search in English locale but pass locale hint for LLM context
        var result = await SearchMicrosoftDocsAsync(enhancedQuery, maxResults, "en-us");

        // If target language is not English, enhance the result with translation metadata
        if (targetLanguage != "en" && !string.IsNullOrWhiteSpace(result))
        {
            try
            {
                var resultData = JsonSerializer.Deserialize<JsonElement>(result);
                var enhancedResult = new
                {
                    originalResult = resultData,
                    translationContext = new
                    {
                        targetLanguage = targetLanguage,
                        phase = phase,
                        requiresTranslation = true,
                        instructions = $"Content returned in English. LLM should translate titles and descriptions to {GetLanguageName(targetLanguage)} while preserving URLs and technical terms."
                    }
                };

                return JsonSerializer.Serialize(enhancedResult, _jsonOptions);
            }
            catch (JsonException)
            {
                // If parsing fails, return original result
                return result;
            }
        }

        return result;
    }

    private static string GetLanguageName(string languageCode)
    {
        return languageCode.ToLowerInvariant() switch
        {
            "es" => "Spanish",
            "fr" => "French",
            "de" => "German",
            "ja" => "Japanese",
            "pt" => "Portuguese",
            "zh" => "Chinese (Simplified)",
            "hi" => "Hindi",
            "ar" => "Arabic",
            "it" => "Italian",
            "nl" => "Dutch",
            "pl" => "Polish",
            "ru" => "Russian",
            "ko" => "Korean",
            _ => "English"
        };
    }

    [KernelFunction("search_microsoft_docs_learning_style")]
    [Description("Searches Microsoft Learn documentation optimized for specific learning styles with translation support")]
    public async Task<string> SearchMicrosoftDocsLearningStyleAsync(
        [Description("Search query")] string query,
        [Description("Learning style (visual, auditory, kinesthetic, reading)")] string learningStyle,
        [Description("Learning phase (Foundation, Skill Building, Mastery)")] string phase = "",
        [Description("Max results")] int maxResults = 8,
        [Description("Target language for LLM translation (content from MCP will be in English)")] string targetLanguage = "en")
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

        _logger.LogInformation("Learning style search for '{Query}' enhanced to '{EnhancedQuery}' for style '{LearningStyle}' and phase '{Phase}' (English content returned for potential translation to {TargetLanguage})",
            query, enhancedQuery, learningStyle, phase, targetLanguage);

        // Always search in English but provide translation context
        var result = await SearchMicrosoftDocsAsync(enhancedQuery, maxResults, "en-us");

        // If target language is not English, enhance the result with translation metadata
        if (targetLanguage != "en" && !string.IsNullOrWhiteSpace(result))
        {
            try
            {
                var resultData = JsonSerializer.Deserialize<JsonElement>(result);
                var enhancedResult = new
                {
                    originalResult = resultData,
                    translationContext = new
                    {
                        targetLanguage = targetLanguage,
                        learningStyle = learningStyle,
                        phase = phase,
                        requiresTranslation = true,
                        instructions = $"Content returned in English. LLM should translate titles and descriptions to {GetLanguageName(targetLanguage)} while preserving URLs, technical terms, and maintaining learning style focus on {learningStyle}."
                    }
                };

                return JsonSerializer.Serialize(enhancedResult, _jsonOptions);
            }
            catch (JsonException)
            {
                // If parsing fails, return original result
                return result;
            }
        }

        return result;
    }
}