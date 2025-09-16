# Microsoft Learn Content Discovery - Semantic Kernel C#

A production-ready AI-powered content discovery system built with **Microsoft Semantic Kernel C#** for finding and analyzing Microsoft Learn content across multiple sources.

## Overview

This implementation replaces the previous TypeScript version with an officially supported C# Semantic Kernel backend, providing:

- **Official Microsoft Support**: Uses the officially supported Semantic Kernel for .NET
- **Enterprise-Grade**: Built with ASP.NET Core for production scalability
- **AI-Powered Analysis**: Leverages OpenAI GPT-4 for intelligent content discovery
- **Accessibility Focus**: WCAG 2.1 AA compliance analysis and recommendations
- **Multilingual Support**: Content discovery and analysis in 14+ languages

## Features

### 🔍 Content Discovery
- Discovers content from Microsoft Learn, YouTube, GitHub, blogs, and community sources
- **Microsoft Learn MCP Integration**: Official Microsoft Learn documentation via Model Context Protocol
- Intelligent content classification and categorization
- Accessibility compliance assessment (WCAG 2.1 A/AA/AAA)
- Multilingual content analysis and translation quality assessment

### 🎓 Learning Journey Creation
- Personalized learning paths based on skill level and learning style
- Progressive skill building with 100-300 point scoring system
- Multi-modal content recommendations (visual, auditory, kinesthetic, reading/writing)
- Cultural adaptations and accessibility accommodations

### ⚡ Content Quality Assessment
- Technical accuracy and pedagogical effectiveness evaluation
- Accessibility compliance scoring
- Cultural sensitivity and inclusivity analysis
- Actionable improvement recommendations

## Architecture

```
┌─────────────────────────────────────────────────────────┐
│                  ASP.NET Core API                       │
│                (C# Controllers)                         │
└─────────────────────┬───────────────────────────────────┘
                      │
┌─────────────────────▼───────────────────────────────────┐
│              Semantic Kernel Service                    │
│                 (Official C# SDK)                       │
└─────────────────────┬───────────────────────────────────┘
                      │
        ┌─────────────┼─────────────┐
        │             │             │
┌───────▼───┐  ┌──────▼──────┐  ┌───▼────────┐
│ Content   │  │  Learning   │  │ Plugins &  │
│Discovery  │  │  Journey    │  │ Functions  │
│ Plugin    │  │  Plugin     │  │            │
└───────────┘  └─────────────┘  └────────────┘
                      │
                ┌─────▼─────┐
                │  OpenAI   │
                │  GPT-4    │
                └───────────┘
```

## API Endpoints

### Content Discovery
```http
POST /api/contentdiscovery/discover
```
Discovers Microsoft Learn content based on author and criteria.

### Learning Journey Creation
```http
POST /api/contentdiscovery/learning-journey
```
Creates personalized learning paths with accessibility support.

### Content Quality Assessment
```http
POST /api/contentdiscovery/assess-quality
```
Evaluates content for quality, accessibility, and inclusivity.

### Microsoft Learn MCP Search
```http
POST /api/contentdiscovery/mcp/search
```
Searches Microsoft Learn documentation using the official MCP Server.

### Microsoft Learn MCP Fetch
```http
POST /api/contentdiscovery/mcp/fetch
```
Fetches specific Microsoft Learn documentation pages via MCP.

### Health Check
```http
GET /api/contentdiscovery/health
GET /health
```
Service health and status information.

## Configuration

### Environment Variables
```bash
OPENAI_API_KEY=your-openai-api-key
```

### appsettings.json
```json
{
  "OpenAI": {
    "ApiKey": "your-openai-api-key",
    "ModelId": "gpt-4"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  }
}
```

## Getting Started

### Prerequisites
- .NET 8.0 or later
- OpenAI API key
- Visual Studio 2022 or VS Code

### Installation
```bash
cd src/semantic-kernel-dotnet
dotnet restore
dotnet build
```

### Running the Application
```bash
# Development
dotnet run

# With environment variable
OPENAI_API_KEY=your-key dotnet run

# Production
dotnet run --environment Production
```

The API will be available at:
- **Development**: `https://localhost:7000` or `http://localhost:5000`
- **Swagger UI**: Available at root URL in development mode

## Usage Examples

### Discover Content
```bash
curl -X POST "https://localhost:7000/api/contentdiscovery/discover" \
  -H "Content-Type: application/json" \
  -d '{
    "authorName": "Luke Murray",
    "productFilter": "Azure",
    "language": "en",
    "accessibilityNeeds": ["Screen Reader", "High Contrast"]
  }'
```

### Create Learning Journey
```bash
curl -X POST "https://localhost:7000/api/contentdiscovery/learning-journey" \
  -H "Content-Type: application/json" \
  -d '{
    "topic": "Azure DevOps",
    "currentLevel": "beginner",
    "targetLevel": "advanced",
    "learningStyle": "mixed",
    "language": "en"
  }'
```

## Key Advantages of C# Implementation

### ✅ Official Microsoft Support
- **Semantic Kernel C#**: Officially supported by Microsoft
- **Regular Updates**: Continuous improvements and new features
- **Enterprise Support**: Production-ready with Microsoft backing

### ✅ Performance & Scalability
- **Native .NET Performance**: Optimized for high-throughput scenarios
- **Memory Management**: Efficient memory usage and garbage collection
- **Async/Await**: Native asynchronous programming support

### ✅ Enterprise Features
- **Dependency Injection**: Built-in IoC container
- **Configuration Management**: Flexible configuration system
- **Logging & Monitoring**: Comprehensive observability
- **Health Checks**: Built-in health monitoring endpoints

### ✅ Developer Experience
- **Strong Typing**: Compile-time error checking
- **IntelliSense**: Rich IDE support and autocompletion
- **Debugging**: Advanced debugging capabilities
- **Testing**: Robust unit testing framework support

## Deployment

### Azure App Service
```bash
# Publish for Azure
dotnet publish -c Release -o ./publish

# Deploy to Azure App Service
az webapp deployment source config-zip \
  --resource-group myResourceGroup \
  --name myapp \
  --src ./publish.zip
```

### Docker
```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY . .
RUN dotnet restore
RUN dotnet build -c Release -o /app/build

FROM build AS publish
RUN dotnet publish -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "SemanticKernel.ContentDiscovery.dll"]
```

## Contributing

1. Follow Microsoft coding standards and guidelines
2. Ensure all code is strongly typed and documented
3. Include unit tests for new functionality
4. Maintain accessibility compliance (WCAG 2.1 AA)
5. Support multilingual scenarios

## License

This project follows Microsoft open source licensing standards.