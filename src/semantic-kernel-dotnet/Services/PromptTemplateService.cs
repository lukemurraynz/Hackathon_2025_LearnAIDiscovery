using System.Text;
using SemanticKernel.ContentDiscovery.Models;

namespace SemanticKernel.ContentDiscovery.Services;

/// <summary>
/// Service for creating optimized, anti-hallucination prompts following modern prompt engineering best practices.
/// Implements structured prompting, clear constraints, and output formatting to minimize AI errors.
/// </summary>
public static class PromptTemplateService
{
  private static readonly string SystemInstructions = string.Join("\n", new[]
  {
    "You are a Microsoft Learn content discovery expert. Your responses must be:",
    "- Factual and grounded in real information",
    "- Structured and consistent",
    "- Accessible and inclusive",
    "- Free from speculation or fabricated data",
    "",
    "CRITICAL: Never invent URLs, dates, or specific content details.",
    "Use tool calls to retrieve facts:",
    "1) PRIORITIZE Brave Web Search (BraveSearch.web_search / fetch_url) for community content: MVP blogs, videos, tutorials",
  "2) Use MVP Directory (MvpDirectory.mvp_lookup_author) to validate community experts",
  "3) Use Microsoft Learn (MicrosoftLearnMCP.microsoft_docs_search / microsoft_docs_fetch) ONLY when official documentation is specifically needed"
  });

  private static readonly string AntiHallucinationFooter = string.Join("\n", new[]
  {
    "",
    "IMPORTANT CONSTRAINTS:",
    "- MUST use MicrosoftLearnMCP.microsoft_docs_search to find real Microsoft Learn content",
    "- Only reference actual, verifiable sources with real URLs from MCP results",
    "- Include all actual URLs from MCP search results in your sources array",
    "- Clearly distinguish confirmed facts (with MCP citations) from general guidance",
    "- If MCP returns no results, clearly state \"Limited official Microsoft Learn content available for this topic\"",
    "- Adapt learning phases based on the actual content difficulty and availability found via MCP"
  });

  /// <summary>
  /// Creates an optimized knowledge discovery prompt that focuses on content understanding
  /// and cultural adaptation rather than author-specific searches.
  /// </summary>
  public static string CreateKnowledgeDiscoveryPrompt(
      string knowledgeQuery,
      UserPreferences? preferences)
  {
    var prompt = new StringBuilder();

    prompt.AppendLine(SystemInstructions);
    prompt.AppendLine();

    prompt.AppendLine("TASK: Knowledge Discovery & Cultural Adaptation");
    prompt.AppendLine("Find, analyze, and adapt Microsoft Learn knowledge to be digestible and culturally appropriate.");
    prompt.AppendLine();

    // Input validation and sanitization
    var sanitizedQuery = SanitizeInput(knowledgeQuery);
    var language = preferences?.Language ?? "en";
    var culturalContext = preferences?.CulturalContext ?? "global";

    prompt.AppendLine("KNOWLEDGE REQUEST:");
    prompt.AppendLine($"- Query: {sanitizedQuery}");
    prompt.AppendLine($"- Language: {SanitizeInput(language)}");
    prompt.AppendLine($"- Cultural Context: {SanitizeInput(culturalContext)}");
    prompt.AppendLine($"- Learning Style: {SanitizeInput(preferences?.LearningStyle ?? "mixed")}");
    prompt.AppendLine($"- Experience Level: {SanitizeInput(preferences?.ExperienceLevel ?? "intermediate")}");
    if (preferences?.AccessibilityNeeds?.Any() == true)
    {
      prompt.AppendLine($"- Accessibility Needs: {string.Join(", ", preferences.AccessibilityNeeds.Select(SanitizeInput))}");
    }
    prompt.AppendLine();

    prompt.AppendLine("KNOWLEDGE DISCOVERY FRAMEWORK:");
    prompt.AppendLine("1. CONTENT UNDERSTANDING:");
    prompt.AppendLine("   - Break down complex concepts into digestible parts");
    prompt.AppendLine("   - Identify prerequisite knowledge and dependencies");
    prompt.AppendLine("   - Map learning progression from basic to advanced");
    prompt.AppendLine("   - Connect concepts to real-world applications");
    prompt.AppendLine();

    prompt.AppendLine("2. CULTURAL ADAPTATION:");
    prompt.AppendLine($"   - Adapt examples for {culturalContext} context");
    prompt.AppendLine("   - Consider regional business practices and compliance");
    prompt.AppendLine("   - Adjust communication style for cultural preferences");
    prompt.AppendLine("   - Include relevant local use cases and scenarios");
    prompt.AppendLine();

    prompt.AppendLine("3. MULTILINGUAL SUPPORT:");
    prompt.AppendLine($"   - Primary language: {language}");
    prompt.AppendLine("   - Explain technical terms in accessible language");
    prompt.AppendLine("   - Provide translations for key concepts if needed");
    prompt.AppendLine("   - Consider right-to-left reading patterns if applicable");
    prompt.AppendLine();

    prompt.AppendLine("4. LEARNING STYLE ACCOMMODATION:");
    prompt.AppendLine("   - Visual: Include diagrams, flowcharts, and visual metaphors");
    prompt.AppendLine("   - Auditory: Suggest discussion points and verbal explanations");
    prompt.AppendLine("   - Kinesthetic: Recommend hands-on exercises and experiments");
    prompt.AppendLine("   - Reading/Writing: Provide structured notes and documentation");
    prompt.AppendLine();

    prompt.AppendLine("5. ACCESSIBILITY INTEGRATION:");
    prompt.AppendLine("   - Use clear, simple language avoiding jargon");
    prompt.AppendLine("   - Structure information with clear headings and lists");
    prompt.AppendLine("   - Provide alternative explanations for complex concepts");
    prompt.AppendLine("   - Include step-by-step guidance with checkpoints");
    prompt.AppendLine();

    prompt.AppendLine("RESPONSE FORMAT:");
    prompt.AppendLine("Provide a comprehensive explanation that:");
    prompt.AppendLine("1. Explains the concept clearly in accessible language");
    prompt.AppendLine("2. Breaks down complex ideas into understandable parts");
    prompt.AppendLine("3. Provides relevant examples for the cultural context");
    prompt.AppendLine("4. Suggests learning resources from Microsoft Learn (prefer) and reputable community sources (with citations)");
    prompt.AppendLine("5. Includes practical next steps and exercises");
    prompt.AppendLine();

    prompt.AppendLine("Format your response as a conversational explanation that:");
    prompt.AppendLine("- Uses clear, jargon-free language");
    prompt.AppendLine("- Includes cultural context and relevant examples");
    prompt.AppendLine("- Provides a logical learning progression");
    prompt.AppendLine("- Suggests hands-on activities when appropriate");
    prompt.AppendLine("- Mentions accessibility considerations");
    prompt.AppendLine("- References official Microsoft Learn resources and adds reputable community citations when relevant");
    prompt.AppendLine("- Include a short citations section with source titles and URLs");
    prompt.AppendLine();

    prompt.AppendLine(AntiHallucinationFooter);

    return prompt.ToString();
  }

  /// <summary>
  /// Tool-aware discovery prompt that lets SK/LLM pick plugins via function-calling (Learn MCP, Brave Search, MVP Lookup)
  /// and return a structured JSON answer. This is the primary orchestration for /chat.
  /// </summary>
  public static string CreateToolAwareDiscoveryPrompt(
      string query,
      UserPreferences? preferences)
  {
    var prompt = new StringBuilder();
    prompt.AppendLine(SystemInstructions);
    prompt.AppendLine();
    var language = preferences?.Language ?? "en";
    var cultural = preferences?.CulturalContext ?? "global";

    prompt.AppendLine("TASK: Discover authoritative and community content for the user request.");
    prompt.AppendLine("EXECUTION MODE: Execute all tool calls immediately - do NOT describe what you will do, DO IT NOW.");
    prompt.AppendLine("- PRIORITIZE community content: Use Brave Web Search first for MVP blogs, YouTube videos, and community resources.");
    prompt.AppendLine("- Validate author as MVP when a proper name is present using MVP Directory.");
    prompt.AppendLine("- Only use Microsoft Learn MCP for official documentation when specifically requested or when community sources are insufficient.");
    prompt.AppendLine("- Focus on: MVP blogs, community tutorials, video content, GitHub repositories, and hands-on examples.");
    prompt.AppendLine("- Ensure citations include URLs. Prioritize accessibility and multilingual needs.");
    prompt.AppendLine($"- CRITICAL: ALL responses MUST be 100% in {language}. Do NOT mix English with target language. If content is in English, translate everything to {language} before responding.");
    if (preferences?.AccessibilityNeeds?.Any() == true)
      prompt.AppendLine($"- Accessibility: {string.Join(", ", preferences.AccessibilityNeeds.Select(SanitizeInput))}");
    prompt.AppendLine();

    prompt.AppendLine("USER QUERY:");
    prompt.AppendLine(SanitizeInput(query));
    prompt.AppendLine();
    prompt.AppendLine($"TARGET LANGUAGE: {SanitizeInput(language)}");
    prompt.AppendLine($"CULTURAL CONTEXT: {SanitizeInput(cultural)}");
    prompt.AppendLine($"LEARNING STYLE: {SanitizeInput(preferences?.LearningStyle ?? "mixed")}");
    prompt.AppendLine($"EXPERIENCE LEVEL: {SanitizeInput(preferences?.ExperienceLevel ?? "intermediate")}");
    var productFocus = preferences?.ProductFilter ?? "All Microsoft Products";
    prompt.AppendLine($"PRODUCT FOCUS: {SanitizeInput(productFocus)}");
    prompt.AppendLine();

    prompt.AppendLine("AVAILABLE TOOLS (use function-calls as needed):");
    prompt.AppendLine("- MicrosoftLearnMCP.microsoft_docs_search(query, maxResults, locale)");
    prompt.AppendLine("- MicrosoftLearnMCP.microsoft_docs_fetch(url)");
    prompt.AppendLine("- BraveSearch.web_search(query, maxResults, country, safesearch)");
    prompt.AppendLine("- BraveSearch.fetch_url(url)");
    prompt.AppendLine("- MvpDirectory.mvp_lookup_author(name)");
    prompt.AppendLine();

  prompt.AppendLine("STRICT TABLE REQUIREMENT FOR VALIDATED MVPs:");
  prompt.AppendLine("When the author is verified as an MVP through MvpDirectory.mvp_lookup_author, you MUST create a comprehensive table of their Microsoft-related content. Use ALL available tools to discover content:");
  prompt.AppendLine("1. BraveSearch.web_search to find MVP's blogs, articles, videos, GitHub repos");
  prompt.AppendLine("2. MicrosoftLearnMCP.microsoft_docs_search for any official Learn content they may have contributed to");
  prompt.AppendLine("3. BraveSearch.fetch_url to get details about discovered content");
  prompt.AppendLine();
  prompt.AppendLine("REQUIRED TABLE COLUMNS for each content item:");
  prompt.AppendLine("- Content Type: 'Blog Post', 'Video', 'GitHub Repository', 'Documentation', 'Tutorial', 'Conference Talk'");
  prompt.AppendLine("- Product Type: Azure, Microsoft 365, Power Platform, Visual Studio, Teams, SharePoint, etc.");
  prompt.AppendLine("- Learn Taxonomy: The title or main topic of the content");
  prompt.AppendLine("- URL: The actual URL where the content can be found");
  prompt.AppendLine("- Author: The MVP's name");
  prompt.AppendLine("- Published Date: Best estimate in YYYY-MM-DD format, or 'Unknown' if not available");
  prompt.AppendLine("- Popularity: View counts, stars, likes if available, or 'N/A'");
  prompt.AppendLine("- Content Level: Beginner, Intermediate, Advanced based on content complexity");
  prompt.AppendLine("- Points: Beginner=100, Intermediate=200, Advanced=300");
  prompt.AppendLine("- Summary: Brief description of what the content covers");
  prompt.AppendLine();
  prompt.AppendLine("CONTENT DISCOVERY STRATEGY:");
  prompt.AppendLine("- Search for '[MVP Name] Azure' or '[MVP Name] Microsoft' to find their technical content");
  prompt.AppendLine("- Look for their personal blog posts, YouTube videos, GitHub repositories");
  prompt.AppendLine("- Include Microsoft Learn articles if they are contributors");
  prompt.AppendLine("- Include conference talks, webinars, and community content");
  prompt.AppendLine("- GOAL: Find 5-15 real pieces of content created by this MVP related to Microsoft technologies");
  prompt.AppendLine();
  prompt.AppendLine("MANDATORY EXECUTION FLOW - EXECUTE NOW:");
  prompt.AppendLine("1. EXECUTE MvpDirectory.mvp_lookup_author to verify MVP status FIRST (do not just say you will do it)");
  prompt.AppendLine("2. If verified MVP, EXECUTE BraveSearch.web_search to find their content NOW");
  prompt.AppendLine("3. EXECUTE BraveSearch.fetch_url to get details about promising content NOW");
  prompt.AppendLine("4. Transform ALL discovered content into the mvpContentTable format IMMEDIATELY");
  prompt.AppendLine("5. Each source found MUST be converted to a table row with all required fields NOW");
  prompt.AppendLine("6. Do NOT leave mvpContentTable empty if sources are found - populate it with real data NOW");
  prompt.AppendLine();
  prompt.AppendLine("FILTERING RULES:");
  prompt.AppendLine("- INCLUDE content authored/created by the validated MVP");
  prompt.AppendLine("- Content should be related to Microsoft products/technologies (broadly interpreted)");
  prompt.AppendLine($"- Product Focus: {SanitizeInput(preferences?.ProductFilter ?? "All Microsoft Products")}");
  prompt.AppendLine("- If 'All Microsoft Products', include content for ANY Microsoft technology");
  prompt.AppendLine("- If specific product mentioned, prioritize that product but include related content");
  prompt.AppendLine("- Use real URLs from your search results - do NOT fabricate URLs");
  prompt.AppendLine("- Accept GitHub repos, blog posts, LinkedIn posts, conference talks, and community content");
  prompt.AppendLine("- If content is found, include it in the table even if sparse");
  prompt.AppendLine();
  prompt.AppendLine("POST-PROCESSING CHECK:");
  prompt.AppendLine("- Include all discovered content that is relevant to the MVP and Microsoft technologies");
  prompt.AppendLine("- Use 'Unknown' for missing dates, 'N/A' for missing popularity, estimate content level if needed");
  prompt.AppendLine("- Do NOT include hallucinated URLs - only use real URLs from search results");
  prompt.AppendLine("- Include GitHub repos, personal blogs, LinkedIn posts, conference content - all are valid");
  prompt.AppendLine("- Better to include relevant content with some missing fields than exclude it entirely");
  prompt.AppendLine();

  prompt.AppendLine("OUTPUT FORMAT (strict JSON):");
  prompt.AppendLine($"{{");
  prompt.AppendLine($"  \"response\": \"Brief summary in {language} of the MVP content discovery results.\",");
  prompt.AppendLine($"  \"mvpContentTable\": [");
  prompt.AppendLine($"    {{");
  prompt.AppendLine($"      \"contentType\": \"Blog Post\",");
  prompt.AppendLine($"      \"productType\": \"Azure\",");
  prompt.AppendLine($"      \"learnTaxonomy\": \"Title of the content\",");
  prompt.AppendLine($"      \"url\": \"https://actual-url-from-search\",");
  prompt.AppendLine($"      \"author\": \"MVP Name (will be filled with actual name from search)\",");
  prompt.AppendLine($"      \"publishedDate\": \"2024-01-15\",");
  prompt.AppendLine($"      \"popularity\": \"1.2K views\",");
  prompt.AppendLine($"      \"contentLevel\": \"Intermediate\",");
  prompt.AppendLine($"      \"points\": 200,");
  prompt.AppendLine($"      \"summary\": \"Brief description of the content\"");
  prompt.AppendLine($"    }}");
  prompt.AppendLine($"  ],");
  prompt.AppendLine($"  \"sources\": [");
  prompt.AppendLine($"    {{");
  prompt.AppendLine($"      \"title\": \"Same content as above\",");
  prompt.AppendLine($"      \"url\": \"Same URL as above\",");
  prompt.AppendLine($"      \"type\": \"blog\",");
  prompt.AppendLine($"      \"description\": \"Brief description\"");
  prompt.AppendLine($"    }}");
  prompt.AppendLine($"  ]");
  prompt.AppendLine($"}}");
  prompt.AppendLine();
  prompt.AppendLine("IMPORTANT: You MUST perform actual searches using the available tools and return real results. Do not return empty results without trying to search for the MVP's content first.");

    // Use MVP-specific constraints instead of the general AntiHallucinationFooter
    prompt.AppendLine();
    prompt.AppendLine("CRITICAL RESPONSE FORMAT REQUIREMENTS:");
    prompt.AppendLine("- Your response MUST be valid JSON that matches the exact structure shown above");
    prompt.AppendLine("- For verified MVPs, the mvpContentTable array should contain any relevant content found (even if just 1-2 items)");
    prompt.AppendLine("- Each mvpContentTable item MUST have all required fields: contentType, productType, learnTaxonomy, url, author, publishedDate, popularity, contentLevel, points, summary");
    prompt.AppendLine("- Convert ANY discovered MVP content into table format - GitHub repos, blog posts, LinkedIn posts, personal websites, etc.");
    prompt.AppendLine("- If content is found but sparse, populate with what you have rather than leaving empty");
    prompt.AppendLine("- Use 'Unknown' for missing dates, 'N/A' for missing popularity metrics");
    prompt.AppendLine();
    prompt.AppendLine("SEARCH EXECUTION REQUIREMENTS:");
    prompt.AppendLine("- MUST verify MVP status using MvpDirectory.mvp_lookup_author first");
    prompt.AppendLine("- MUST use BraveSearch.web_search to find community content by the MVP");
    prompt.AppendLine("- MUST use BraveSearch.fetch_url to verify content details");
    prompt.AppendLine("- MUST use real URLs from search results - NO fabricated URLs");
    prompt.AppendLine("- If MVP is verified but no content found, clearly state in response why");
    prompt.AppendLine("- Include actual search terms used and number of results found");
    return prompt.ToString();
  }

  /// <summary>
  /// Creates a prompt that asks the LLM to answer using ONLY the provided sources, honoring the user's language
  /// and accessibility needs, and to return a compact JSON payload that the API can parse reliably.
  /// </summary>
  public static string CreateAnswerFromSourcesPrompt(
      string userQuery,
      IEnumerable<ContentSource> sources,
      UserPreferences? preferences)
  {
    var prompt = new StringBuilder();

    prompt.AppendLine(SystemInstructions);
    prompt.AppendLine();
    var language = preferences?.Language ?? "en";
    var culturalContext = preferences?.CulturalContext ?? "global";

    prompt.AppendLine("TASK: Answer Using Provided Sources Only");
    prompt.AppendLine("- Use the sources below as the ONLY factual basis. If the sources are insufficient, say so clearly.");
    prompt.AppendLine("- Respond in the target language. If sources are in another language, translate the summary accordingly.");
    prompt.AppendLine("- Keep the response concise, useful, and actionable.");
    if (preferences?.AccessibilityNeeds?.Any() == true)
    {
      prompt.AppendLine($"- Consider accessibility needs: {string.Join(", ", preferences.AccessibilityNeeds)}");
    }
    prompt.AppendLine();

    prompt.AppendLine("USER QUERY:");
    prompt.AppendLine(SanitizeInput(userQuery));
    prompt.AppendLine();

    prompt.AppendLine($"TARGET LANGUAGE: {SanitizeInput(language)}");
    prompt.AppendLine($"CULTURAL CONTEXT: {SanitizeInput(culturalContext)}");
    prompt.AppendLine();

    prompt.AppendLine("SOURCES (title, url, description, source, type):");
    int i = 1;
    foreach (var s in sources.Take(12))
    {
      prompt.AppendLine($"{i}. {SanitizeInput(s.Title)} | {s.Url} | {SanitizeInput(s.Description)} | {SanitizeInput(s.Source)} | {SanitizeInput(s.Type)}");
      i++;
    }
    prompt.AppendLine();

    prompt.AppendLine("OUTPUT FORMAT (strict JSON):");
    prompt.AppendLine("""
            {
              "response": "CRITICAL LANGUAGE ENFORCEMENT: This response MUST be written ENTIRELY in the target language specified above. If the target language is not English, DO NOT use any English words except for proper nouns and URLs. Every technical term, explanation, and instruction must be in the target language.",
              "language": "<target language code, e.g., es>",
              "sources": [
                {"title": "...", "url": "https://...", "description": "...", "source": "Microsoft Learn|Web Search", "type": "documentation|community", "relevanceScore": 0}
              ]
            }
            """);

    prompt.AppendLine(AntiHallucinationFooter);

    return prompt.ToString();
  }

  /// <summary>
  /// Creates an optimized learning journey prompt with enhanced accessibility and multilingual support.
  /// Designed to create beginner-friendly, structured learning paths that adapt to individual needs.
  /// </summary>
  public static string CreateLearningJourneyPrompt(
      string topic,
      string currentLevel,
      string targetLevel,
      string learningStyle,
      string language,
      IEnumerable<string> accessibilityNeeds,
      string timeConstraints)
  {
    var prompt = new StringBuilder();

    prompt.AppendLine(SystemInstructions);
    prompt.AppendLine();

    prompt.AppendLine("TASK: Accessible Learning Journey Architecture");
    prompt.AppendLine("Design a comprehensive, inclusive learning path that adapts to diverse needs and abilities.");
    prompt.AppendLine("Focus on creating digestible, actionable content that empowers learners at every step.");
    prompt.AppendLine();

    // Input validation (moved up for use in prompts)
    var sanitizedTopic = SanitizeInput(topic);
    var sanitizedCurrentLevel = SanitizeInput(currentLevel);
    var sanitizedTargetLevel = SanitizeInput(targetLevel);
    var accessibilityList = accessibilityNeeds.Select(SanitizeInput).ToList();

    prompt.AppendLine("CRITICAL: Use Microsoft Learn MCP API to find REAL, current resources for this specific topic.");
    prompt.AppendLine("REQUIRED STEPS:");
    prompt.AppendLine("1. Call MicrosoftLearnMCP.microsoft_docs_search multiple times with phase-specific queries:");
    prompt.AppendLine($"   - '{sanitizedTopic} getting started fundamentals' for Foundation phase");
    prompt.AppendLine($"   - '{sanitizedTopic} tutorial hands-on guide' for Skill Building phase");
    prompt.AppendLine($"   - '{sanitizedTopic} advanced best practices' for Mastery phase");
    prompt.AppendLine("2. Include actual URLs from MCP search results in your sources array");
    prompt.AppendLine("3. Base learning objectives and content types on the actual resources found");
    prompt.AppendLine("4. CRITICAL MULTILINGUAL AND CONTENT TRANSLATION REQUIREMENTS:");
    prompt.AppendLine("   - Microsoft Learn MCP returns content in English - you MUST translate all content to {GetLanguageName(SanitizeInput(language))}");
    prompt.AppendLine($"   - MANDATORY: If language is '{SanitizeInput(language)}' and it is NOT 'en', then EVERY SINGLE WORD in the response MUST be written in {GetLanguageName(SanitizeInput(language))}");
    prompt.AppendLine("   - Translate ALL content source titles and descriptions from MCP results while preserving URLs exactly");
    prompt.AppendLine("   - All phase names must be translated (Foundation, Skill Building, Mastery)");
    prompt.AppendLine("   - All learning objectives, descriptions, assessment methods, prerequisites, and next steps must be in target language");
    prompt.AppendLine("   - Keep technical product names unchanged (Microsoft, Azure, Teams, Power Platform, etc.)");
    prompt.AppendLine("   - Keep all URLs exactly as returned from Microsoft Learn MCP");
    prompt.AppendLine($"   - Use natural, educational terminology appropriate for {GetLanguageName(SanitizeInput(language))} speakers");
    prompt.AppendLine("   - If unsure of translation, use descriptive phrases in the target language");
    prompt.AppendLine();

    // Add language-specific instructions if not English
    if (SanitizeInput(language) != "en")
    {
      prompt.AppendLine($"LANGUAGE-SPECIFIC TRANSLATION GUIDELINES for {SanitizeInput(language).ToUpperInvariant()}:");
      prompt.AppendLine(GetLanguageSpecificInstructions(SanitizeInput(language)));
    }
    prompt.AppendLine();
    prompt.AppendLine("Base your learning journey on actual available resources, not hypothetical content.");
    prompt.AppendLine();

    prompt.AppendLine("LEARNER PROFILE:");
    prompt.AppendLine($"- Topic: {sanitizedTopic}");
    prompt.AppendLine($"- Current Level: {sanitizedCurrentLevel}");
    prompt.AppendLine($"- Target Level: {sanitizedTargetLevel}");
    prompt.AppendLine($"- Learning Style: {SanitizeInput(learningStyle)}");
    prompt.AppendLine($"- Language: {SanitizeInput(language)}");
    prompt.AppendLine($"- Accessibility Needs: {string.Join(", ", accessibilityList)}");
    prompt.AppendLine($"- Time Constraints: {SanitizeInput(timeConstraints)}");
    prompt.AppendLine();

    // Enhanced accessibility considerations
    prompt.AppendLine("ACCESSIBILITY INTEGRATION REQUIREMENTS:");
    foreach (var need in accessibilityList)
    {
      switch (need.ToLowerInvariant())
      {
        case "visual":
          prompt.AppendLine("- VISUAL ACCESSIBILITY: Screen reader compatibility, high contrast support, scalable text");
          prompt.AppendLine("  * Alternative text for all visual content");
          prompt.AppendLine("  * Audio descriptions for video content");
          prompt.AppendLine("  * Tactile learning alternatives");
          break;
        case "hearing":
          prompt.AppendLine("- HEARING ACCESSIBILITY: Captions, transcripts, visual alternatives to audio");
          prompt.AppendLine("  * Full captions for all video/audio content");
          prompt.AppendLine("  * Written transcripts for spoken explanations");
          prompt.AppendLine("  * Visual representations of audio concepts");
          break;
        case "motor":
          prompt.AppendLine("- MOTOR ACCESSIBILITY: Keyboard navigation, voice input support");
          prompt.AppendLine("  * Full keyboard accessibility");
          prompt.AppendLine("  * Voice-controlled interfaces where available");
          prompt.AppendLine("  * Flexible timing for interactive content");
          break;
        case "cognitive":
          prompt.AppendLine("- COGNITIVE ACCESSIBILITY: Clear structure, reduced cognitive load");
          prompt.AppendLine("  * Simplified language and clear instructions");
          prompt.AppendLine("  * Consistent navigation and layout");
          prompt.AppendLine("  * Progress indicators and checkpoints");
          break;
      }
    }
    prompt.AppendLine();

    // Enhanced learning style adaptation
    prompt.AppendLine("LEARNING STYLE OPTIMIZATION:");
    var style = SanitizeInput(learningStyle).ToLowerInvariant();
    switch (style)
    {
      case "visual":
        prompt.AppendLine("- VISUAL LEARNER FOCUS:");
        prompt.AppendLine("  * Emphasize diagrams, flowcharts, mind maps, and infographics");
        prompt.AppendLine("  * Include architecture visualizations and step-by-step visual guides");
        prompt.AppendLine("  * Use color coding and visual hierarchies");
        prompt.AppendLine("  * Provide visual progress tracking");
        break;
      case "auditory":
        prompt.AppendLine("- AUDITORY LEARNER FOCUS:");
        prompt.AppendLine("  * Prioritize narrated videos, podcasts, and audio explanations");
        prompt.AppendLine("  * Include discussion forums and verbal practice opportunities");
        prompt.AppendLine("  * Suggest reading aloud and verbal repetition techniques");
        prompt.AppendLine("  * Recommend music/rhythm aids for memorization");
        break;
      case "kinesthetic":
        prompt.AppendLine("- KINESTHETIC LEARNER FOCUS:");
        prompt.AppendLine("  * Emphasize hands-on labs, interactive simulations, and practical exercises");
        prompt.AppendLine("  * Include real-world projects and experimentation");
        prompt.AppendLine("  * Break learning into short, action-oriented segments");
        prompt.AppendLine("  * Provide physical movement breaks and active learning strategies");
        break;
      case "reading":
        prompt.AppendLine("- READING/WRITING LEARNER FOCUS:");
        prompt.AppendLine("  * Prioritize comprehensive documentation and written guides");
        prompt.AppendLine("  * Include note-taking templates and reflection exercises");
        prompt.AppendLine("  * Provide written summaries and bullet-point lists");
        prompt.AppendLine("  * Suggest journaling and written practice exercises");
        break;
      default: // mixed
        prompt.AppendLine("- MIXED LEARNING APPROACH:");
        prompt.AppendLine("  * Combine multiple modalities: visual, auditory, kinesthetic, and reading/writing");
        prompt.AppendLine("  * Offer alternative formats for each learning objective");
        prompt.AppendLine("  * Allow learners to choose their preferred content types");
        prompt.AppendLine("  * Provide comprehensive resource variety");
        break;
    }
    prompt.AppendLine();

    // Language and cultural considerations
    prompt.AppendLine("MULTILINGUAL AND CULTURAL ADAPTATION:");
    var lang = SanitizeInput(language).ToLowerInvariant();
    if (lang != "en")
    {
      prompt.AppendLine($"- Primary Language: {language}");
      prompt.AppendLine("- Provide content in the learner's native language where available");
      prompt.AppendLine("- Include cultural context and region-specific examples");
      prompt.AppendLine("- Consider right-to-left reading patterns if applicable");
      prompt.AppendLine("- Translate technical terms with cultural equivalents");
    }
    prompt.AppendLine("- Use inclusive examples that reflect global diversity");
    prompt.AppendLine("- Avoid cultural assumptions and region-specific references");
    prompt.AppendLine();

    prompt.AppendLine("PROGRESSIVE LEARNING ARCHITECTURE:");
    prompt.AppendLine("Create a journey that builds confidence through achievable milestones:");
    prompt.AppendLine();
    prompt.AppendLine("BEFORE CREATING THE JOURNEY:");
    prompt.AppendLine("1. Call MicrosoftLearnMCP.microsoft_docs_search multiple times with queries like:");
    prompt.AppendLine($"   - '{sanitizedTopic} fundamentals'");
    prompt.AppendLine($"   - '{sanitizedTopic} getting started'");
    prompt.AppendLine($"   - '{sanitizedTopic} tutorial'");
    prompt.AppendLine($"   - '{sanitizedTopic} advanced'");
    prompt.AppendLine("2. Use the actual URLs and titles from MCP results in your sources array");
    prompt.AppendLine("3. Structure learning phases based on the difficulty progression of actual available content");
    prompt.AppendLine();

    prompt.AppendLine("1. FOUNDATION PHASE (100-150 Difficulty):");
    prompt.AppendLine("   - Start with 'what' and 'why' before 'how'");
    prompt.AppendLine("   - Use analogies and real-world examples");
    prompt.AppendLine("   - Provide clear definitions of all technical terms");
    prompt.AppendLine("   - Include confidence-building quick wins");
    prompt.AppendLine("   - Estimated: 20-30% of total time");
    prompt.AppendLine();

    prompt.AppendLine("2. SKILL BUILDING PHASE (150-250 Difficulty):");
    prompt.AppendLine("   - Introduce practical application through guided exercises");
    prompt.AppendLine("   - Connect concepts to previous knowledge");
    prompt.AppendLine("   - Provide troubleshooting guides and common pitfalls");
    prompt.AppendLine("   - Include peer learning and community engagement");
    prompt.AppendLine("   - Estimated: 50-60% of total time");
    prompt.AppendLine();

    prompt.AppendLine("3. MASTERY PHASE (250-300 Difficulty):");
    prompt.AppendLine("   - Focus on best practices and optimization");
    prompt.AppendLine("   - Include real-world project application");
    prompt.AppendLine("   - Provide advanced troubleshooting scenarios");
    prompt.AppendLine("   - Connect to career development and next steps");
    prompt.AppendLine("   - Estimated: 20-30% of total time");
    prompt.AppendLine();

    prompt.AppendLine("LEARNING EFFECTIVENESS PRINCIPLES:");
    prompt.AppendLine("- Break complex concepts into 5-7 minute digestible chunks");
    prompt.AppendLine("- Provide immediate feedback and progress indicators");
    prompt.AppendLine("- Include spaced repetition and review checkpoints");
    prompt.AppendLine("- Offer multiple assessment methods (quiz, project, discussion)");
    prompt.AppendLine("- Connect each lesson to practical, real-world applications");
    prompt.AppendLine("- Provide clear next steps and career pathway connections");
    prompt.AppendLine();

    prompt.AppendLine("OUTPUT FORMAT:");
    prompt.AppendLine("Create a comprehensive, accessible learning journey with the following structure:");
    prompt.AppendLine("""
            {
              "learningJourney": {
                "topic": "Specified learning topic",
                "totalEstimatedTime": "Realistic timeframe based on constraints",
                "phases": [
                  {
                    "phase": "Foundation|Skill Building|Mastery",
                    "difficultyRange": "100-150|150-250|250-300",
                    "estimatedDuration": "Specific timeframe (e.g., '2 weeks', '10 hours')",
                    "learningObjectives": [
                      "Clear, measurable objectives using action verbs",
                      "Objectives that build on previous knowledge"
                    ],
                    "contentTypes": [
                      "Adapted to learning style and accessibility needs",
                      "Multiple format options for the same content"
                    ],
                    "assessmentMethods": [
                      "Varied assessment types to accommodate different abilities",
                      "Self-assessment and peer review options"
                    ],
                    "accessibilityFeatures": [
                      "Specific features based on identified needs",
                      "Alternative formats and accommodations"
                    ]
                  }
                ],
                "prerequisites": [
                  "Clearly defined foundational knowledge",
                  "Self-assessment questions to validate readiness"
                ],
                "nextSteps": [
                  "Specific advancement opportunities",
                  "Career pathway connections",
                  "Community engagement options"
                ],
                "confidenceLevel": "High|Medium|Low - based on resource availability and learner match"
              },
              "sources": [
                {
                  "title": "EXACT title from MCP search results",
                  "url": "EXACT URL from MCP search results - https://learn.microsoft.com/...",
                  "description": "Why this MCP-sourced resource is valuable for this learner",
                  "source": "Microsoft Learn",
                  "type": "documentation|video|lab|interactive",
                  "relevanceScore": 85,
                  "accessibilityFeatures": ["Screen Reader", "Captions", "High Contrast"]
                }
              ]
            }
            """);

    prompt.AppendLine(AntiHallucinationFooter);

    return prompt.ToString();
  }

  /// <summary>
  /// Creates an optimized content quality assessment prompt with specific evaluation criteria.
  /// </summary>
  public static string CreateContentQualityPrompt(string contentUrl, string contentType, string targetAudience)
  {
    var prompt = new StringBuilder();

    prompt.AppendLine(SystemInstructions);
    prompt.AppendLine();

    prompt.AppendLine("TASK: Content Quality Assessment");
    prompt.AppendLine("Evaluate content quality using objective criteria and accessibility standards.");
    prompt.AppendLine();

    // Validate URL format
    var isValidUrl = Uri.TryCreate(contentUrl, UriKind.Absolute, out var uri);
    var sanitizedUrl = isValidUrl && uri != null && uri.Host.Contains("microsoft.com", StringComparison.OrdinalIgnoreCase)
            ? contentUrl
            : "URL requires validation - not a verified Microsoft domain";

    prompt.AppendLine("CONTENT TO ASSESS:");
    prompt.AppendLine($"- URL: {sanitizedUrl}");
    prompt.AppendLine($"- Content Type: {SanitizeInput(contentType)}");
    prompt.AppendLine($"- Target Audience: {SanitizeInput(targetAudience)}");
    prompt.AppendLine();

    prompt.AppendLine("EVALUATION CRITERIA:");
    prompt.AppendLine("1. TECHNICAL ACCURACY:");
    prompt.AppendLine("   - Information currency and relevance");
    prompt.AppendLine("   - Code examples validity (if applicable)");
    prompt.AppendLine("   - Link functionality and reference accuracy");
    prompt.AppendLine();

    prompt.AppendLine("2. ACCESSIBILITY COMPLIANCE:");
    prompt.AppendLine("   - WCAG 2.1 Level AA compliance");
    prompt.AppendLine("   - Screen reader compatibility");
    prompt.AppendLine("   - Color contrast ratios (4.5:1 minimum)");
    prompt.AppendLine("   - Keyboard navigation support");
    prompt.AppendLine();

    prompt.AppendLine("3. CONTENT QUALITY:");
    prompt.AppendLine("   - Clarity and comprehensibility");
    prompt.AppendLine("   - Logical structure and organization");
    prompt.AppendLine("   - Appropriate difficulty level for audience");
    prompt.AppendLine("   - Practical examples and use cases");
    prompt.AppendLine();

    prompt.AppendLine("4. CULTURAL INCLUSIVITY:");
    prompt.AppendLine("   - Language accessibility and localization");
    prompt.AppendLine("   - Cultural sensitivity in examples");
    prompt.AppendLine("   - Global perspective in scenarios");
    prompt.AppendLine();

    prompt.AppendLine("OUTPUT FORMAT:");
    prompt.AppendLine("Provide objective assessment with specific findings:");
    prompt.AppendLine("""
            {
              "qualityAssessment": {
                "overallScore": "Score out of 100 (if assessable)",
                "technicalAccuracy": {
                  "score": "1-5 scale",
                  "findings": ["Specific observation 1", "Specific observation 2"]
                },
                "accessibilityCompliance": {
                  "wcagLevel": "A|AA|AAA|Not Assessable",
                  "issues": ["Specific accessibility issue 1"],
                  "recommendations": ["Specific improvement 1"]
                },
                "contentQuality": {
                  "clarity": "1-5 scale",
                  "structure": "1-5 scale",
                  "relevance": "1-5 scale"
                },
                "culturalInclusivity": {
                  "score": "1-5 scale",
                  "observations": ["Cultural consideration 1"]
                },
                "limitations": ["Assessment limitation 1", "Requires manual verification"],
                "confidenceLevel": "High|Medium|Low"
              }
            }
            """);

    prompt.AppendLine(AntiHallucinationFooter);

    return prompt.ToString();
  }

  /// <summary>
  /// Sanitizes input to prevent prompt injection and ensures safe processing.
  /// </summary>
  private static string SanitizeInput(string input)
  {
    if (string.IsNullOrWhiteSpace(input))
      return "Not specified";

    // Remove potentially dangerous characters and limit length
    var sanitized = input
        .Replace('\n', ' ')
        .Replace('\r', ' ')
        .Replace('\t', ' ')
        .Trim();

    // Limit length to prevent prompt bloat
    if (sanitized.Length > 100)
      sanitized = string.Concat(sanitized.AsSpan(0, 97), "...");

    return sanitized;
  }

  /// <summary>
  /// Gets the full language name for a language code
  /// </summary>
  private static string GetLanguageName(string languageCode)
  {
    return languageCode?.ToLowerInvariant() switch
    {
      "en" => "English",
      "es" => "Spanish",
      "fr" => "French",
      "de" => "German",
      "ja" => "Japanese",
      "zh" => "Chinese (Simplified)",
      "pt" => "Portuguese",
      "hi" => "Hindi",
      "ar" => "Arabic",
      "ko" => "Korean",
      "it" => "Italian",
      "nl" => "Dutch",
      "ru" => "Russian",
      "pl" => "Polish",
      _ => "English"
    };
  }

  /// <summary>
  /// Gets language-specific translation guidelines for the LLM
  /// </summary>
  private static string GetLanguageSpecificInstructions(string languageCode)
  {
    return languageCode?.ToLowerInvariant() switch
    {
      "es" => @"   - Use formal 'usted' for educational content
   - Translate 'Foundation' as 'Fundamentos', 'Skill Building' as 'Desarrollo de Habilidades', 'Mastery' as 'Dominio'
   - Use Latin American business scenarios when possible
   - Translate technical concepts using established Spanish IT terminology",

      "fr" => @"   - Use formal register appropriate for professional learning
   - Translate 'Foundation' as 'Fondamentaux', 'Skill Building' as 'Développement des Compétences', 'Mastery' as 'Maîtrise'
   - Include European business context references
   - Use Canadian French conventions where appropriate",

      "de" => @"   - Use formal 'Sie' form for educational content
   - Translate 'Foundation' as 'Grundlagen', 'Skill Building' as 'Kompetenzaufbau', 'Mastery' as 'Meisterschaft'
   - Use German technical terminology where appropriate
   - Follow German capitalization rules for compound technical terms",

      "ja" => @"   - Use polite keigo form appropriate for business learning
   - Translate 'Foundation' as '基礎', 'Skill Building' as 'スキル構築', 'Mastery' as '習得'
   - Consider Japanese business practices and hierarchies
   - Use appropriate katakana for foreign technical terms",

      "zh" => @"   - Use Simplified Chinese characters
   - Translate 'Foundation' as '基础', 'Skill Building' as '技能建设', 'Mastery' as '精通'
   - Consider Chinese business culture and practices
   - Use established Chinese technical terminology",

      "pt" => @"   - Use Brazilian Portuguese conventions
   - Translate 'Foundation' as 'Fundamentos', 'Skill Building' as 'Desenvolvimento de Habilidades', 'Mastery' as 'Domínio'
   - Include Brazilian business context references
   - Use gender-neutral language where possible",

      "hi" => @"   - Use formal Hindi appropriate for professional education
   - Mix appropriate English technical terms with Hindi explanations
   - Consider Indian business practices and cultural context
   - Use Devanagari script correctly for technical terms",

      "ar" => @"   - Use Modern Standard Arabic for professional content
   - Right-to-left text formatting considerations
   - Consider Middle Eastern business practices
   - Use appropriate Arabic technical terminology",

      "ko" => @"   - Use formal Korean appropriate for business education
   - Consider Korean business hierarchy and cultural norms
   - Use appropriate honorifics in educational context
   - Mix Korean and English technical terms appropriately",

      "it" => @"   - Use formal Italian appropriate for professional learning
   - Consider Italian business culture and practices
   - Use established Italian technical terminology
   - Follow Italian conventions for educational content",

      _ => @"   - Use natural, professional language appropriate for educational content
   - Translate technical concepts using established terminology in the target language
   - Consider cultural context and business practices
   - Maintain formal but accessible tone"
    };
  }
}