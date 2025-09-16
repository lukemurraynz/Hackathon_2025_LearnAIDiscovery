# Microsoft Learn Content Discovery AI System

An AI-powered system for discovering, aggregating, and providing personalized learning journeys for Microsoft Learn content across multiple sources, languages, and learning styles.

## Overview

This system addresses the challenge of Microsoft Learn content being spread across various platforms (YouTube, Microsoft Learn documentation, blog sites) and provides an intelligent aggregation and discovery solution with accessibility and multilingual support.

## Key Features

- **AI-Powered Content Discovery**: Uses Semantic Kernel and MCP agents for intelligent content aggregation
- **M365 Copilot Integration**: Custom prompts for MVP contribution reporting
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

## 🚀 Quick Start

### Option 1: GitHub Codespaces (Recommended)
[![Open in GitHub Codespaces](https://github.com/codespaces/badge.svg)](https://codespaces.new/lukemurraynz/temp?quickstart=1)

1. Click the Codespaces badge above
2. Wait 3-5 minutes for the environment to initialize
3. Start developing immediately with all tools pre-configured!

### Option 2: VS Code Dev Containers
1. Install [VS Code](https://code.visualstudio.com/) and the [Dev Containers extension](https://marketplace.visualstudio.com/items?itemName=ms-vscode-remote.remote-containers)
2. Clone this repository
3. Open in VS Code and press `F1` → "Dev Containers: Reopen in Container"
4. Wait for the container to build (first time only)

### Option 3: Local Development
Requires: .NET 8.0 SDK, Node.js 20+, Git

```bash
# Clone the repository
git clone https://github.com/lukemurraynz/temp.git
cd temp

# Start the development servers
npm run dev
```

## 🛠️ Development Environment

The project includes a comprehensive development container with:

- **.NET 8.0 SDK** with Semantic Kernel support
- **Node.js 20** with npm, yarn, and pnpm
- **TypeScript, ESLint, Prettier** for code quality
- **VS Code extensions** for optimal development experience
- **Accessibility tools** and WCAG 2.1 AA compliance checking
- **Azure CLI & GitHub CLI** for deployment and integration
- **Docker-in-Docker** for container builds

### Available Commands
```bash
# Start individual services
start-api         # Start .NET Semantic Kernel backend
start-frontend    # Start React development server
start-extension   # Start browser extension development

# Development tasks
build-all         # Build all projects
test-all          # Run all tests
api               # Navigate to backend directory
frontend          # Navigate to frontend directory
```

## Project Structure

- `/src/copilot-prompts/` - M365 Copilot prompt templates
- `/src/semantic-kernel-dotnet/` - C# Semantic Kernel backend with ASP.NET Core API
- `/src/browser-extension/` - Chrome/Edge extension with AI features
- `/src/frontend/` - React web application
- `/docs/` - Documentation and guides
- `/.devcontainer/` - Development container configuration

## Getting Started

See individual component READMEs for setup instructions.

## Contributing

Please read our contributing guidelines before submitting pull requests.