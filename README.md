# Microsoft Learn Content Discovery AI System

An AI-powered system for discovering, aggregating, and providing personalized learning journeys for Microsoft Learn content across multiple sources, languages, and learning styles.

## 🚀 Quick Deploy with Azure Developer CLI

### Prerequisites

- [Azure Developer CLI (azd)](https://aka.ms/azd-install)
- [Azure CLI](https://docs.microsoft.com/en-us/cli/azure/install-azure-cli)
- Azure subscription with Contributor access
- Azure OpenAI access (preferred) or OpenAI API key (fallback)

### One-Command Deployment

```bash
# Clone and deploy
git clone https://github.com/lukemurraynz/temp.git
cd temp
azd up
```

The deployment will prompt you for:

- Environment name (e.g., `dev`, `prod`)
- Azure location (e.g., `eastus2`)
- Azure subscription

> **Note**: This system now uses Azure OpenAI with Managed Identity authentication by default for enhanced security. No API keys are required for the primary authentication method.

## 📋 Manual Setup

### 1. Environment Configuration

```bash
# Create a new environment
azd env new <environment-name>

# Set required configuration
azd env set AZURE_LOCATION "eastus2"

# Optional: Set OpenAI API key for fallback (if not using Azure OpenAI)
# azd env set OPENAI_API_KEY "<your-openai-api-key>"

# Optional: Enable Brave Search community sources
# Stored securely in Key Vault and injected into the API as BRAVE_SEARCH_API_KEY
# azd env set BRAVE_SEARCH_API_KEY "<your-brave-search-api-key>"
```

### 2. Deploy Infrastructure and Applications

```bash
# Deploy everything
azd up

# Or deploy individually
azd provision  # Deploy infrastructure only
azd deploy     # Deploy applications only
```

### 3. Verify Deployment

```bash
# Check deployment status
azd show

# Get service URLs
azd env get-values
```

## 🏗️ Architecture

The Azure deployment includes:

### Core Services

- **Azure Container Apps**: Hosts the .NET Semantic Kernel API
- **Azure OpenAI Service**: AI language model with managed identity authentication
- **Azure Static Web Apps**: Hosts the React frontend
- **Azure Container Registry**: Stores container images
- **Azure Key Vault**: Manages configuration and secrets securely

### Supporting Services

- **Log Analytics Workspace**: Centralized logging
- **Application Insights**: Application performance monitoring
- **Managed Identities**: Secure service-to-service authentication

## 🔐 Authentication & Security

The system uses **Azure OpenAI with Managed Identity** as the primary authentication method for enhanced security:

- **Primary**: Azure OpenAI with system-assigned managed identity (no API keys required)
- **Fallback**: OpenAI with API key (for development/testing)
- **RBAC**: Container App has "Cognitive Services OpenAI User" role assignment
- **Zero Trust**: All authentication through Azure AD identity

> For detailed authentication documentation, see [docs/MANAGED_IDENTITY_AUTHENTICATION.md](docs/MANAGED_IDENTITY_AUTHENTICATION.md)

## Overview

This system addresses the challenge of Microsoft Learn content being spread across various platforms (YouTube, Microsoft Learn documentation, blog sites) and provides an intelligent aggregation and discovery solution with accessibility and multilingual support.

## Key Features

- **AI-Powered Content Discovery**: Uses Semantic Kernel and MCP agents for intelligent content aggregation
- **Learning Journey Mapping**: Personalized pathways from beginner to advanced
- **Multi-Language Support**: Content discovery and presentation in multiple languages
- **Accessibility First**: Design for various learning styles and accessibility needs
- **Browser Extension**: AI-integrated extension for seamless content discovery
- **Modern Frontend**: React-based web application for content exploration

## Architecture

```
┌─────────────────┐    ┌─────────────────┐    ┌─────────────────┐
│   Frontend UI   │    │ Browser Ext.    │    │  M365 Copilot   │
│   (React)       │    │ (AI-Enhanced)   │    │   Prompts       │
└─────────────────┘    └─────────────────┘    └─────────────────┘
         │                       │                       │
         └───────────────────────┼───────────────────────┘
                                 │
         ┌─────────────────────────────────────────────────┐
         │         Semantic Kernel C# Backend              │
         │     (Official Microsoft Implementation)         │
         └─────────────────────────────────────────────────┘
                                 │
    ┌────────────┬────────────────┼────────────────┬─────────────┐
    │            │                │                │             │
┌───▼───┐  ┌────▼────┐  ┌────────▼────────┐  ┌───▼───┐  ┌─────▼─────┐
│ Learn │  │ YouTube │  │    Blog Sites   │  │GitHub │  │   Other   │
│ Docs  │  │   API   │  │   (RSS/API)     │  │ API   │  │ Sources   │
└───────┘  └─────────┘  └─────────────────┘  └───────┘  └───────────┘
```

## 🛠️ Development Environment

### Option 1: GitHub Codespaces (Recommended)

[![Open in GitHub Codespaces](https://github.com/codespaces/badge.svg)](https://codespaces.new/lukemurraynz/temp?quickstart=1)

### Option 2: VS Code Dev Containers

1. Install [VS Code](https://code.visualstudio.com/) and the [Dev Containers extension](https://marketplace.visualstudio.com/items?itemName=ms-vscode-remote.remote-containers)
2. Clone this repository
3. Open in VS Code and press `F1` → "Dev Containers: Reopen in Container"

### Option 3: Local Development

Requires: .NET 9.0 SDK, Node.js 20+, Git

```bash
# Clone the repository
git clone https://github.com/lukemurraynz/temp.git
cd temp

# Start the development servers
npm run dev
```

## Project Structure

- `/src/semantic-kernel-dotnet/` - C# Semantic Kernel backend with ASP.NET Core API
- `/src/browser-extension/` - Chrome/Edge extension with AI features
- `/src/frontend/` - React web application
- `/infra/` - Azure infrastructure as code (Bicep)
- `/docs/` - Documentation and guides
- `/.devcontainer/` - Development container configuration

## 💡 Development Workflow

### Local Development

```bash
# Start backend
cd src/semantic-kernel-dotnet && dotnet run

# Start frontend (in another terminal)
cd src/frontend && npm run dev
```

### Deploy Changes

```bash
# Deploy all changes
azd deploy

# Deploy specific service
azd deploy api
azd deploy web
```

## 📚 Documentation

- [Azure Deployment Guide](./docs/AZURE_DEPLOYMENT.md) - Comprehensive deployment instructions
- [Infrastructure Overview](./infra/README.md) - Infrastructure architecture and configuration
- [Accessibility Guide](./docs/ACCESSIBILITY.md) - Accessibility features and compliance

## 🔧 Configuration

### Environment Variables

- `OPENAI_API_KEY` - Required for AI functionality
- `AZURE_LOCATION` - Azure region for deployment
- `AZURE_ENV_NAME` - Environment name (dev, prod)

### Monitoring

- Application Insights for telemetry
- Log Analytics for centralized logging
- Health checks at `/health` endpoint

## 🤝 Contributing

1. Fork the repository
2. Create a feature branch
3. Make your changes
4. Test locally with `azd deploy`
5. Submit a pull request

## 📄 License

MIT License - see [LICENSE](LICENSE) file for details

## 🆘 Support

- [Azure Developer CLI Documentation](https://docs.microsoft.com/en-us/azure/developer/azure-developer-cli/)
- [Azure Container Apps Documentation](https://docs.microsoft.com/en-us/azure/container-apps/)
- [GitHub Issues](https://github.com/lukemurraynz/temp/issues)
