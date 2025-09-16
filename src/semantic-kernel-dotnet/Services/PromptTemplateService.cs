using System.Text;
using SemanticKernel.ContentDiscovery.Models;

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
        prompt.AppendLine("4. Suggests learning resources from Microsoft Learn");
        prompt.AppendLine("5. Includes practical next steps and exercises");
        prompt.AppendLine();
        
        prompt.AppendLine("Format your response as a conversational explanation that:");
        prompt.AppendLine("- Uses clear, jargon-free language");
        prompt.AppendLine("- Includes cultural context and relevant examples");
        prompt.AppendLine("- Provides a logical learning progression");
        prompt.AppendLine("- Suggests hands-on activities when appropriate");
        prompt.AppendLine("- Mentions accessibility considerations");
        prompt.AppendLine("- References official Microsoft Learn resources");
        prompt.AppendLine();
        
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