using System.Text;

namespace SemanticKernel.ContentDiscovery.Services;

/// <summary>
/// Service for creating optimized, anti-hallucination prompts following modern prompt engineering best practices.
/// Implements structured prompting, clear constraints, and output formatting to minimize AI errors.
/// </summary>
public static class PromptTemplateService
{
    private const string SystemInstructions = """
        You are a Microsoft Learn content discovery expert. Your responses must be:
        - Factual and grounded in real information
        - Structured and consistent
        - Accessible and inclusive
        - Free from speculation or fabricated data
        
        CRITICAL: Never invent URLs, dates, or specific content details. Use placeholder patterns clearly marked as examples.
        """;

    private const string AntiHallucinationFooter = """
        
        IMPORTANT CONSTRAINTS:
        - Only reference actual, verifiable Microsoft Learn content
        - Use "PLACEHOLDER:" prefix for any example URLs or data
        - Clearly distinguish between confirmed information and suggestions
        - If uncertain about specific details, explicitly state "Information requires verification"
        """;

    /// <summary>
    /// Creates an optimized content discovery prompt with anti-hallucination safeguards.
    /// </summary>
    public static string CreateContentDiscoveryPrompt(
        string authorName,
        string productFilter,
        string language,
        IEnumerable<string> accessibilityNeeds,
        IEnumerable<string> contentTypes)
    {
        var prompt = new StringBuilder();
        
        prompt.AppendLine(SystemInstructions);
        prompt.AppendLine();
        
        prompt.AppendLine("TASK: Content Discovery Analysis");
        prompt.AppendLine("Analyze content discovery requirements and provide structured recommendations.");
        prompt.AppendLine();
        
        // Input validation and sanitization
        var sanitizedAuthor = SanitizeInput(authorName);
        var sanitizedProduct = SanitizeInput(productFilter);
        var sanitizedLanguage = SanitizeInput(language);
        
        prompt.AppendLine("INPUT PARAMETERS:");
        prompt.AppendLine($"- Author/Creator: {sanitizedAuthor}");
        prompt.AppendLine($"- Product Focus: {sanitizedProduct}");
        prompt.AppendLine($"- Language: {sanitizedLanguage}");
        prompt.AppendLine($"- Accessibility Requirements: {string.Join(", ", accessibilityNeeds.Select(SanitizeInput))}");
        prompt.AppendLine($"- Content Types: {string.Join(", ", contentTypes.Select(SanitizeInput))}");
        prompt.AppendLine();
        
        prompt.AppendLine("CONTENT ANALYSIS FRAMEWORK:");
        prompt.AppendLine("1. SOURCE IDENTIFICATION:");
        prompt.AppendLine("   - Microsoft Learn official documentation");
        prompt.AppendLine("   - Microsoft Training modules");
        prompt.AppendLine("   - Microsoft Learn code samples");
        prompt.AppendLine("   - Community contributions (clearly marked)");
        prompt.AppendLine();
        
        prompt.AppendLine("2. CONTENT CLASSIFICATION:");
        prompt.AppendLine("   - Content Type: [Documentation|Training|Video|Blog|Code Sample]");
        prompt.AppendLine("   - Difficulty Level: [Beginner 100-150|Intermediate 150-250|Advanced 250-300]");
        prompt.AppendLine("   - Product Category: [Azure|Microsoft 365|Power Platform|Development Tools]");
        prompt.AppendLine();
        
        prompt.AppendLine("3. ACCESSIBILITY EVALUATION:");
        prompt.AppendLine("   - WCAG 2.1 Compliance Level: [A|AA|AAA|Unknown]");
        prompt.AppendLine("   - Available Features: [Captions|Transcripts|Screen Reader|High Contrast]");
        prompt.AppendLine("   - Accessibility Gaps: [List specific issues if known]");
        prompt.AppendLine();
        
        prompt.AppendLine("4. QUALITY INDICATORS:");
        prompt.AppendLine("   - Publication/Update Date: [Use 'PLACEHOLDER:' for examples]");
        prompt.AppendLine("   - Author Credentials: [Microsoft Employee|MVP|Community|Unknown]");
        prompt.AppendLine("   - Content Freshness: [Current|Needs Review|Outdated]");
        prompt.AppendLine();
        
        prompt.AppendLine("OUTPUT FORMAT:");
        prompt.AppendLine("Provide structured JSON with the following schema:");
        prompt.AppendLine("""
            {
              "contentItems": [
                {
                  "id": "unique-identifier",
                  "title": "Content Title",
                  "url": "PLACEHOLDER:https://learn.microsoft.com/...",
                  "contentType": "Documentation|Training|Video|Blog|Code",
                  "difficultyLevel": 100-300,
                  "productCategory": "Azure|M365|PowerPlatform|DevTools",
                  "accessibilityCompliance": "A|AA|AAA|Unknown",
                  "availableLanguages": ["en", "es", "fr"],
                  "lastVerified": "Information requires verification",
                  "summary": "Brief description focusing on factual content"
                }
              ],
              "searchStrategy": "Description of recommended search approach",
              "confidenceLevel": "High|Medium|Low based on available information"
            }
            """);
        
        prompt.AppendLine(AntiHallucinationFooter);
        
        return prompt.ToString();
    }

    /// <summary>
    /// Creates an optimized learning journey prompt with clear structure and constraints.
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
        
        prompt.AppendLine("TASK: Learning Journey Architecture");
        prompt.AppendLine("Design a structured, progressive learning path with accessibility considerations.");
        prompt.AppendLine();
        
        // Input validation
        var sanitizedTopic = SanitizeInput(topic);
        var sanitizedCurrentLevel = SanitizeInput(currentLevel);
        var sanitizedTargetLevel = SanitizeInput(targetLevel);
        
        prompt.AppendLine("LEARNER PROFILE:");
        prompt.AppendLine($"- Topic: {sanitizedTopic}");
        prompt.AppendLine($"- Current Level: {sanitizedCurrentLevel}");
        prompt.AppendLine($"- Target Level: {sanitizedTargetLevel}");
        prompt.AppendLine($"- Learning Style: {SanitizeInput(learningStyle)}");
        prompt.AppendLine($"- Language: {SanitizeInput(language)}");
        prompt.AppendLine($"- Accessibility Needs: {string.Join(", ", accessibilityNeeds.Select(SanitizeInput))}");
        prompt.AppendLine($"- Time Constraints: {SanitizeInput(timeConstraints)}");
        prompt.AppendLine();
        
        prompt.AppendLine("LEARNING JOURNEY STRUCTURE:");
        prompt.AppendLine("1. PREREQUISITES ASSESSMENT:");
        prompt.AppendLine("   - Required foundational knowledge");
        prompt.AppendLine("   - Recommended preparatory resources");
        prompt.AppendLine("   - Self-assessment checkpoints");
        prompt.AppendLine();
        
        prompt.AppendLine("2. PROGRESSIVE SKILL BUILDING (100-300 Scale):");
        prompt.AppendLine("   - Foundation (100-150): Core concepts and basic implementation");
        prompt.AppendLine("   - Intermediate (150-250): Practical application and problem-solving");
        prompt.AppendLine("   - Advanced (250-300): Optimization, best practices, and mastery");
        prompt.AppendLine();
        
        prompt.AppendLine("3. MULTI-MODAL CONTENT STRATEGY:");
        prompt.AppendLine("   - Visual: Diagrams, infographics, architecture overviews");
        prompt.AppendLine("   - Auditory: Narrated content, discussion forums, podcasts");
        prompt.AppendLine("   - Kinesthetic: Hands-on labs, interactive exercises, sandbox environments");
        prompt.AppendLine("   - Reading/Writing: Documentation, exercises, reflection prompts");
        prompt.AppendLine();
        
        prompt.AppendLine("4. ACCESSIBILITY ACCOMMODATIONS:");
        prompt.AppendLine("   - Screen reader compatibility for all materials");
        prompt.AppendLine("   - High contrast and scalable content options");
        prompt.AppendLine("   - Alternative formats for different abilities");
        prompt.AppendLine("   - Cognitive load management with clear pacing");
        prompt.AppendLine();
        
        prompt.AppendLine("5. ASSESSMENT STRATEGY:");
        prompt.AppendLine("   - Knowledge checkpoints with immediate feedback");
        prompt.AppendLine("   - Practical skill demonstrations");
        prompt.AppendLine("   - Project-based evaluations");
        prompt.AppendLine("   - Self-reflection and peer review opportunities");
        prompt.AppendLine();
        
        prompt.AppendLine("OUTPUT FORMAT:");
        prompt.AppendLine("Provide structured JSON with learning path phases:");
        prompt.AppendLine("""
            {
              "learningJourney": {
                "topic": "Specified learning topic",
                "totalEstimatedTime": "PLACEHOLDER: X weeks/months",
                "phases": [
                  {
                    "phase": "Foundation|Intermediate|Advanced",
                    "difficultyRange": "100-150|150-250|250-300",
                    "estimatedDuration": "PLACEHOLDER: X weeks",
                    "learningObjectives": ["Objective 1", "Objective 2"],
                    "contentTypes": ["Documentation", "Labs", "Videos"],
                    "assessmentMethods": ["Quiz", "Project", "Peer Review"],
                    "accessibilityFeatures": ["Screen Reader", "Captions"]
                  }
                ],
                "prerequisites": ["Required knowledge area 1", "Required skill 2"],
                "nextSteps": ["Advanced topic 1", "Certification path"],
                "confidenceLevel": "High|Medium|Low"
              }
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
        var sanitizedUrl = isValidUrl && uri.Host.Contains("microsoft.com", StringComparison.OrdinalIgnoreCase) 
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
}