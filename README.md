# Azure Updates PowerPoint Generator

A streamlined .NET solution for automatically generating comprehensive PowerPoint presentations from Azure RSS feeds using AI-powered content analysis and progressive audience targeting.

## 🎯 Features

- **📊 AI-Powered Content Analysis**: Uses Microsoft Semantic Kernel for intelligent content enrichment and business impact assessment
- **📋 Comprehensive Single Presentations**: Generates single presentations with progressive sections for Executive, Event Information, and Technical audiences
- **🔗 Comprehensive RSS Feed Management**: Monitors multiple Azure feeds with easy configuration
- **⚡ Azure Functions Runtime**: Serverless execution with timer-triggered monitoring
- **📝 Structured Content Enrichment**: Extracts key insights, action items, and risk assessments
- **🧠 Semantic Kernel Integration**: Appropriately leveraged for content analysis without over-engineering

## 🏗️ Architecture

### Core Services
- **AzureUpdatesService**: Orchestrates update processing and comprehensive presentation generation
- **RssParsingService**: Handles RSS feed parsing and update categorization  
- **ContentAnalysisService**: AI-powered content analysis using Semantic Kernel for structured insights
- **PowerPointService**: Generates comprehensive presentations with multiple audience sections

### Azure Functions
- **HTTP API Functions**: RESTful endpoints for presentation generation and content analysis
- **RSS Monitor Function**: Timer-triggered feed monitoring 
- **Feed Test Function**: RSS feed health checking

## 📋 Presentation Structure

The solution generates a single comprehensive presentation with three progressive sections:

### 1. Executive Summary Section
- High-level business impact overview
- Key metrics and priority items  
- Strategic implications and recommendations
- *Designed for C-level and senior management*

### 2. Event Information Section
- Detailed description of each update
- What's changing and when
- Customer impact assessment
- *Designed for general stakeholders and middle management*

### 3. Technical Information Section
- Implementation details and technical requirements
- Required actions and timelines
- Risk assessment and mitigation strategies
- *Designed for technical teams and implementers*

This progressive structure allows different audiences to read the sections most relevant to them within the same document.

## 🚀 Quick Start

```bash
# Clone the repository
git clone https://github.com/lukemurraynz/temp.git
cd temp/src-dotnet

# Build the solution
dotnet build

# Configure environment variables (copy and edit)
cp local.settings.json.example local.settings.json
# Edit local.settings.json with your Azure OpenAI credentials

# Run the Azure Functions locally
func start
```

## 🔧 API Endpoints

### Generate Presentations
```bash
# Generate comprehensive presentation with all sections
curl -X POST http://localhost:7071/api/GeneratePresentations \
  -H 'Content-Type: application/json' \
  -d '{"maxUpdates": 5, "daysLookback": 7}'

# Download presentation directly
curl 'http://localhost:7071/api/DownloadPresentation?maxUpdates=5&daysLookback=7&title=Weekly%20Update'
```

### Content Analysis
```bash
# Enrich individual content
curl -X POST http://localhost:7071/api/EnrichContent \
  -H 'Content-Type: application/json' \
  -d '{"id":"test", "title":"New Azure Service", "description":"Service description"}'
```

### Health Checks
```bash
# Test RSS feeds
curl http://localhost:7071/api/TestFeeds

# Health check
curl http://localhost:7071/api/HealthCheck

# Get latest updates (from RSS)
curl 'http://localhost:7071/api/GetLatestUpdates?maxUpdates=5&daysLookback=7'
```

## 💻 Technology Stack

- **Platform**: .NET 8, Azure Functions (Isolated)
- **AI/ML**: Microsoft Semantic Kernel with Azure OpenAI (GPT-4o)
- **RSS Processing**: System.ServiceModel.Syndication
- **Configuration**: JSON-based feed management
- **Dependencies**: Minimal, focused package set (8 core packages)
- **Logging**: Application Insights integration

## 📁 Project Structure

```
src-dotnet/
├── Functions/               # Azure Functions endpoints
│   ├── HttpApiFunction.cs   # REST API endpoints
│   ├── RssFeedTestFunction.cs
│   └── RssMonitorFunction.cs
├── Services/               # Core business logic
│   ├── AzureUpdatesService.cs      # Main orchestration
│   ├── RssParsingService.cs        # Feed processing
│   ├── ContentAnalysisService.cs   # AI content analysis
│   ├── PowerPointService.cs        # Presentation generation
│   └── IServices.cs               # Interface definitions
├── Models/                # Data models
│   ├── AzureUpdateModels.cs       # Core entities
│   └── RssFeedModels.cs          # Feed configuration
├── rss-feeds.json         # RSS feed configuration
└── AzureUpdatesGenerator.csproj
```

## ⚙️ Configuration

### RSS Feeds
Edit `rss-feeds.json` to add/remove RSS feeds:

```json
{
  "feeds": [
    {
      "id": "azure-blog",
      "name": "Microsoft Azure Blog",
      "url": "https://azure.microsoft.com/en-us/blog/feed/",
      "enabled": true,
      "priority": "high",
      "category": "announcements"
    }
  ]
}
```

### Azure OpenAI
Configure in `local.settings.json`:

```json
{
  "Values": {
    "AzureOpenAI:Endpoint": "https://your-openai.openai.azure.com",
    "AzureOpenAI:DeploymentName": "gpt-4o"
  }
}
```

## 🎯 Key Improvements

- **✅ Simplified Architecture**: Clean .NET-only codebase
- **✅ Semantic Kernel Integration**: Appropriate AI enhancement without over-engineering
- **✅ Persona-Based Content**: Tailored presentations for different audiences
- **✅ Structured Analysis**: Rich content insights and business impact assessment
- **✅ Easy Extensibility**: Simple to add new personas or analysis types
- **✅ Robust Feed Management**: Multiple Azure RSS feeds with health monitoring

## 📊 Content Analysis Features

The ContentAnalysisService provides:

- **Executive Summary**: Business-focused insights
- **Technical Details**: Implementation specifics
- **Business Impact**: Operational considerations
- **Action Items**: Required customer actions
- **Risk Assessment**: Change impact evaluation
- **Timeline Recommendations**: Implementation guidance

## Alternative Domain Uses

See [DOMAIN_IDEAS.md](./docs/DOMAIN_IDEAS.md) for comprehensive list of additional use cases for azureupdates.com.

## Documentation

- [Architecture Guide](./docs/ARCHITECTURE.md)
- [Deployment Guide](./docs/DEPLOYMENT.md)
- [API Reference](./docs/API.md)
- [Contributing Guidelines](./CONTRIBUTING.md)

## License

MIT License - see [LICENSE](./LICENSE) file for details.