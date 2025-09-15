using Microsoft.SemanticKernel;
using SemanticKernel.ContentDiscovery.Models;
using SemanticKernel.ContentDiscovery.Plugins;

namespace SemanticKernel.ContentDiscovery.Services;

public class ContentDiscoveryKernelService
{
    private readonly Kernel _kernel;
    private readonly ILogger<ContentDiscoveryKernelService> _logger;

    public ContentDiscoveryKernelService(Kernel kernel, ILogger<ContentDiscoveryKernelService> logger)
    {
        _kernel = kernel;
        _logger = logger;
    }

    public async Task<string> DiscoverContentAsync(ContentDiscoveryRequest request)
    {
        try
        {
            _logger.LogInformation("Discovering content for author: {AuthorName}, Product: {ProductFilter}", 
                request.AuthorName, request.ProductFilter);

            var prompt = CreateContentDiscoveryPrompt(request);
            
            var result = await _kernel.InvokePromptAsync(prompt);
            
            return result.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error discovering content for author: {AuthorName}", request.AuthorName);
            throw;
        }
    }

    public async Task<string> CreateLearningJourneyAsync(LearningJourneyRequest request)
    {
        try
        {
            _logger.LogInformation("Creating learning journey for topic: {Topic}, Level: {CurrentLevel} to {TargetLevel}", 
                request.Topic, request.CurrentLevel, request.TargetLevel);

            var prompt = CreateLearningJourneyPrompt(request);
            
            var result = await _kernel.InvokePromptAsync(prompt);
            
            return result.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating learning journey for topic: {Topic}", request.Topic);
            throw;
        }
    }

    public async Task<string> AssessContentQualityAsync(ContentQualityRequest request)
    {
        try
        {
            _logger.LogInformation("Assessing content quality for URL: {ContentUrl}", request.ContentUrl);

            var prompt = CreateContentQualityPrompt(request);
            
            var result = await _kernel.InvokePromptAsync(prompt);
            
            return result.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error assessing content quality for URL: {ContentUrl}", request.ContentUrl);
            throw;
        }
    }

    private static string CreateContentDiscoveryPrompt(ContentDiscoveryRequest request)
    {
        return $@"
You are an expert Microsoft Learn content discovery assistant specializing in finding and analyzing Microsoft-related educational content.

**Task**: Discover and analyze content created by '{request.AuthorName}' related to Microsoft products and technologies.

**Search Parameters**:
- Author/Creator: {request.AuthorName}
- Product Filter: {request.ProductFilter}
- Language Preference: {request.Language}
- Accessibility Requirements: {string.Join(", ", request.AccessibilityNeeds)}
- Content Types: {string.Join(", ", request.ContentTypes)}

**Content Sources to Search**:
1. **Microsoft Learn MCP Server**: Official Microsoft Learn documentation via Model Context Protocol
2. YouTube videos and Microsoft Channel content
3. Technical blogs and community posts
4. GitHub repositories and code samples
5. Microsoft Tech Community contributions
6. Conference presentations and webinars

**Enhanced Search with Microsoft Learn MCP**:
Use the Microsoft Learn MCP Server (https://learn.microsoft.com/api/mcp) to access:
- Real-time official Microsoft documentation
- Up-to-date technical guides and tutorials
- Structured learning paths and modules
- Official code samples and best practices

**For each piece of content found, provide**:
1. **Content Type**: Video, Blog, Documentation, Tutorial, GitHub Repository, etc.
2. **Product Classification**: Azure, Microsoft 365, Power Platform, .NET, Visual Studio, etc.
3. **Microsoft Learn Taxonomy**: Learning path category and skill level
4. **Direct URL**: Complete link to the content
5. **Author Information**: Creator details and credentials
6. **Publication Date**: When the content was published or last updated
7. **Popularity Metrics**: Views, likes, engagement scores where available
8. **Content Level**: Difficulty rating (Beginner=100-150, Intermediate=150-250, Advanced=250-300)
9. **Accessibility Features**: Available accommodations (captions, transcripts, screen reader support, etc.)
10. **Language Availability**: Original language and available translations
11. **Content Summary**: Brief description of what the content covers
12. **Learning Objectives**: What skills or knowledge users will gain

**Accessibility Analysis**:
- Evaluate WCAG 2.1 compliance level (A, AA, AAA)
- Identify available accessibility features
- Note any accessibility gaps or improvements needed
- Consider different learning styles and disabilities

**Multilingual Support Assessment**:
- Check for official translations
- Evaluate translation quality and completeness
- Identify community-contributed translations
- Consider cultural adaptations and local examples

**Output Format**: Provide results as structured JSON with all the above information for easy processing and integration with other systems.

**Quality Focus**: Prioritize high-quality, up-to-date content that demonstrates best practices and real-world applications. Consider the educational value, technical accuracy, and accessibility of each resource.
";
    }

    private static string CreateLearningJourneyPrompt(LearningJourneyRequest request)
    {
        return $@"
You are a learning path architect specializing in Microsoft technologies, with expertise in creating inclusive and accessible educational experiences.

**Task**: Create a comprehensive, personalized learning journey for the topic '{request.Topic}'.

**Learner Profile**:
- Topic: {request.Topic}
- Current Level: {request.CurrentLevel}
- Target Level: {request.TargetLevel}
- Learning Style: {request.LearningStyle}
- Language: {request.Language}
- Accessibility Needs: {string.Join(", ", request.AccessibilityNeeds)}
- Time Constraints: {request.TimeConstraints}

**Learning Journey Requirements**:

1. **Prerequisites Assessment**:
   - Required foundational knowledge and skills
   - Recommended preparatory resources
   - Self-assessment tools to gauge readiness

2. **Progressive Skill Building** (100-300 point scale):
   - Level 100-150: Foundational concepts and basic implementation
   - Level 150-200: Practical application and intermediate techniques
   - Level 200-250: Advanced features and optimization
   - Level 250-300: Expert-level implementation and best practices

3. **Multi-Modal Content Strategy**:
   - **Visual Learners**: Diagrams, infographics, video tutorials, mind maps, architecture diagrams
   - **Auditory Learners**: Podcasts, narrated presentations, audio guides, discussion forums
   - **Kinesthetic Learners**: Hands-on labs, interactive simulations, coding exercises, sandbox environments
   - **Reading/Writing Learners**: Comprehensive documentation, written exercises, note-taking templates

4. **Accessibility Accommodations**:
   - Screen reader compatible materials
   - High contrast and scalable content
   - Keyboard navigation alternatives
   - Multiple format options for different abilities
   - Cognitive load considerations with clear structure and pacing

5. **Cultural and Linguistic Considerations**:
   - Localized examples and business scenarios
   - Region-specific compliance and regulatory information
   - Cultural context adjustments for communication styles
   - Local case studies and implementation examples

6. **Assessment and Progress Tracking**:
   - Regular knowledge checkpoints
   - Practical skill demonstrations
   - Project-based evaluations
   - Peer review opportunities
   - Self-reflection exercises

7. **Hands-on Projects and Practice**:
   - Beginner projects for skill application
   - Intermediate challenges for problem-solving
   - Advanced capstone projects for mastery demonstration
   - Real-world scenario simulations

8. **Community Engagement Opportunities**:
   - Study groups and discussion forums
   - Mentorship connections
   - Community contribution projects
   - Professional networking events

**Output Format**: Provide a detailed JSON structure containing:
- Learning pathway with timeline and milestones
- Resource recommendations for each learning style
- Accessibility accommodation details
- Cultural adaptation strategies
- Assessment criteria and methods
- Progress tracking mechanisms
- Community engagement opportunities

**Quality Assurance**: Ensure the learning journey is inclusive, culturally sensitive, and accessible to learners with diverse backgrounds, abilities, and learning preferences.
";
    }

    private static string CreateContentQualityPrompt(ContentQualityRequest request)
    {
        return $@"
You are a content quality expert specializing in educational technology content evaluation, with deep expertise in accessibility standards and inclusive design.

**Task**: Analyze the provided content for quality, accessibility, inclusivity, and educational effectiveness.

**Content Details**:
- Content URL: {request.ContentUrl}
- Content Type: {request.ContentType}
- Target Audience: {request.TargetAudience}

**Evaluation Framework**:

1. **Technical Accuracy** (Score: 1-10):
   - Factual correctness of information
   - Currency and relevance of content
   - Adherence to Microsoft best practices and standards
   - Code quality and implementation examples

2. **Pedagogical Effectiveness** (Score: 1-10):
   - Clear learning objectives
   - Logical content progression
   - Appropriate pacing and complexity
   - Effective use of examples and analogies
   - Assessment and practice opportunities

3. **Accessibility Compliance** (WCAG 2.1 Standards):
   - **Level A**: Basic accessibility features
   - **Level AA**: Standard accessibility compliance (target level)
   - **Level AAA**: Enhanced accessibility features
   - Specific accommodations for visual, auditory, motor, and cognitive needs

4. **Language Clarity and Inclusivity**:
   - Use of plain language principles
   - Avoidance of jargon without explanation
   - Inclusive terminology and examples
   - Cultural sensitivity in content and imagery

5. **Cultural Sensitivity and Global Perspective**:
   - Representation of diverse perspectives
   - Avoidance of cultural assumptions
   - Global relevance of examples and use cases
   - Consideration of different business practices and contexts

6. **Learning Objective Alignment**:
   - Clear statement of what learners will achieve
   - Content alignment with stated objectives
   - Appropriate assessment methods
   - Skill transferability to real-world scenarios

7. **Engagement and Interactivity**:
   - Use of interactive elements
   - Variety in content presentation
   - Opportunities for active learning
   - Multimedia integration effectiveness

8. **Currency and Maintenance**:
   - Recency of last update
   - Accuracy of current technology versions
   - Link validity and resource availability
   - Relevance to current industry practices

**Specific Accessibility Evaluation**:
- Screen reader compatibility
- Keyboard navigation support
- Color contrast ratios (minimum 4.5:1 for AA compliance)
- Alternative text for images and media
- Caption availability for videos
- Document structure and heading hierarchy
- Form accessibility and error handling

**Improvement Recommendations**:
Provide specific, actionable recommendations for each evaluation dimension, including:
- Priority level (High, Medium, Low)
- Implementation complexity
- Expected impact on learning outcomes
- Resource requirements for improvements

**Output Format**: Provide comprehensive analysis as structured JSON including:
- Overall quality score and breakdown by dimension
- Detailed accessibility compliance assessment
- Specific improvement recommendations with priority levels
- Comparison to industry standards and best practices
- Estimated effort required for recommended improvements

**Focus Areas**: Pay special attention to inclusive design principles, ensuring content serves diverse learning needs, cultural backgrounds, and accessibility requirements.
";
    }
}