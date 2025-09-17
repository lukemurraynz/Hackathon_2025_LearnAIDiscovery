# Microsoft Learn Content Discovery AI System - Copilot Instructions

## 🎯 Mission Statement

This is an **enterprise-grade, AI-powered knowledge discovery platform** that democratizes access to Microsoft Learn content for users across all languages, abilities, and technical backgrounds. The system serves as an intelligent bridge between Microsoft's official documentation and the global MVP community, ensuring knowledge is accessible to everyone, everywhere.

## 🏗️ Architecture Overview

This is a **multi-component AI-powered system** built around Microsoft Semantic Kernel with enterprise-grade accessibility and multilingual support:

```
┌─────────────────────────────────────────────────────────────────┐
│                    Knowledge Discovery Platform                  │
├─────────────────────────────────────────────────────────────────┤
│  Frontend (React)  ←→  Browser Extension  ←→  M365 Copilot      │
│       ↕                      ↕                      ↕           │
│  Accessibility UI    AI-Enhanced Search    Enterprise Prompts   │
└─────────────────────────────────────────────────────────────────┘
                               ↕
┌─────────────────────────────────────────────────────────────────┐
│              Semantic Kernel C# Backend (Core Engine)          │
│  ┌─────────────┬─────────────┬─────────────┬─────────────────┐  │
│  │ MVP Plugin  │ Brave Search│ Learn MCP   │ Content Discovery│  │
│  │ Directory   │ Integration │ Protocol    │ Orchestration   │  │
│  └─────────────┴─────────────┴─────────────┴─────────────────┘  │
└─────────────────────────────────────────────────────────────────┘
                               ↕
┌─────────────────────────────────────────────────────────────────┐
│                    Knowledge Sources                            │
│  Microsoft Learn ←→ MVP Blogs ←→ GitHub ←→ YouTube ←→ Community │
│  (Official Docs)   (RSS/Atom)   (Repos)   (Videos)   (Forums)  │
└─────────────────────────────────────────────────────────────────┘
```

**🔑 Critical Principles**:
- Use **C# Semantic Kernel** (official Microsoft SDK) for all AI functionality - not TypeScript alternatives
- **Accessibility-first** design following WCAG 2.1 AA standards
- **Multilingual by default** - support 14+ languages with cultural context
- **Enterprise security** with Azure Managed Identity and Zero Trust principles

## 🚀 Key Components & Agent Capabilities

### `/src/semantic-kernel-dotnet/` - Core AI Backend (Primary Development Focus)

**Enterprise-grade .NET 8.0 API with Semantic Kernel orchestration**

#### 🤖 AI Agent Capabilities
- **Content Discovery Agent**: Intelligent aggregation across Microsoft Learn, MVP blogs, GitHub repos, and YouTube
- **Learning Journey Agent**: Personalized pathway generation with skill progression tracking
- **Accessibility Analysis Agent**: WCAG 2.1 AA compliance checking and enhancement suggestions
- **Multilingual Intelligence Agent**: Cross-language content discovery with cultural context awareness
- **MVP Community Agent**: Verified expert content sourcing with credibility scoring

#### 🔌 Plugin Architecture (Core Extensibility Pattern)
```csharp
// Plugin registration pattern - Always use this approach
builder.Services.AddSingleton<ContentDiscoveryPlugin>();
builder.Services.AddSingleton<MvpDirectoryPlugin>();
builder.Services.AddSingleton<BraveSearchPlugin>();
kernel.Plugins.AddFromObject(contentPlugin, "ContentDiscovery");

// Plugin methods must use [KernelFunction] attribute
[KernelFunction("discover_mvp_content")]
[Description("Discovers content from verified Microsoft MVPs with product-specific targeting")]
public async Task<string> DiscoverMvpContentAsync(
    [Description("MVP name to search for")] string authorName,
    [Description("Product focus area (Azure, M365, etc.)")] string? productFilter = null,
    [Description("Target language code")] string language = "en"
)
```

#### 🎯 Current Plugins (Semantic Kernel Functions)
1. **`ContentDiscoveryPlugin`** - Core content aggregation and ranking
2. **`LearningJourneyPlugin`** - Personalized learning path generation
3. **`MicrosoftLearnMCPPlugin`** - Official Microsoft Learn API integration via MCP protocol
4. **`MvpDirectoryPlugin`** - MVP verification and profile link harvesting
5. **`BraveSearchPlugin`** - Web search integration for enhanced MVP content discovery
6. **`BingSearchPlugin`** - Legacy search (replaced by Brave for MVP-first discovery)

#### 📁 Critical Files & Patterns
- **Controllers**: RESTful endpoints in `/Controllers/ContentDiscoveryController.cs`
- **Models**: Request/response DTOs in `/Models/` (ContentItem, LearningJourneyRequest, etc.)
- **Services**: Core business logic in `/Services/ContentDiscoveryKernelService.cs`

### `/src/frontend/` - React Web Application (Accessibility-First UI)

**Modern React 18 application with enterprise accessibility standards**

#### 🌐 Accessibility-First Design Patterns
```typescript
// Always use accessibility hooks and components
const { hasVisualSupport, hasHearingSupport, hasMotorSupport, hasCognitiveSupport } = useAccessibility();

// Control sizing based on accessibility needs
const controlSize = hasMotorSupport ? 'large' : 'medium';

// Always provide screen reader support
<Button 
  aria-label="Discover content for the specified MVP with accessibility considerations"
  size={controlSize}
  disabled={!mvpName.trim()}
>
  {isLoading ? 'Discovering Content...' : 'Discover Content'}
</Button>
```

#### 🗺️ Key Pages & Features
- **`SearchPage.tsx`** - MVP content discovery with enhanced Brave search integration
- **`LearningJourneyPage.tsx`** - Personalized learning path visualization
- **`AccessibilityProvider.tsx`** - Global accessibility state management
- **`LearnMascot.tsx`** - AI-powered contextual help assistant

### `/src/browser-extension/` - AI-Enhanced Browser Extension

**Chrome/Edge extension with Semantic Kernel integration for seamless content discovery**

#### 🔍 Extension Capabilities
- Real-time content analysis and suggestion
- Context-aware learning resource recommendations
- Accessibility analysis of web pages
- Direct integration with main platform via API

### `/src/copilot-prompts/` - M365 Copilot Templates (Enterprise Prompts)

**Optimized prompts for enterprise knowledge discovery and accessibility compliance**

#### 📝 Prompt Categories
- **Content Discovery**: Multi-source aggregation with credibility scoring
- **Learning Journeys**: Skill-based progression with accessibility considerations
- **Accessibility Analysis**: WCAG 2.1 AA compliance checking and remediation
- **Multilingual Support**: Cross-language content discovery with cultural context

## 🚀 Development Workflows & Enterprise Standards

### Build & Run (Multi-Environment Support)
```bash
# Backend Development (Primary)
cd src/semantic-kernel-dotnet && dotnet run  # Runs on localhost:5240

# Full Development Stack
npm run dev  # Concurrent: Frontend (3000) + MCP server

# Individual Component Development
npm run dev:frontend    # React app on port 3000 with hot reload
npm run dev:mcp-server  # MCP server for Microsoft Learn integration
npm run dev:extension   # Browser extension development

# Enterprise Deployment
azd up                  # One-command Azure deployment with IaC
azd deploy             # Application-only deployment
```

### Configuration Requirements (Enterprise Security)
```bash
# Required for AI functionality
OPENAI_API_KEY=your-openai-key              # Fallback authentication
AZURE_OPENAI_ENDPOINT=your-azure-endpoint   # Primary (Managed Identity)

# Enhanced MVP content discovery
BRAVE_SEARCH_API_KEY=your-brave-key         # For product-specific MVP content

# Azure deployment
AZURE_LOCATION=eastus2                      # Target Azure region
AZURE_ENV_NAME=prod                         # Environment name
```

### Enterprise Deployment Architecture
```bash
# Azure Services (Production-Ready)
- Azure Container Apps (API Backend)       # Auto-scaling 0-10 replicas
- Azure Static Web Apps (Frontend)         # Global CDN + HTTPS
- Azure OpenAI Service (AI Models)         # Managed Identity auth
- Azure Key Vault (Secrets Management)     # Zero Trust security
- Azure Container Registry (Images)        # Private image storage
- Log Analytics + App Insights (Monitoring) # Enterprise observability

# Development Ports
- Backend API: 5240 (HTTP) / 5241 (HTTPS)
- Frontend React: 3000
- Extension Dev: 8080/8081
```

## 🌍 Project-Specific Patterns & Enterprise Standards

### 1. Accessibility-First Design (WCAG 2.1 AA Compliance)

**🎯 Core Principle**: Every feature must be accessible to users with diverse abilities and assistive technologies.

```typescript
// Frontend Accessibility Pattern (Always Follow)
const AccessibleComponent = () => {
  const { hasVisualSupport, hasHearingSupport, hasMotorSupport, hasCognitiveSupport } = useAccessibility();
  
  return (
    <div className={hasCognitiveSupport ? styles.focusContainer : styles.container}>
      {/* High contrast and enhanced visual indicators */}
      <Button 
        size={hasMotorSupport ? 'large' : 'medium'}
        className={hasVisualSupport ? styles.buttonPrimaryEnhanced : styles.buttonPrimary}
        aria-label="Detailed description for screen readers"
      >
        Action Text
      </Button>
      
      {/* Text-to-speech support */}
      {hasHearingSupport && (
        <Button 
          appearance="subtle"
          icon={<SpeakerMuteFilled />}
          onClick={() => speakText('Content to be read aloud')}
          aria-label="Listen to this content"
        />
      )}
    </div>
  );
};
```

```csharp
// Backend Accessibility Analysis (Content Discovery)
public class ContentSource
{
    public List<string> AccessibilityFeatures { get; set; } = new();
    // Examples: "Screen Reader Compatible", "High Contrast", "Keyboard Navigation"
    
    public int AccessibilityScore { get; set; } // 0-100 WCAG compliance score
    public string AccessibilityNotes { get; set; } // Human-readable accessibility guidance
}
```

**🔍 Accessibility Requirements Implementation**:
- **Visual Support**: High contrast themes, larger fonts, enhanced visual indicators
- **Hearing Support**: Text-to-speech integration, visual alternatives for audio content
- **Motor Support**: Larger touch targets, keyboard navigation, reduced interaction complexity
- **Cognitive Support**: Simplified layouts, clear language, reduced cognitive load

### 2. Multilingual Content Support (14+ Languages)

**🌐 Global Knowledge Access**: Content discovery and presentation across cultural and linguistic barriers.

```csharp
// Language Support Pattern (Backend)
public async Task<ContentDiscoveryResponse> DiscoverContentAsync(ContentDiscoveryRequest request)
{
    var locale = ToLocale(request.Language); // e.g., "en-US", "es-ES", "ja-JP"
    var culturalContext = GetCulturalContext(request.Language);
    
    // Search with language-specific queries
    var searchQuery = LocalizeSearchQuery(request.Query, request.Language, culturalContext);
    
    // Apply cultural context to content ranking
    var sources = await SearchWithCulturalContext(searchQuery, locale, culturalContext);
    
    return new ContentDiscoveryResponse
    {
        Sources = sources,
        CulturalContext = culturalContext,
        MultilingualOptions = GetAvailableTranslations(sources)
    };
}
```

**🎯 Supported Languages**: English, Spanish, French, German, Portuguese, Italian, Dutch, Polish, Russian, Japanese, Korean, Chinese (Simplified/Traditional), Hindi, Arabic

**🔧 Cultural Context Considerations**:
- Date/time formatting based on locale
- Right-to-left (RTL) language support for Arabic
- Cultural learning preferences and communication styles
- Regional Microsoft Learn content prioritization

### 3. Microsoft Learn Integration via MCP (Model Context Protocol)

**📚 Official Documentation Integration**: Direct access to authoritative Microsoft Learn content.

```csharp
// MCP Integration Pattern (Always Use for Official Content)
[KernelFunction("search_microsoft_learn")]
[Description("Searches official Microsoft Learn documentation with semantic relevance")]
public async Task<string> SearchMicrosoftDocsAsync(
    [Description("Search query with technical terms")] string query,
    [Description("Maximum results to return (1-10)")] int maxResults = 5,
    [Description("Locale for localized content (e.g., en-us, es-es)")] string locale = "en-us"
)
{
    // Direct API call to Microsoft Learn with MCP protocol
    var mcpRequest = new McpSearchRequest 
    { 
        Query = query, 
        MaxResults = maxResults, 
        Locale = locale,
        IncludeCodeSamples = true,
        IncludeAccessibilityInfo = true
    };
    
    return await _mcpClient.SearchAsync(mcpRequest);
}
```

**🔗 MCP Endpoints**:
- `/api/contentdiscovery/mcp/search` - Semantic search across Microsoft Learn
- `/api/contentdiscovery/mcp/fetch` - Retrieve specific documentation pages

### 4. Enhanced MVP Content Discovery with Brave Search

**🏆 Expert Community Integration**: Verified MVP content with product-specific targeting.

```csharp
// MVP + Product-Specific Discovery Pattern (New Enhancement)
public async Task<ContentDiscoveryResponse> DiscoverAuthorAsync(string name, string? productFilter = null)
{
    // 1. Verify MVP status
    var mvpJson = await _mvpPlugin.LookupAuthorAsync(name);
    var isMvp = ExtractMvpStatus(mvpJson);
    
    // 2. Enhanced search for valid MVPs with product filter
    if (isMvp && !string.IsNullOrWhiteSpace(productFilter))
    {
        var searchQuery = $"{name} {productFilter} Microsoft content tutorial guide";
        var braveResults = await _bravePlugin.WebSearchAsync(searchQuery, 5, "us", "moderate");
        
        // 3. Boost relevance scores for MVP-authored content
        var enhancedSources = ExtractSourcesFromBraveSearch(braveResults);
        enhancedSources.ForEach(s => s.RelevanceScore = Math.Min(s.RelevanceScore + 20, 100));
        
        return new ContentDiscoveryResponse { Sources = enhancedSources, Mvp = mvpInfo };
    }
    
    return StandardContentDiscovery(name);
}
```

**🎯 MVP Integration Features**:
- **MVP Verification**: Real-time validation against Microsoft MVP directory
- **Profile Link Harvesting**: Automatic discovery of blogs, GitHub, YouTube channels
- **Product-Specific Search**: Enhanced Brave search when product filter is provided
- **Credibility Scoring**: Higher relevance scores for verified MVP content

### 5. Semantic Kernel Plugin Pattern (Core Extensibility)

**🔌 Enterprise Plugin Architecture**: Consistent, testable, and maintainable AI function patterns.

```csharp
// Standard Plugin Registration (Program.cs)
builder.Services.AddSingleton<ContentDiscoveryPlugin>();
builder.Services.AddSingleton<LearningJourneyPlugin>();
builder.Services.AddSingleton<MvpDirectoryPlugin>();
builder.Services.AddSingleton<BraveSearchPlugin>();

// Register with Semantic Kernel
var contentPlugin = scope.ServiceProvider.GetRequiredService<ContentDiscoveryPlugin>();
kernel.Plugins.AddFromObject(contentPlugin, "ContentDiscovery");

// Plugin Method Pattern (Always Follow)
[KernelFunction("function_name")]
[Description("Clear description of what this function does for AI planning")]
public async Task<string> FunctionNameAsync(
    [Description("Parameter description for AI understanding")] string requiredParam,
    [Description("Optional parameter description")] string? optionalParam = null
)
{
    // Implementation with proper error handling and logging
    try
    {
        _logger.LogInformation("Executing {FunctionName} with parameters: {Params}", 
            nameof(FunctionNameAsync), new { requiredParam, optionalParam });
            
        var result = await ProcessAsync(requiredParam, optionalParam);
        return JsonSerializer.Serialize(result, _jsonOptions);
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Error in {FunctionName}", nameof(FunctionNameAsync));
        return JsonSerializer.Serialize(new { Error = "Function execution failed" });
    }
}
```

### 6. Learning Journey Scoring System (Skill Progression)

**📈 Personalized Learning Pathways**: Progressive skill development with multi-modal support.

```csharp
// Learning Journey Configuration
public class LearningJourneyPhase
{
    public string Phase { get; set; } // Foundation, Skill Building, Mastery
    public int MinScore { get; set; } // 100-150, 150-225, 225-300
    public int MaxScore { get; set; }
    public List<string> LearningObjectives { get; set; }
    public List<string> ContentTypes { get; set; } // documentation, hands-on, video, interactive
    public TimeSpan EstimatedDuration { get; set; }
    public List<string> AccessibilityAdaptations { get; set; }
}

// Multi-Modal Learning Style Support
public enum LearningStyle
{
    Visual,      // Diagrams, infographics, visual demonstrations
    Auditory,    // Podcasts, video explanations, text-to-speech
    Kinesthetic, // Hands-on labs, interactive exercises
    Reading,     // Documentation, written tutorials, articles
    Mixed        // Combination of all styles
}
```

**🎯 Scoring Breakdown**:
- **Foundation (100-150 points)**: Basic concepts and terminology
- **Skill Building (150-225 points)**: Practical application and implementation
- **Mastery (225-300 points)**: Advanced concepts and real-world scenarios

## 🔗 Integration Points & Knowledge Sources

### External Dependencies & Enterprise Integrations

#### 🤖 AI & Language Models
- **Azure OpenAI Service**: Primary AI model with Managed Identity authentication (enterprise security)
- **OpenAI GPT-4**: Fallback AI model for development and content analysis
- **Semantic Kernel**: Official Microsoft SDK for AI orchestration and function calling

#### 📚 Official Microsoft Content Sources
- **Microsoft Learn API**: Via MCP protocol for authoritative documentation
- **Microsoft MVP Directory**: For expert verification and profile validation
- **Azure Documentation**: Service-specific guides and tutorials
- **Microsoft 365 Documentation**: Productivity and collaboration content

#### 🌐 Community & External Sources
- **YouTube API**: For video content discovery and learning resources
- **GitHub API**: For code examples, repositories, and technical samples
- **RSS/Blog APIs**: For community content aggregation from MVP blogs
- **Brave Search API**: For enhanced web search and MVP content discovery

#### 🔍 Search & Discovery Engines
```csharp
// Primary search integration pattern
public class SearchIntegration
{
    // 1. Microsoft Learn (Official) - Highest Priority
    await _mcpPlugin.SearchMicrosoftDocsAsync(query, maxResults, locale);
    
    // 2. MVP Content (Verified Community) - High Priority
    await _mvpPlugin.LookupAuthorAsync(authorName);
    await _bravePlugin.WebSearchAsync($"{author} {product} Microsoft", 5, "us");
    
    // 3. Community Sources (General) - Standard Priority
    await HarvestYouTubeAsync(channelUrl, maxVideos);
    await HarvestRssAsync(blogUrl, maxPosts);
}
```

### Cross-Component Communication Patterns

#### 🌐 Frontend ↔ Backend API Communication
```typescript
// API Client Pattern (Frontend)
class ContentDiscoveryApi {
  // Enhanced MVP discovery with product filtering
  async discoverAuthor(name: string, productFilter?: string): Promise<ContentDiscoveryResponse> {
    const params = new URLSearchParams({ name });
    if (productFilter) params.append('productFilter', productFilter);
    
    const response = await fetch(`/api/contentdiscovery/author?${params}`);
    return response.json();
  }
  
  // Learning journey generation
  async createLearningJourney(request: LearningJourneyRequest): Promise<LearningJourneyResponse> {
    const response = await fetch('/api/contentdiscovery/learning-journey', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request)
    });
    return response.json();
  }
}
```

#### 🔄 Workspaces & Monorepo Management
```json
// package.json workspace configuration
{
  "workspaces": [
    "src/frontend",
    "src/mcp-server", 
    "src/browser-extension"
  ],
  "scripts": {
    "dev": "concurrently \"npm run dev:frontend\" \"npm run dev:mcp-server\"",
    "build": "npm run build:frontend && npm run build:mcp-server && npm run build:extension"
  }
}
```

#### 🔌 Shared Types & Interfaces
```typescript
// Shared interfaces across frontend and extension
interface ContentSourceItem {
  id: number;
  title: string;
  url: string;
  type: 'documentation' | 'video' | 'blog' | 'code' | 'community';
  platform: string;
  description: string;
  accessibilityScore: number;
  language: string;
  hasTranscripts: boolean;
  hasCaptions: boolean;
  accessibilityFeatures: string[];
}

interface AccessibilityNeeds {
  visual: boolean;
  hearing: boolean;
  motor: boolean;
  cognitive: boolean;
}
```

### Enterprise Knowledge Management

#### 📊 Content Quality & Credibility Scoring
```csharp
public class ContentQualityScoring
{
    public static int CalculateCredibilityScore(ContentSource source)
    {
        var score = 50; // Base score
        
        // Official Microsoft content gets highest priority
        if (source.Source.Contains("Microsoft Learn")) score += 40;
        else if (source.Source.Contains("Microsoft Docs")) score += 35;
        
        // Verified MVP content gets high priority
        if (source.IsMvpAuthored) score += 25;
        
        // Recent content is preferred
        if (source.PublishedDate > DateTime.Now.AddMonths(-6)) score += 10;
        
        // Accessibility features boost score
        score += source.AccessibilityFeatures.Count * 2;
        
        return Math.Min(score, 100);
    }
}
```

#### 🌍 Cultural Context & Localization
```csharp
public class CulturalContextProvider
{
    public static CulturalContext GetCulturalContext(string language)
    {
        return language.ToLower() switch
        {
            "ja" => new CulturalContext 
            { 
                Region = "Japan",
                LearningStyle = "Detail-oriented, group-focused",
                DateFormat = "yyyy/MM/dd",
                BusinessHours = "09:00-18:00 JST",
                PreferredContentTypes = ["documentation", "step-by-step"]
            },
            "es" => new CulturalContext 
            { 
                Region = "Spanish-speaking",
                LearningStyle = "Interactive, community-driven",
                DateFormat = "dd/MM/yyyy",
                PreferredContentTypes = ["video", "interactive", "community"]
            },
            _ => new CulturalContext { Region = "Global", LearningStyle = "Mixed" }
        };
    }
}

## 🛠️ Developer Environment & Enterprise Setup

### DevContainer Setup (Recommended for Team Consistency)
**🐳 Pre-configured development environment for zero-setup development**

```json
// .devcontainer/devcontainer.json features
{
  "features": {
    "ghcr.io/devcontainers/features/dotnet:8.0": {},
    "ghcr.io/devcontainers/features/node:20": {},
    "ghcr.io/devcontainers/features/azure-cli:latest": {},
    "ghcr.io/devcontainers/features/github-cli:latest": {}
  },
  "customizations": {
    "vscode": {
      "extensions": [
        "ms-dotnettools.csdevkit",
        "ms-semantic-kernel.semantic-kernel",
        "ms-vscode.vscode-accessibility-checker",
        "ms-playwright.playwright"
      ]
    }
  }
}
```

**🚀 Quick Start Options**:
1. **GitHub Codespaces**: [![Open in GitHub Codespaces](https://github.com/codespaces/badge.svg)](https://codespaces.new/lukemurraynz/temp?quickstart=1)
2. **VS Code Dev Containers**: F1 → "Dev Containers: Reopen in Container"
3. **Local Development**: Requires .NET 8.0 SDK, Node.js 20+, Azure CLI

### Testing Strategy (Enterprise Quality Assurance)

#### 🧪 Backend Testing (.NET)
```bash
# Unit tests with xUnit
cd src/semantic-kernel-dotnet
dotnet test --configuration Release --logger "console;verbosity=detailed"

# Integration tests with TestContainers
dotnet test Tests.Integration --environment Testing

# Semantic Kernel plugin testing
dotnet test Tests.Plugins --filter "Category=SemanticKernel"
```

#### 🔧 Frontend Testing (React)
```bash
# Unit tests with Jest and React Testing Library
cd src/frontend
npm test -- --coverage --watchAll=false

# Accessibility testing with axe-core
npm run test:accessibility

# E2E testing with Playwright
npm run test:e2e
```

#### ♿ Accessibility Testing (WCAG 2.1 AA Compliance)
```bash
# Automated accessibility scanning
npm run test:a11y

# Manual testing checklist
- Screen reader navigation (NVDA, JAWS, VoiceOver)
- Keyboard-only navigation
- High contrast mode verification
- Text scaling up to 200%
- Color contrast ratios (minimum 4.5:1)
```

#### 🌐 Multilingual Testing
```bash
# Test content discovery in multiple languages
curl "http://localhost:5240/api/contentdiscovery/mcp/search?query=Azure&locale=ja-jp"
curl "http://localhost:5240/api/contentdiscovery/mcp/search?query=Azure&locale=es-es"

# Verify cultural context handling
npm run test:i18n
```

### Enterprise Deployment Pipeline

#### 🔄 CI/CD with GitHub Actions
```yaml
# .github/workflows/enterprise-deploy.yml
name: Enterprise Deployment Pipeline
on:
  push:
    branches: [main]
  pull_request:
    branches: [main]

jobs:
  quality-gates:
    runs-on: ubuntu-latest
    steps:
      - name: Lint & Build
        run: |
          dotnet build --configuration Release
          npm ci && npm run build
          bicep build infra/main.bicep
      
      - name: Security Scan
        run: |
          dotnet list package --vulnerable
          npm audit --audit-level high
      
      - name: Accessibility Tests
        run: npm run test:a11y
      
      - name: Unit & Integration Tests
        run: |
          dotnet test --configuration Release
          npm test -- --coverage
  
  azure-deployment:
    needs: quality-gates
    runs-on: ubuntu-latest
    if: github.ref == 'refs/heads/main'
    steps:
      - name: Azure Developer CLI Deploy
        run: azd deploy --environment production
```

#### 🏗️ Infrastructure as Code (Bicep)
```bash
# Enterprise deployment with Azure Developer CLI
azd up                              # Full deployment (infra + apps)
azd provision                       # Infrastructure only
azd deploy                          # Applications only
azd monitor                         # View deployment status
azd down                           # Clean up resources
```

### Performance & Monitoring

#### 📊 Application Performance Monitoring
```csharp
// Structured logging pattern
public class ContentDiscoveryService
{
    private readonly ILogger<ContentDiscoveryService> _logger;
    
    public async Task<ContentDiscoveryResponse> DiscoverAsync(ContentDiscoveryRequest request)
    {
        using var activity = Activity.StartActivity("ContentDiscovery");
        activity?.SetTag("mvp.name", request.AuthorName);
        activity?.SetTag("product.filter", request.ProductFilter);
        
        _logger.LogInformation("Starting content discovery for {AuthorName} with filter {ProductFilter}", 
            request.AuthorName, request.ProductFilter);
            
        var stopwatch = Stopwatch.StartNew();
        try
        {
            var result = await PerformDiscoveryAsync(request);
            
            _logger.LogInformation("Content discovery completed in {ElapsedMs}ms. Found {SourceCount} sources",
                stopwatch.ElapsedMilliseconds, result.Sources.Count);
                
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Content discovery failed for {AuthorName}", request.AuthorName);
            throw;
        }
    }
}
```

#### 🔍 Health Monitoring
```csharp
// Health check configuration
builder.Services.AddHealthChecks()
    .AddCheck<OpenAIHealthCheck>("openai")
    .AddCheck<BraveSearchHealthCheck>("brave-search")
    .AddCheck<MicrosoftLearnHealthCheck>("microsoft-learn")
    .AddCheck<DatabaseHealthCheck>("database");

// Health check endpoint: GET /health
```

### Enterprise Security Standards

#### 🔐 Authentication & Authorization
```csharp
// Azure Managed Identity configuration
builder.Services.AddAuthentication()
    .AddJwtBearer(options =>
    {
        options.Authority = "https://login.microsoftonline.com/{tenant-id}";
        options.Audience = "https://management.azure.com/";
    });

// Semantic Kernel with Managed Identity
builder.Services.AddAzureOpenAI(options =>
{
    options.Endpoint = builder.Configuration["AzureOpenAI:Endpoint"];
    options.Credential = new DefaultAzureCredential(); // Managed Identity
});
```

#### 🛡️ Data Protection & Privacy
```csharp
// Data protection configuration
builder.Services.AddDataProtection()
    .PersistKeysToAzureBlobStorage(connectionString, containerName, blobName)
    .ProtectKeysWithAzureKeyVault(keyVaultUri, keyName, credential);

// GDPR compliance for user data
public class UserDataService
{
    public async Task<UserData> GetUserDataAsync(string userId, bool includePersonalData = false)
    {
        var userData = await _repository.GetUserDataAsync(userId);
        
        if (!includePersonalData)
        {
            // Remove PII for general access
            userData.PersonalInformation = null;
            userData.ContactDetails = null;
        }
        
        return userData;
    }
}
```

## 🚨 Critical Conventions & Enterprise Standards

### 1. Error Handling & Resilience Patterns

#### 🛡️ Structured Error Handling
```csharp
// Backend error handling pattern (Always Follow)
public async Task<IActionResult> DiscoverAuthor([FromQuery] string name, [FromQuery] string? productFilter = null)
{
    try
    {
        // Input validation
        if (string.IsNullOrWhiteSpace(name))
            return BadRequest(new { success = false, error = "Name is required", code = "INVALID_INPUT" });

        // Rate limiting check
        if (!await _rateLimiter.IsAllowedAsync(Request.HttpContext.Connection.RemoteIpAddress))
            return StatusCode(429, new { success = false, error = "Too many requests", retryAfter = 60 });

        var result = await _kernelService.DiscoverAuthorAsync(name, productFilter);
        
        return Ok(new { 
            success = true, 
            mvp = result.Mvp, 
            sources = result.Sources,
            metadata = new { requestId = HttpContext.TraceIdentifier, timestamp = DateTime.UtcNow }
        });
    }
    catch (ArgumentException ex)
    {
        _logger.LogWarning("Invalid request for author discovery: {Error}", ex.Message);
        return BadRequest(new { success = false, error = ex.Message, code = "VALIDATION_ERROR" });
    }
    catch (TimeoutException ex)
    {
        _logger.LogWarning("Timeout during author discovery for {Name}: {Error}", name, ex.Message);
        return StatusCode(408, new { success = false, error = "Request timeout", code = "TIMEOUT" });
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Unexpected error during author discovery for {Name}", name);
        return StatusCode(500, new { success = false, error = "Internal server error", code = "INTERNAL_ERROR" });
    }
}
```

#### 🔄 Retry & Circuit Breaker Patterns
```csharp
// Polly resilience pattern for external API calls
public class ExternalApiService
{
    private readonly AsyncRetryPolicy _retryPolicy;
    private readonly AsyncCircuitBreakerPolicy _circuitBreakerPolicy;
    
    public ExternalApiService()
    {
        _retryPolicy = Policy
            .Handle<HttpRequestException>()
            .Or<TaskCanceledException>()
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                onRetry: (outcome, timespan, retryCount, context) =>
                {
                    _logger.LogWarning("Retry {RetryCount} for {Service} in {Delay}ms", 
                        retryCount, context.OperationKey, timespan.TotalMilliseconds);
                });
                
        _circuitBreakerPolicy = Policy
            .Handle<HttpRequestException>()
            .CircuitBreakerAsync(
                handledEventsAllowedBeforeBreaking: 5,
                durationOfBreak: TimeSpan.FromMinutes(1));
    }
    
    public async Task<T> CallExternalApiAsync<T>(Func<Task<T>> apiCall, string serviceName)
    {
        var context = new Context(serviceName);
        return await _retryPolicy.ExecuteAsync(() => 
            _circuitBreakerPolicy.ExecuteAsync(apiCall, context), context);
    }
}
```

### 2. Content Discovery Flow (Standard Implementation Pattern)

#### 🔍 Enhanced MVP Content Discovery
```csharp
// Complete content discovery flow with accessibility considerations
public async Task<ContentDiscoveryResponse> DiscoverAuthorAsync(string name, string? productFilter = null)
{
    using var activity = Activity.StartActivity("DiscoverAuthor");
    activity?.SetTag("author.name", name);
    activity?.SetTag("product.filter", productFilter);
    
    // 1. MVP Verification
    var mvpVerification = await VerifyMvpStatusAsync(name);
    
    // 2. Profile Link Harvesting
    var profileLinks = await HarvestProfileLinksAsync(mvpVerification);
    
    // 3. Enhanced Search for Valid MVPs
    var enhancedSources = new List<ContentSource>();
    if (mvpVerification.IsMvp && !string.IsNullOrWhiteSpace(productFilter))
    {
        enhancedSources = await PerformEnhancedSearchAsync(name, productFilter);
    }
    
    // 4. Standard Content Aggregation
    var standardSources = await AggregateStandardContentAsync(profileLinks);
    
    // 5. Accessibility Analysis
    var allSources = enhancedSources.Concat(standardSources).ToList();
    await AnalyzeAccessibilityAsync(allSources);
    
    // 6. Quality Scoring & Ranking
    var rankedSources = RankSourcesByQuality(allSources);
    
    return new ContentDiscoveryResponse
    {
        Mvp = mvpVerification,
        Sources = rankedSources,
        AccessibilityNotes = GenerateAccessibilityGuidance(rankedSources),
        QualityMetrics = CalculateQualityMetrics(rankedSources)
    };
}

// Request/Response pattern with accessibility
public class ContentDiscoveryRequest
{
    [Required]
    public string AuthorName { get; set; } = string.Empty;
    
    public string? ProductFilter { get; set; }
    
    [StringLength(10)]
    public string Language { get; set; } = "en";
    
    public List<string> AccessibilityNeeds { get; set; } = new();
    // Valid values: "Screen Reader", "High Contrast", "Keyboard Navigation", "Text-to-Speech"
    
    public string CulturalContext { get; set; } = "global";
    
    public LearningStyle PreferredLearningStyle { get; set; } = LearningStyle.Mixed;
}
```

### 3. Health Monitoring & Observability

#### 🔍 Comprehensive Health Checks
```csharp
// Multi-level health check implementation
public class ApplicationHealthCheck : IHealthCheck
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ApplicationHealthCheck> _logger;
    
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, 
        CancellationToken cancellationToken = default)
    {
        var healthData = new Dictionary<string, object>();
        var isHealthy = true;
        
        try
        {
            // 1. Check OpenAI/Azure OpenAI connectivity
            var openAiHealth = await CheckOpenAIHealthAsync();
            healthData["openai"] = openAiHealth;
            if (!openAiHealth.IsHealthy) isHealthy = false;
            
            // 2. Check Semantic Kernel plugin registration
            var pluginHealth = await CheckPluginHealthAsync();
            healthData["plugins"] = pluginHealth;
            if (!pluginHealth.IsHealthy) isHealthy = false;
            
            // 3. Check external dependencies
            var externalHealth = await CheckExternalDependenciesAsync();
            healthData["external_dependencies"] = externalHealth;
            if (!externalHealth.IsHealthy) isHealthy = false;
            
            // 4. Check accessibility features
            var accessibilityHealth = CheckAccessibilityFeaturesHealth();
            healthData["accessibility"] = accessibilityHealth;
            
            return isHealthy 
                ? HealthCheckResult.Healthy("All systems operational", healthData)
                : HealthCheckResult.Degraded("Some systems are degraded", healthData);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Health check failed");
            return HealthCheckResult.Unhealthy("Health check failed", ex, healthData);
        }
    }
}

// Health check endpoint configuration
app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        var response = new
        {
            status = report.Status.ToString(),
            timestamp = DateTime.UtcNow,
            totalDuration = report.TotalDuration.TotalMilliseconds,
            entries = report.Entries.Select(e => new
            {
                name = e.Key,
                status = e.Value.Status.ToString(),
                duration = e.Value.Duration.TotalMilliseconds,
                data = e.Value.Data,
                description = e.Value.Description,
                exception = e.Value.Exception?.Message
            })
        };
        await context.Response.WriteAsync(JsonSerializer.Serialize(response));
    }
});
```

### 4. Security & Compliance Standards

#### 🔐 Data Protection & Privacy
```csharp
// GDPR compliance and data protection
public class UserDataProtectionService
{
    public async Task<ContentDiscoveryResponse> DiscoverContentAsync(ContentDiscoveryRequest request)
    {
        // 1. Validate data minimization principle
        ValidateDataMinimization(request);
        
        // 2. Apply privacy-preserving search
        var sanitizedRequest = SanitizePersonalData(request);
        
        // 3. Perform content discovery
        var response = await _contentService.DiscoverAsync(sanitizedRequest);
        
        // 4. Apply data retention policies
        await ApplyDataRetentionPolicyAsync(response);
        
        // 5. Audit trail for compliance
        await _auditService.LogDataAccessAsync(new DataAccessLog
        {
            UserId = request.UserId,
            Operation = "ContentDiscovery",
            DataTypes = ExtractDataTypes(request),
            Timestamp = DateTime.UtcNow,
            LegalBasis = "Legitimate Interest - Educational Content Discovery"
        });
        
        return response;
    }
    
    private static void ValidateDataMinimization(ContentDiscoveryRequest request)
    {
        // Ensure we only collect necessary data
        if (string.IsNullOrWhiteSpace(request.AuthorName))
            throw new ArgumentException("Author name is required for content discovery");
            
        // Remove unnecessary personal identifiers
        request.UserId = null;
        request.Email = null;
    }
}
```

#### 🛡️ Input Validation & Sanitization
```csharp
// Input validation and sanitization
public class InputValidationService
{
    private readonly ILogger<InputValidationService> _logger;
    
    public ValidationResult ValidateContentDiscoveryRequest(ContentDiscoveryRequest request)
    {
        var errors = new List<string>();
        
        // 1. Required field validation
        if (string.IsNullOrWhiteSpace(request.AuthorName))
            errors.Add("Author name is required");
            
        if (request.AuthorName?.Length > 100)
            errors.Add("Author name must be less than 100 characters");
        
        // 2. Input sanitization for XSS prevention
        request.AuthorName = SanitizeInput(request.AuthorName);
        request.ProductFilter = SanitizeInput(request.ProductFilter);
        
        // 3. Validate language code
        if (!IsValidLanguageCode(request.Language))
            errors.Add($"Invalid language code: {request.Language}");
        
        // 4. Validate accessibility needs
        var validAccessibilityNeeds = new[] { "Screen Reader", "High Contrast", "Keyboard Navigation", "Text-to-Speech" };
        var invalidNeeds = request.AccessibilityNeeds.Except(validAccessibilityNeeds).ToList();
        if (invalidNeeds.Any())
            errors.Add($"Invalid accessibility needs: {string.Join(", ", invalidNeeds)}");
        
        return new ValidationResult
        {
            IsValid = !errors.Any(),
            Errors = errors,
            SanitizedRequest = request
        };
    }
    
    private static string SanitizeInput(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return string.Empty;
        
        // Remove potentially dangerous characters
        var sanitized = Regex.Replace(input, @"[<>""'%;()&+]", "");
        
        // Limit length to prevent buffer overflow attacks
        return sanitized.Length > 1000 ? sanitized[..1000] : sanitized;
    }
}

## ⚠️ Common Gotchas & Enterprise Troubleshooting

### 1. AI & Authentication Issues

#### 🔑 OpenAI/Azure OpenAI Configuration
```bash
# Primary authentication method (Azure OpenAI with Managed Identity)
AZURE_OPENAI_ENDPOINT=https://your-resource.openai.azure.com/
# No API key required - uses DefaultAzureCredential

# Fallback authentication (OpenAI API Key)
OPENAI_API_KEY=sk-your-openai-key
OPENAI_MODEL=gpt-4  # or gpt-3.5-turbo

# Common issues and solutions:
# ❌ Issue: "No AI service configured" 
# ✅ Solution: Set either AZURE_OPENAI_ENDPOINT or OPENAI_API_KEY

# ❌ Issue: "Unauthorized access to Azure OpenAI"
# ✅ Solution: Ensure Container App has "Cognitive Services OpenAI User" role
```

#### 🔌 Semantic Kernel Plugin Registration
```csharp
// ❌ Common mistake: Plugin not registered with both DI and Kernel
builder.Services.AddSingleton<ContentDiscoveryPlugin>(); // DI registration only

// ✅ Correct pattern: Register with both DI and Kernel
builder.Services.AddSingleton<ContentDiscoveryPlugin>(); // DI registration
var contentPlugin = scope.ServiceProvider.GetRequiredService<ContentDiscoveryPlugin>();
kernel.Plugins.AddFromObject(contentPlugin, "ContentDiscovery"); // Kernel registration
```

#### 🌐 CORS Configuration for Development
```csharp
// Development CORS policy (required for frontend-backend communication)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

app.UseCors("AllowAll"); // Must be called before UseRouting()
```

### 2. Accessibility & UI Issues

#### ♿ Screen Reader Compatibility
```typescript
// ❌ Missing accessibility attributes
<Button onClick={handleClick}>Search</Button>

// ✅ Proper accessibility attributes
<Button 
  onClick={handleClick}
  aria-label="Search for MVP content with accessibility considerations"
  aria-describedby="search-help-text"
  disabled={!searchTerm.trim()}
>
  {isLoading ? 'Searching...' : 'Search'}
</Button>
<div id="search-help-text" className="sr-only">
  Enter an MVP name to discover their content across Microsoft Learn and community sources
</div>
```

#### 🎨 High Contrast Mode Support
```css
/* Always test accessibility features */
.button-primary {
  background-color: #0078d4;
  color: white;
  border: 2px solid transparent;
}

/* High contrast mode support */
@media (prefers-contrast: high) {
  .button-primary {
    background-color: ButtonText;
    color: ButtonFace;
    border: 2px solid ButtonText;
  }
}

/* Focus indicators for keyboard navigation */
.button-primary:focus {
  outline: 3px solid #005a9e;
  outline-offset: 2px;
}
```

### 3. Build & Dependency Issues

#### 📦 Frontend Workspace Dependencies
```bash
# ❌ Common issue: npm install in wrong directory
cd temp && npm install  # Installs root dependencies only

# ✅ Correct approach: Install workspace dependencies
cd temp && npm install  # Installs all workspace dependencies
cd src/frontend && npm install  # Specific workspace if needed

# Verify workspace structure
npm ls --workspaces
```

#### 🐳 Container Build Issues
```dockerfile
# ❌ Common issue: Using wrong .NET version
FROM mcr.microsoft.com/dotnet/sdk:7.0 AS build

# ✅ Correct version for this project
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build

# ❌ Missing multi-stage optimization
COPY . .
RUN dotnet publish -c Release -o /app

# ✅ Optimized multi-stage build
COPY ["SemanticKernel.ContentDiscovery.csproj", "SemanticKernel.ContentDiscovery/"]
RUN dotnet restore "SemanticKernel.ContentDiscovery/SemanticKernel.ContentDiscovery.csproj"
COPY . .
WORKDIR "/src/SemanticKernel.ContentDiscovery"
RUN dotnet publish "SemanticKernel.ContentDiscovery.csproj" -c Release -o /app/publish
```

### 4. Performance & Rate Limiting

#### ⚡ External API Rate Limiting
```csharp
// ❌ No rate limiting can cause API quota exhaustion
public async Task<string> CallExternalApiAsync()
{
    return await _httpClient.GetStringAsync(apiUrl); // May hit rate limits
}

// ✅ Implement rate limiting and caching
public class RateLimitedApiService
{
    private readonly SemaphoreSlim _semaphore = new(10, 10); // Max 10 concurrent requests
    private readonly MemoryCache _cache = new(new MemoryCacheOptions());
    
    public async Task<string> CallExternalApiAsync(string key, string apiUrl)
    {
        // Check cache first
        if (_cache.TryGetValue(key, out string cachedResult))
            return cachedResult;
            
        await _semaphore.WaitAsync();
        try
        {
            var result = await _httpClient.GetStringAsync(apiUrl);
            
            // Cache for 5 minutes
            _cache.Set(key, result, TimeSpan.FromMinutes(5));
            
            return result;
        }
        finally
        {
            _semaphore.Release();
        }
    }
}
```

### 5. Azure Deployment Issues

#### 🏗️ Infrastructure Deployment
```bash
# ❌ Common deployment failures
azd up  # May fail without proper authentication

# ✅ Troubleshooting steps
# 1. Verify Azure CLI authentication
az account show
az account set --subscription "your-subscription-id"

# 2. Check permissions
az role assignment list --assignee $(az account show --query user.name -o tsv)
# Requires "Contributor" role on subscription or resource group

# 3. Validate Bicep templates
bicep build infra/main.bicep
az deployment group validate --resource-group rg-name --template-file infra/main.bicep

# 4. Check resource naming conflicts
# Resource names must be globally unique (e.g., Container Registry, Static Web Apps)
```

#### 🔐 Managed Identity Issues
```bash
# ❌ Issue: Container App cannot access Azure OpenAI
# ✅ Solution: Verify role assignment
az role assignment create \
  --assignee $(az containerapp show --name $CONTAINER_APP_NAME --resource-group $RESOURCE_GROUP --query identity.principalId -o tsv) \
  --role "Cognitive Services OpenAI User" \
  --scope "/subscriptions/$SUBSCRIPTION_ID/resourceGroups/$RESOURCE_GROUP/providers/Microsoft.CognitiveServices/accounts/$OPENAI_ACCOUNT_NAME"
```

### 6. Content Discovery & MVP Integration

#### 🏆 MVP Directory Lookup Issues
```csharp
// ❌ Common issue: MVP not found due to name variations
await _mvpPlugin.LookupAuthorAsync("John Smith"); // May not find "John W. Smith"

// ✅ Implement fuzzy matching and name variations
public async Task<MvpInfo> LookupAuthorWithVariationsAsync(string name)
{
    var variations = GenerateNameVariations(name);
    
    foreach (var variation in variations)
    {
        var result = await _mvpPlugin.LookupAuthorAsync(variation);
        var mvpInfo = JsonSerializer.Deserialize<MvpInfo>(result);
        
        if (mvpInfo?.IsMvp == true)
            return mvpInfo;
    }
    
    return new MvpInfo { IsMvp = false, Name = name };
}

private static List<string> GenerateNameVariations(string name)
{
    return new List<string>
    {
        name,                           // "John Smith"
        name.Replace(" ", ""),          // "JohnSmith"
        ReverseNameOrder(name),         // "Smith, John"
        AddMiddleInitials(name),        // "John W. Smith"
        RemoveCommonPrefixes(name)      // Remove "Dr.", "Prof.", etc.
    };
}
```

#### 🔍 Brave Search Integration Issues
```csharp
// ❌ Issue: Empty search results
// ✅ Solution: Validate API key and implement fallback

public async Task<List<ContentSource>> SearchWithFallbackAsync(string query)
{
    try
    {
        // Primary: Brave Search API
        var braveResults = await _bravePlugin.WebSearchAsync(query, 5, "us", "moderate");
        var sources = ExtractSourcesFromBraveSearch(braveResults);
        
        if (sources.Any())
            return sources;
    }
    catch (Exception ex)
    {
        _logger.LogWarning(ex, "Brave search failed, falling back to alternative sources");
    }
    
    // Fallback: Microsoft Learn MCP
    try
    {
        var mcpResults = await _mcpPlugin.SearchMicrosoftDocsAsync(query, 5, "en-us");
        return ExtractSourcesFromMcpSearch(mcpResults);
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "All search methods failed for query: {Query}", query);
        return new List<ContentSource>();
    }
}
```

## 🚀 Quick Troubleshooting Checklist

### Before Development
- [ ] DevContainer or local environment set up correctly
- [ ] All required tools installed (.NET 8.0, Node.js 20+, Azure CLI)
- [ ] Environment variables configured
- [ ] Repository cloned and workspace dependencies installed

### Before Deployment
- [ ] All tests passing (unit, integration, accessibility)
- [ ] Bicep templates validate successfully
- [ ] Azure authentication configured
- [ ] Required Azure permissions verified
- [ ] Secrets properly configured in Key Vault

### During Development
- [ ] Health endpoint responding correctly (`GET /health`)
- [ ] Plugin registration verified in logs
- [ ] Accessibility features tested with screen reader
- [ ] Cross-language content discovery working
- [ ] MVP verification and content enhancement functional

## 🔧 When Making Changes (Development Guidelines)

### AI Features Development
**Location**: `/src/semantic-kernel-dotnet/Plugins/` directory

```csharp
// Creating new AI capabilities
[KernelFunction("new_ai_function")]
[Description("Clear description for AI planning and function calling")]
public async Task<string> NewAiFunctionAsync(
    [Description("Parameter description for AI understanding")] string requiredParam,
    [Description("Optional parameter with default")] string optionalParam = "default_value"
)
{
    using var activity = Activity.StartActivity("NewAiFunction");
    activity?.SetTag("param.required", requiredParam);
    
    try
    {
        _logger.LogInformation("Executing new AI function with {RequiredParam}", requiredParam);
        
        // Implement AI logic here
        var result = await ProcessWithAiAsync(requiredParam, optionalParam);
        
        // Always return JSON for consistency
        return JsonSerializer.Serialize(result, _jsonOptions);
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "New AI function failed");
        return JsonSerializer.Serialize(new { Error = ex.Message, Success = false });
    }
}

// Plugin registration (in Program.cs)
builder.Services.AddSingleton<NewAiPlugin>();
var newPlugin = scope.ServiceProvider.GetRequiredService<NewAiPlugin>();
kernel.Plugins.AddFromObject(newPlugin, "NewAi");
```

### API Endpoints Development
**Location**: `/src/semantic-kernel-dotnet/Controllers/` or extend `ContentDiscoveryController.cs`

```csharp
// Adding new controller endpoints
[HttpPost("new-endpoint")]
[ProducesResponseType(typeof(NewEndpointResponse), 200)]
[ProducesResponseType(typeof(ErrorResponse), 400)]
[ProducesResponseType(typeof(ErrorResponse), 500)]
public async Task<IActionResult> NewEndpoint([FromBody] NewEndpointRequest request)
{
    try
    {
        // Input validation
        var validationResult = ValidateRequest(request);
        if (!validationResult.IsValid)
            return BadRequest(new ErrorResponse { Errors = validationResult.Errors });

        // Rate limiting
        if (!await IsRateLimitAllowedAsync())
            return StatusCode(429, new ErrorResponse { Error = "Rate limit exceeded" });

        // Business logic
        var result = await _kernelService.ProcessNewEndpointAsync(request);
        
        // Accessibility analysis
        await AnalyzeAccessibilityAsync(result);
        
        return Ok(new NewEndpointResponse { Success = true, Data = result });
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "New endpoint failed");
        return StatusCode(500, new ErrorResponse { Error = "Internal server error" });
    }
}
```

### Frontend Development
**Location**: `/src/frontend/src/` - Use React best practices with accessibility hooks

```typescript
// Creating accessible React components
const NewAccessibleComponent: React.FC = () => {
  const { hasVisualSupport, hasHearingSupport, hasMotorSupport, hasCognitiveSupport } = useAccessibility();
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  
  // Control sizing based on accessibility needs
  const controlSize = hasMotorSupport ? 'large' : 'medium';
  
  // Handle form submission with accessibility considerations
  const handleSubmit = async (formData: FormData) => {
    setLoading(true);
    setError(null);
    
    try {
      const response = await api.newEndpoint(formData);
      
      // Announce success to screen readers
      if (hasHearingSupport) {
        speakText('Operation completed successfully');
      }
      
      // Show visual success indicator
      setSuccess(true);
    } catch (err) {
      const errorMessage = err instanceof Error ? err.message : 'An error occurred';
      setError(errorMessage);
      
      // Announce error to screen readers
      if (hasHearingSupport) {
        speakText(`Error: ${errorMessage}`);
      }
    } finally {
      setLoading(false);
    }
  };
  
  return (
    <div className={hasCognitiveSupport ? styles.simplifiedLayout : styles.standardLayout}>
      <form onSubmit={handleSubmit} role="form" aria-label="New feature form">
        <FormField
          label="Input Field"
          required
          size={controlSize}
          aria-describedby="input-help"
        />
        <div id="input-help" className="sr-only">
          Detailed help text for screen readers
        </div>
        
        {error && (
          <MessageBar intent="error" role="alert" aria-live="polite">
            {error}
          </MessageBar>
        )}
        
        <Button
          type="submit"
          disabled={loading}
          size={controlSize}
          className={hasVisualSupport ? styles.buttonEnhanced : styles.button}
          aria-label="Submit form with accessibility considerations"
        >
          {loading ? 'Processing...' : 'Submit'}
        </Button>
      </form>
    </div>
  );
};
```

### M365 Copilot Prompts
**Location**: `/src/copilot-prompts/` - Update enterprise-grade prompts

```markdown
<!-- New prompt template example -->
# New AI Capability Prompt

## Context
You are an AI assistant specialized in [specific domain] with enterprise accessibility and multilingual support.

## User Request
{{userRequest}}

## Accessibility Requirements
- WCAG 2.1 AA compliance mandatory
- Support for screen readers, high contrast, keyboard navigation
- Consider cognitive load and information density
- Provide alternative formats when possible

## Multilingual Considerations
- User language: {{userLanguage}}
- Cultural context: {{culturalContext}}
- Localized content preferences: {{contentPreferences}}

## Response Format
Provide structured JSON response:
```json
{
  "content": "Main response content",
  "accessibility": {
    "screenReaderText": "Alternative text for screen readers",
    "cognitiveLoadScore": 1-10,
    "accessibilityFeatures": ["feature1", "feature2"]
  },
  "multilingual": {
    "language": "detected/specified language",
    "culturalNotes": "Cultural context considerations",
    "alternativeLanguages": ["list of available translations"]
  }
}
```

## Function Calling
You have access to these functions:
- SearchMicrosoftLearn: For official documentation
- DiscoverMvpContent: For expert community content
- AnalyzeAccessibility: For WCAG compliance checking
```

### Documentation Updates
**Always update relevant documentation when making changes**

```markdown
<!-- Update README files in component directories -->
# Component Name

## Recent Changes
- [Date] Added new AI capability for [specific purpose]
- [Date] Enhanced accessibility support for [specific feature]
- [Date] Improved multilingual support for [specific languages]

## Accessibility Features
- WCAG 2.1 AA compliant
- Screen reader compatible
- High contrast support
- Keyboard navigation
- Text-to-speech integration

## Multilingual Support
- Supported languages: [list]
- Cultural context awareness
- Localized content discovery
- Right-to-left language support

## API Changes
### New Endpoints
- `POST /api/new-endpoint` - [Description with accessibility notes]

### Modified Endpoints
- `GET /api/existing-endpoint` - Added accessibility parameters

## Configuration Changes
```bash
# New environment variables
NEW_AI_FEATURE_ENABLED=true
ACCESSIBILITY_LEVEL=AA  # A, AA, or AAA
SUPPORTED_LANGUAGES=en,es,fr,de,ja,zh
```
```

### Enterprise Standards Checklist

#### ✅ Before Committing Code
- [ ] **Accessibility tested**: Screen reader, keyboard navigation, high contrast
- [ ] **Multilingual support**: Tested with non-English languages and cultural contexts
- [ ] **Error handling**: Proper exception handling with structured logging
- [ ] **Input validation**: XSS protection, data sanitization, rate limiting
- [ ] **Security review**: No secrets in code, proper authentication patterns
- [ ] **Performance tested**: Load testing for new endpoints, memory usage verification
- [ ] **Documentation updated**: README files, API documentation, accessibility notes

#### ✅ Before Deploying
- [ ] **All tests passing**: Unit, integration, accessibility, multilingual
- [ ] **Health checks working**: `/health` endpoint responds correctly
- [ ] **Monitoring configured**: Proper logging, metrics, alerting
- [ ] **Rollback plan**: Clear rollback strategy documented
- [ ] **Security scan**: Vulnerability assessment completed
- [ ] **Accessibility audit**: WCAG 2.1 AA compliance verified
- [ ] **Performance baseline**: Response times and resource usage measured

### Enterprise Integration Focus

**🎯 Key Principles for All Changes:**

1. **Accessibility First** - Every feature must work with assistive technologies
2. **Multilingual by Default** - Consider global users and cultural context
3. **Official Microsoft Integration** - Prioritize Microsoft Learn and MVP community content
4. **Enterprise Security** - Use Managed Identity, Zero Trust principles
5. **Observability** - Comprehensive logging, monitoring, and health checks
6. **Performance** - Optimize for scale, implement caching and rate limiting
7. **Resilience** - Circuit breakers, retries, graceful degradation

**🌟 Remember**: This system democratizes access to Microsoft knowledge for users across all languages, abilities, and technical backgrounds. Every change should enhance this mission while maintaining enterprise-grade quality and security standards.

## Azure Build, Provisioning & Deployment (Bicep + Azure Verified Modules)

Use Infrastructure-as-Code first. All Azure resources must be declared in Bicep using **Azure Verified Modules (AVM)** where available. Avoid manual portal drift.

### Target Azure Architecture (Recommended)
| Layer | Service | Rationale |
|-------|---------|-----------|
| API / AI Backend | Azure Container Apps (ACA) | Fast container deploys, Dapr/extensibility, scale-to-zero for cost | 
| Frontend | Azure Static Web Apps (SWA) or Storage Static Website + Front Door | Global edge caching, built-in CI, easy routing |
| Browser Extension Distribution | GitHub Releases / Edge Add-ons Store | Not Azure-hosted but pipeline-managed |
| Content Vector / Semantic (future) | Azure AI Search (optional future) | Native integration with SK for hybrid retrieval |
| Secrets & Keys | Azure Key Vault | Centralized secret + key management |
| Images | Azure Container Registry (ACR) | Secure private image store |
| Observability | Log Analytics + Azure Monitor (Diagnostic Settings) | Centralized logs/metrics |
| Identity | Managed Identity (System/User Assigned) | Eliminate embedded credentials |

### Repository Layout (Additions)
```
infra/
    main.bicep                 # Root orchestrator
    main.dev.parameters.json   # Dev parameters
    main.prod.parameters.json  # Prod parameters
    modules/
        containerApp.bicep       # Wrap / compose AVM module usage
        staticWebApp.bicep
        keyVault.bicep
        logAnalytics.bicep
        registry.bicep
```

### Bicep Authoring Principles
1. Prefer AVM module references (registry): `module containerApp 'br/public:avm/res/container-app/managed-environment:<version>' = { ... }`
2. **Pin versions** (no floating latest) for reproducibility.
3. Parameterize names, SKUs, and scaling thresholds; keep secure values as Key Vault secrets (not parameters).
4. Use consistent name prefixes: `cdai-<env>-<resource>`.
5. Emit outputs needed by app (e.g., `acrLoginServer`, `kvUri`).
6. Enable diagnostics via `Microsoft.Insights/diagnosticSettings` to Log Analytics for every deployable resource that supports it.
7. Use `what-if` in CI prior to apply for production branches.

### Environments
| Environment | Branch Trigger | Parameter File | Notes |
|-------------|----------------|----------------|-------|
| Dev | feature/* & PR | `main.dev.parameters.json` | Ephemeral or shared dev |
| Prod | main (tagged release) | `main.prod.parameters.json` | Requires manual approval & what-if review |

### Example Snippet (Container App via AVM – Simplified)
```
param env string
param location string = resourceGroup().location
param containerImage string
param ingressTargetPort int = 8080

module logAnalytics 'br/public:avm/res/operational-insights/workspace:0.2.0' = {
    name: 'law'
    params: {
        name: 'cdai-${env}-law'
        location: location
        retentionInDays: 30
    }
}

module acaEnv 'br/public:avm/res/container-app/managed-environment:0.2.0' = {
    name: 'acaenv'
    params: {
        name: 'cdai-${env}-env'
        location: location
        logsDestination: 'log-analytics'
        logAnalyticsWorkspaceId: logAnalytics.outputs.resourceId
    }
}

// Compose your app (could be separate module wrapper if complex)
resource app 'Microsoft.App/containerApps@2024-02-02-preview' = {
    name: 'cdai-${env}-api'
    location: location
    properties: {
        managedEnvironmentId: acaEnv.outputs.resourceId
        configuration: {
            ingress: {
                external: true
                targetPort: ingressTargetPort
            }
        }
        template: {
            containers: [
                {
                    name: 'api'
                    image: containerImage
                    env: [
                        { name: 'OPENAI_API_KEY' value: reference(keyVaultSecretId).value }
                    ]
                }
            ]
        }
    }
}
```
Use a Key Vault reference or Managed Identity for secrets; never inline secret values.

### Key Vault & Secret Flow
1. Provision Key Vault in Bicep (AVM: `avm/res/key-vault/vault`).
2. Grant access to system-assigned managed identity of Container App with an RBAC role or access policy.
3. Inject secret through environment variable using Key Vault reference (or mount if needed). Rotate without redeploying resources.

### CI/CD (GitHub Actions – Conceptual)
Workflow stages:
1. Lint & Build
     - `dotnet build --configuration Release`
     - `npm ci && npm run build` (frontend)
     - `bicep build infra/main.bicep`
2. Test
     - Run unit + integration + accessibility tests.
3. Container Build & Push
     - `docker build -t $ACR_LOGIN/cdai-api:${GIT_SHA}`
     - `docker push $ACR_LOGIN/cdai-api:${GIT_SHA}`
4. Infra What-If (Prod) / Deploy (Dev)
     - `az deployment group what-if` (prod pre-approval)
     - `az deployment group create` (apply)
5. App Deployment
     - Update Container App revision with new image if image tag changed.
6. Post-Deploy Smoke & Accessibility Scan.

### GitHub OIDC / Federated Auth
Configure a federated credential for the repo -> subscription; use `azure/login@v2` with `client-id`, `tenant-id`, `subscription-id` (no stored password/secret). This enables passwordless CI deployments.

### Security & Compliance
| Concern | Guidance |
|---------|----------|
| Secrets | Store only in Key Vault; use Managed Identity for retrieval |
| Least Privilege | Scope role assignments to resource group; avoid Owner role in pipelines |
| Egress Control | Restrict outbound with VNet integration (future enhancement) |
| Dependency Integrity | Enable Dependabot + `npm audit` + `dotnet list package --vulnerable` |
| Supply Chain | Sign container images (cosign) and verify before deploy |

### Observability
Configure:
- Structured logs (Serilog or built-in logger with JSON) forwarded to Log Analytics.
- Container App metrics (requests, errors, CPU) with alerts (HTTP 5xx rate, latency p95, AI call failures).
- Optional: OpenTelemetry exporter for distributed tracing.

### Performance & Cost Optimization
- Scale-to-zero backend for dev (ACA revision min replicas = 0; prod >= 1).
- Enable autoscale on HTTP concurrency & CPU.
- Use `sku: Free/Standard` for Static Web Apps depending on feature needs.
- Avoid over-retention: 30 day Log Analytics default unless auditing requires more.

### Deployment Quality Gates
1. PR: Lint, unit tests, accessibility tests, Bicep build.
2. Preview: Deploy ephemeral environment (name suffix = PR#) using same Bicep with param overrides.
3. Merge to main: Prod what-if diff must be < approved threshold; manual approval.
4. Post-deploy: Run smoke tests (`/health`), accessibility scan, rollback on failure.

### Rollback Strategy
- Keep previous container image tags (immutable by SHA).
- Use Container App revision history; set traffic back to previous revision on failure.
- Infra changes: use parameter file re-apply of prior commit (git tag for infra release).

### Checklist for Any Azure Deployment PR
- [ ] Bicep modules updated & versions pinned
- [ ] `what-if` screenshot / artifact attached (prod)
- [ ] No plaintext secrets committed
- [ ] Accessibility test results attached
- [ ] Added/updated monitoring & alert rules if new resource type introduced
- [ ] Documentation updated (this file or `infra/README.md`)

### Common Azure Pitfalls Avoided
1. Unpinned module versions -> drift (always pin AVM versions)
2. Hard-coded regions -> parameterize `location`
3. Secrets as parameters -> use Key Vault or Managed Identity
4. Orphaned resources after feature branch -> ephemeral env cleanup job
5. Missing diagnostic settings -> enforce module / policy to attach on deploy

### Future Enhancements (Optional Roadmap)
- Add Azure Policy or Deployment Stacks for guardrails.
- Introduce Azure AI Search for advanced semantic retrieval.
- Add caching layer (Azure Cache for Redis) if latency grows.
- Use Azure Front Door WAF for global edge + security.
- Add load testing workflow (e.g., Azure Load Testing) pre-prod.

> Note: If internal Azure best practice helper tools become available (e.g., automated lint), integrate them into CI before deployment stage.

---
These Azure sections guide consistent, secure, and scalable deployment using Bicep + Azure Verified Modules. Keep this file current when infra evolves.