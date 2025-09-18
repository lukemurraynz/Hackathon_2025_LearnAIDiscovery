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

            // Set a reasonable timeout for MCP calls
            _httpClient.Timeout = TimeSpan.FromSeconds(30);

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
                
                // Return mock data for development/demo purposes
                var mockData = CreateMockSearchResponse(query, maxResults, locale);
                return JsonSerializer.Serialize(mockData, _jsonOptions);
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "MCP server unavailable for '{Query}', providing mock data", query);
            
            // Return mock data when server is unavailable
            var mockData = CreateMockSearchResponse(query, maxResults, locale);
            return JsonSerializer.Serialize(mockData, _jsonOptions);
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

    /// <summary>
    /// Creates mock search response for development/demo purposes when MCP server is unavailable
    /// </summary>
    private static object CreateMockSearchResponse(string query, int maxResults, string locale)
    {
        var language = locale.Split('-')[0].ToLowerInvariant();
        var topicLower = query.ToLowerInvariant();
        
        // Create language-specific mock data based on the query topic
        var mockResults = new List<object>();
        
        if (topicLower.Contains("azure"))
        {
            mockResults.Add(new
            {
                title = language switch
                {
                    "fr" => "Introduction à Azure - Concepts de base",
                    "es" => "Introducción a Azure - Conceptos básicos", 
                    "de" => "Einführung in Azure - Grundkonzepte",
                    "ja" => "Azure 入門 - 基本概念",
                    _ => "Introduction to Azure - Core Concepts"
                },
                url = $"https://docs.microsoft.com/{locale}/azure/overview/",
                description = language switch
                {
                    "fr" => "Apprenez les concepts fondamentaux d'Azure et commencez votre parcours cloud.",
                    "es" => "Aprende los conceptos fundamentales de Azure y comienza tu viaje en la nube.",
                    "de" => "Lernen Sie die grundlegenden Azure-Konzepte und beginnen Sie Ihre Cloud-Reise.",
                    "ja" => "Azure の基本概念を学び、クラウド ジャーニーを開始します。",
                    _ => "Learn the fundamental concepts of Azure and start your cloud journey."
                }
            });
            
            if (topicLower.Contains("function"))
            {
                mockResults.Add(new
                {
                    title = language switch
                    {
                        "fr" => "Guide Azure Functions - Développement serverless",
                        "es" => "Guía de Azure Functions - Desarrollo sin servidor",
                        "de" => "Azure Functions Leitfaden - Serverless Entwicklung",
                        "ja" => "Azure Functions ガイド - サーバーレス開発",
                        _ => "Azure Functions Guide - Serverless Development"
                    },
                    url = $"https://docs.microsoft.com/{locale}/azure/azure-functions/",
                    description = language switch
                    {
                        "fr" => "Développez des applications serverless avec Azure Functions. Tutoriel complet avec exemples.",
                        "es" => "Desarrolla aplicaciones sin servidor con Azure Functions. Tutorial completo con ejemplos.",
                        "de" => "Entwickeln Sie serverlose Anwendungen mit Azure Functions. Vollständiges Tutorial mit Beispielen.",
                        "ja" => "Azure Functions でサーバーレス アプリケーションを開発します。例を含む完全なチュートリアル。",
                        _ => "Develop serverless applications with Azure Functions. Complete tutorial with examples."
                    }
                });
            }
        }
        
        // Add general learning resources
        mockResults.Add(new
        {
            title = language switch
            {
                "fr" => "Microsoft Learn - Parcours d'apprentissage",
                "es" => "Microsoft Learn - Rutas de aprendizaje",
                "de" => "Microsoft Learn - Lernpfade", 
                "ja" => "Microsoft Learn - 学習パス",
                _ => "Microsoft Learn - Learning Paths"
            },
            url = $"https://docs.microsoft.com/{locale}/learn/",
            description = language switch
            {
                "fr" => "Explorez les parcours d'apprentissage Microsoft Learn adaptés à votre niveau.",
                "es" => "Explora las rutas de aprendizaje de Microsoft Learn adaptadas a tu nivel.",
                "de" => "Erkunden Sie Microsoft Learn-Lernpfade, die auf Ihr Niveau zugeschnitten sind.",
                "ja" => "あなたのレベルに合わせた Microsoft Learn のラーニング パスを探索します。",
                _ => "Explore Microsoft Learn learning paths tailored to your level."
            }
        });

        // Limit to requested maxResults
        if (mockResults.Count > maxResults)
        {
            mockResults = mockResults.Take(maxResults).ToList();
        }

        return new
        {
            success = true,
            query = query,
            locale = locale,
            isMockData = true,
            results = mockResults,
            message = language switch
            {
                "fr" => "Données d'exemple - Le serveur MCP n'est pas disponible",
                "es" => "Datos de ejemplo - El servidor MCP no está disponible",
                "de" => "Beispieldaten - MCP-Server nicht verfügbar",
                "ja" => "サンプル データ - MCP サーバーが利用できません",
                _ => "Sample data - MCP server unavailable"
            }
        };
    }
}