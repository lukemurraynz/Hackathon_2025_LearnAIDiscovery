# Microsoft Learn Content Discovery AI System - Copilot Instructions

## Architecture Overview

This is a **multi-component AI-powered system** for discovering and aggregating Microsoft Learn content with accessibility and multilingual support:

```
Frontend (React) ←→ Semantic Kernel C# API ←→ OpenAI GPT-4
     ↕                       ↕
Browser Extension    MCP Protocol (Microsoft Learn)
```

**Critical**: Use **C# Semantic Kernel** (official Microsoft SDK) for all AI functionality - not TypeScript alternatives.

## Key Components

### `/src/semantic-kernel-dotnet/` - Core AI Backend
- **ASP.NET Core** API with Semantic Kernel integration
- **Plugin Architecture**: `ContentDiscoveryPlugin`, `LearningJourneyPlugin`, `MicrosoftLearnMCPPlugin`
- **Controllers**: RESTful endpoints in `/Controllers/ContentDiscoveryController.cs`
- **Models**: Request/response DTOs in `/Models/` (ContentItem, Requests)
- **Services**: Core business logic in `/Services/ContentDiscoveryKernelService.cs`

### `/src/copilot-prompts/` - M365 Copilot Templates
- Optimized prompts for content discovery, learning journeys, and accessibility analysis
- Focus on **accessibility compliance (WCAG 2.1 AA)** and **multilingual support**

### `/src/frontend/` - React Web Application
- Modern React app for content exploration and learning journey visualization

### `/src/browser-extension/` - AI-Enhanced Browser Extension
- Chrome/Edge extension with AI integration for seamless content discovery

## Development Workflows

### Build & Run
```bash
# .NET Backend (primary development)
cd src/semantic-kernel-dotnet && dotnet run

# Full development stack
npm run dev  # Starts frontend + MCP server concurrently

# Individual components
npm run dev:frontend    # React app on port 3000
npm run dev:mcp-server  # MCP server
```

### Configuration Requirements
- **Required**: `OPENAI_API_KEY` environment variable
- **appsettings.json**: OpenAI model configuration (defaults to GPT-4)
- **Ports**: 5000/5001 (.NET), 3000 (React), 8080/8081 (extensions)

## Project-Specific Patterns

### 1. Accessibility-First Design
- **WCAG 2.1 AA compliance** is a core requirement across all components
- Use high contrast themes and screen reader support
- Include accessibility analysis in all content discovery operations

### 2. Multilingual Content Support
- Content discovery supports **14+ languages**
- Always consider cultural context and localization in AI prompts
- Use language-specific analysis for translation quality assessment

### 3. Microsoft Learn Integration via MCP
- **Model Context Protocol (MCP)** for official Microsoft Learn documentation access
- Use `MicrosoftLearnMCPPlugin` for authoritative content fetching
- Endpoints: `/api/contentdiscovery/mcp/search` and `/api/contentdiscovery/mcp/fetch`

### 4. Semantic Kernel Plugin Pattern
```csharp
// Register plugins in Program.cs
builder.Services.AddSingleton<ContentDiscoveryPlugin>();
kernel.Plugins.AddFromObject(contentPlugin, "ContentDiscovery");

// Plugin methods use [KernelFunction] attribute
[KernelFunction("discover_content")]
public async Task<string> DiscoverContentAsync(...)
```

### 5. Learning Journey Scoring System
- **100-300 point progressive scoring** for skill advancement
- **Multi-modal learning styles**: visual, auditory, kinesthetic, reading/writing
- Personalized pathways from beginner to advanced levels

## Integration Points

### External Dependencies
- **OpenAI GPT-4**: Primary AI model for content analysis
- **Microsoft Learn API**: Via MCP protocol for official documentation
- **YouTube API**: For video content discovery
- **GitHub API**: For code examples and repositories
- **RSS/Blog APIs**: For community content aggregation

### Cross-Component Communication
- **REST API**: Frontend ↔ Backend communication
- **Workspaces**: npm workspaces for monorepo management
- **Shared Types**: TypeScript interfaces shared between frontend and extension

## Developer Environment

### DevContainer Setup
- **Pre-configured**: .NET 8.0, Node.js 20, Azure CLI, GitHub CLI
- **VS Code Extensions**: C# DevKit, Semantic Kernel extension, accessibility linters
- **Auto-setup**: Run in GitHub Codespaces or VS Code Dev Containers

### Testing Strategy
- **Unit Tests**: Jest for frontend, xUnit for .NET backend
- **Integration Tests**: Test API endpoints with mock OpenAI responses
- **Accessibility Tests**: WCAG compliance checking in CI/CD

## Critical Conventions

### 1. Error Handling
- Use structured logging with `ILogger<T>` in .NET services
- Return appropriate HTTP status codes with descriptive error messages
- Include accessibility considerations in error responses

### 2. Content Discovery Flow
```csharp
// Standard pattern for content discovery
var request = new ContentDiscoveryRequest 
{ 
    AuthorName = "...", 
    AccessibilityNeeds = ["Screen Reader", "High Contrast"],
    Language = "en" 
};
var result = await kernelService.DiscoverContentAsync(request);
```

### 3. Health Monitoring
- Use `/health` endpoints for service monitoring
- Include OpenAI API connectivity in health checks
- Monitor plugin registration status

## Common Gotchas

1. **OpenAI API Key**: Must be configured or many features will fail silently
2. **Plugin Registration**: Plugins must be registered both in DI container and Kernel
3. **CORS Configuration**: Frontend requires `AllowAll` policy for development
4. **Accessibility**: Always test with screen readers and high contrast modes
5. **Build Dependencies**: Frontend requires `npm install` in workspace directories

## When Making Changes

- **AI Features**: Modify plugins in `/Plugins/` directory
- **API Endpoints**: Add controllers or extend `ContentDiscoveryController`
- **Prompts**: Update M365 Copilot templates in `/src/copilot-prompts/`
- **Frontend**: Use React best practices with accessibility hooks
- **Documentation**: Update relevant README files in component directories

Focus on **accessibility compliance**, **multilingual support**, and **official Microsoft integrations** when extending functionality.