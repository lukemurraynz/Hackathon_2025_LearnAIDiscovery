#!/bin/bash

# Microsoft Learn AI Discovery System - Post Start Script
# This script runs each time the development container starts

set -e

echo "🌟 Starting Microsoft Learn AI Discovery development environment..."

# Ensure proper permissions
sudo chown -R vscode:vscode /home/vscode/.nuget /home/vscode/.npm 2>/dev/null || true

# Display useful information
echo ""
echo "🎯 Microsoft Learn AI Discovery Development Environment"
echo "======================================================"
echo ""
echo "📂 Project Structure:"
echo "  • src/semantic-kernel-dotnet/ - C# Semantic Kernel backend"
echo "  • src/frontend/              - React frontend application"
echo "  • src/browser-extension/     - Chrome/Edge browser extension"
echo "  • src/copilot-prompts/       - M365 Copilot integration prompts"
echo ""
echo "🚀 Quick Start Commands:"
echo "  • start-api       - Start the .NET Semantic Kernel backend"
echo "  • start-frontend  - Start the React frontend development server"
echo "  • start-extension - Start the browser extension development server"
echo "  • build-all       - Build all projects"
echo "  • test-all        - Run all tests"
echo ""
echo "🔗 Available Services:"
echo "  • Frontend:        http://localhost:3000"
echo "  • API (HTTP):      http://localhost:5000"
echo "  • API (HTTPS):     https://localhost:5001"
echo "  • Swagger UI:      http://localhost:5000/swagger"
echo "  • Extension Dev:   http://localhost:8081"
echo ""
echo "📖 Documentation:"
echo "  • Development Guide: /workspace/DEVELOPMENT.md"
echo "  • API Documentation: /workspace/src/semantic-kernel-dotnet/README.md"
echo "  • Project README: /workspace/README.md"
echo ""
echo "🔧 Development Tools Available:"
echo "  • .NET 8.0 SDK with Semantic Kernel"
echo "  • Node.js 20 with npm/yarn/pnpm"
echo "  • TypeScript, ESLint, Prettier"
echo "  • Docker and Docker Compose"
echo "  • Azure CLI and GitHub CLI"
echo "  • PowerShell Core"
echo "  • Playwright for testing"
echo ""
echo "♿ Accessibility Features:"
echo "  • High contrast theme enabled"
echo "  • Screen reader support configured"
echo "  • Accessibility linting available"
echo "  • WCAG 2.1 AA compliance tools"
echo ""

# Check if environment variables are set for AI services
if [ -z "$OPENAI_API_KEY" ] && [ -z "$AZURE_OPENAI_API_KEY" ]; then
    echo "⚠️  AI Service Configuration:"
    echo "  Set OPENAI_API_KEY or AZURE_OPENAI_API_KEY environment variables"
    echo "  to enable AI-powered content discovery features."
    echo ""
fi

# Display current Git status if in a Git repository
if git rev-parse --git-dir > /dev/null 2>&1; then
    echo "📝 Git Status:"
    echo "  Current branch: $(git branch --show-current 2>/dev/null || echo 'unknown')"
    echo "  Last commit: $(git log -1 --pretty=format:'%h %s' 2>/dev/null || echo 'none')"
    echo ""
fi

# Check for package updates (non-blocking)
(
    echo "📦 Checking for package updates..."
    
    # Check .NET packages
    if command -v dotnet &> /dev/null && [ -f "/workspace/src/semantic-kernel-dotnet/SemanticKernel.ContentDiscovery.csproj" ]; then
        cd /workspace/src/semantic-kernel-dotnet
        echo "  • .NET packages status: $(dotnet list package --outdated --quiet 2>/dev/null | wc -l || echo '0') updates available"
        cd /workspace
    fi
    
    # Check npm packages
    if command -v npm &> /dev/null && [ -f "/workspace/package.json" ]; then
        outdated_count=$(npm outdated --json 2>/dev/null | jq '. | length' 2>/dev/null || echo "0")
        echo "  • npm packages status: $outdated_count updates available"
    fi
    
    echo ""
) &

# Welcome message with project-specific information
echo "🎉 Welcome to Microsoft Learn AI Discovery Development!"
echo ""
echo "This environment provides everything you need to develop the AI-powered"
echo "content discovery system with:"
echo "  • Official Microsoft Semantic Kernel integration"
echo "  • Microsoft Learn MCP Server connectivity"
echo "  • ISE Playbook compliance tools"
echo "  • Comprehensive accessibility support"
echo "  • Enterprise-grade development standards"
echo ""
echo "Get started by opening the command palette (Ctrl+Shift+P) and running:"
echo "  'Tasks: Run Task' to see available development tasks"
echo ""
echo "Happy coding! 🚀"
echo ""

# Create a simple task runner menu
cat > /workspace/.vscode/tasks.json << 'EOF'
{
    "version": "2.0.0",
    "tasks": [
        {
            "label": "Start API Backend",
            "type": "shell",
            "command": "dotnet",
            "args": ["run"],
            "options": {
                "cwd": "${workspaceFolder}/src/semantic-kernel-dotnet"
            },
            "group": "build",
            "presentation": {
                "echo": true,
                "reveal": "always",
                "focus": false,
                "panel": "new",
                "showReuseMessage": true,
                "clear": false
            },
            "problemMatcher": "$msCompile"
        },
        {
            "label": "Start Frontend",
            "type": "shell",
            "command": "npm",
            "args": ["run", "dev"],
            "options": {
                "cwd": "${workspaceFolder}/src/frontend"
            },
            "group": "build",
            "presentation": {
                "echo": true,
                "reveal": "always",
                "focus": false,
                "panel": "new",
                "showReuseMessage": true,
                "clear": false
            }
        },
        {
            "label": "Start Browser Extension",
            "type": "shell",
            "command": "npm",
            "args": ["run", "dev"],
            "options": {
                "cwd": "${workspaceFolder}/src/browser-extension"
            },
            "group": "build",
            "presentation": {
                "echo": true,
                "reveal": "always",
                "focus": false,
                "panel": "new",
                "showReuseMessage": true,
                "clear": false
            }
        },
        {
            "label": "Build All Projects",
            "type": "shell",
            "command": "npm",
            "args": ["run", "build"],
            "options": {
                "cwd": "${workspaceFolder}"
            },
            "group": "build",
            "presentation": {
                "echo": true,
                "reveal": "always",
                "focus": false,
                "panel": "shared",
                "showReuseMessage": true,
                "clear": true
            }
        },
        {
            "label": "Run All Tests",
            "type": "shell",
            "command": "npm",
            "args": ["test"],
            "options": {
                "cwd": "${workspaceFolder}"
            },
            "group": "test",
            "presentation": {
                "echo": true,
                "reveal": "always",
                "focus": false,
                "panel": "shared",
                "showReuseMessage": true,
                "clear": true
            }
        },
        {
            "label": "Restore .NET Packages",
            "type": "shell",
            "command": "dotnet",
            "args": ["restore"],
            "options": {
                "cwd": "${workspaceFolder}/src/semantic-kernel-dotnet"
            },
            "group": "build"
        },
        {
            "label": "Install npm Dependencies",
            "type": "shell",
            "command": "npm",
            "args": ["install"],
            "options": {
                "cwd": "${workspaceFolder}"
            },
            "group": "build"
        }
    ]
}
EOF

# Ensure VS Code workspace directory exists
mkdir -p /workspace/.vscode

# Set proper ownership
sudo chown -R vscode:vscode /workspace/.vscode

echo "✅ Development environment started successfully!"