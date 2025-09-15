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
         │            Semantic Kernel Core                 │
         │        (AI Orchestration Layer)                 │
         └─────────────────────────────────────────────────┘
                                 │
         ┌─────────────────────────────────────────────────┐
         │              MCP Server                         │
         │    (Model Context Protocol)                     │
         └─────────────────────────────────────────────────┘
                                 │
    ┌────────────┬────────────────┼────────────────┬─────────────┐
    │            │                │                │             │
┌───▼───┐  ┌────▼────┐  ┌────────▼────────┐  ┌───▼───┐  ┌─────▼─────┐
│ Learn │  │ YouTube │  │    Blog Sites   │  │GitHub │  │   Other   │
│ Docs  │  │   API   │  │   (RSS/API)     │  │ API   │  │ Sources   │
└───────┘  └─────────┘  └─────────────────┘  └───────┘  └───────────┘
```

## Project Structure

- `/src/copilot-prompts/` - M365 Copilot prompt templates
- `/src/semantic-kernel/` - AI orchestration and content analysis
- `/src/mcp-server/` - Model Context Protocol server implementation
- `/src/browser-extension/` - Chrome/Edge extension with AI features
- `/src/frontend/` - React web application
- `/src/shared/` - Shared utilities and types
- `/docs/` - Documentation and guides

## Getting Started

See individual component READMEs for setup instructions.

## Contributing

Please read our contributing guidelines before submitting pull requests.