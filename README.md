# Azure Updates Solution

A comprehensive AI-powered solution for generating customer-facing PowerPoint presentations based on Azure updates, leveraging the latest Azure and AI technologies.

## Overview

This solution transforms Azure updates from the official RSS feed into professionally branded PowerPoint presentations suitable for customer-facing use. The system performs deep research, analysis, and content generation using Azure OpenAI and Microsoft Graph APIs.

## Architecture

### High-Level Components

1. **Data Ingestion Layer**
   - Azure Updates RSS Feed Parser
   - Microsoft Events API Integration
   - Service Retirement Notifications
   - Regional Updates Tracker

2. **AI Processing Layer**
   - Azure OpenAI GPT-4o for content analysis
   - Deep research and context enrichment
   - Content summarization and insights generation
   - Microsoft-branded template application

3. **Presentation Generation Layer**
   - Microsoft Graph PowerPoint API
   - Dynamic slide creation
   - Professional Microsoft branding
   - Multi-format output support

4. **Automation & Orchestration**
   - Azure Functions for serverless processing
   - Event-driven architecture
   - Scheduled batch processing
   - Real-time update notifications

## Quick Start

```bash
# Clone the repository
git clone https://github.com/lukemurraynz/temp.git
cd temp

# Install dependencies
pip install -r requirements.txt

# Configure environment variables
cp .env.example .env
# Edit .env with your Azure credentials

# Test the solution (works without external dependencies)
python test_functionality.py

# Run the full solution (requires Azure services)
python src/main.py
```

## Demo & Testing

To see the solution in action without setting up Azure services:

```bash
# Run the basic functionality test
python test_functionality.py

# Check the generated output
ls test_output/
cat test_output/test_summary_*.md
```

This will demonstrate:
- ✅ RSS parsing and categorization
- ✅ AI content structure generation  
- ✅ PowerPoint slide creation
- ✅ Complete workflow orchestration
- ✅ JSON output generation

## Features

### Core Capabilities
- ✅ Automated Azure updates monitoring
- ✅ AI-powered content research and analysis
- ✅ Professional PowerPoint generation
- ✅ Microsoft-branded templates
- ✅ Multi-source data aggregation
- ✅ Event correlation and scheduling

### Advanced Features
- 🔄 Real-time update processing
- 🔄 Custom audience targeting
- 🔄 Multi-language support
- 🔄 Analytics and insights dashboard
- 🔄 Automated distribution

## Technology Stack

- **Cloud Platform**: Microsoft Azure
- **AI/ML**: Azure OpenAI Service (GPT-4o)
- **APIs**: Microsoft Graph, Azure REST APIs
- **Compute**: Azure Functions (Python)
- **Storage**: Azure Blob Storage, Azure Cosmos DB
- **Authentication**: Microsoft Entra ID
- **Monitoring**: Azure Application Insights

## Alternative Domain Uses

See [DOMAIN_IDEAS.md](./docs/DOMAIN_IDEAS.md) for comprehensive list of additional use cases for azureupdates.com.

## Documentation

- [Architecture Guide](./docs/ARCHITECTURE.md)
- [Deployment Guide](./docs/DEPLOYMENT.md)
- [API Reference](./docs/API.md)
- [Contributing Guidelines](./CONTRIBUTING.md)

## License

MIT License - see [LICENSE](./LICENSE) file for details.