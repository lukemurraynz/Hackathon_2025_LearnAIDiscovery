#!/bin/bash

# Microsoft Learn AI Discovery System - Post Create Script
# This script runs after the development container is created

set -e

echo "🚀 Setting up Microsoft Learn AI Discovery development environment..."

# Update package lists
sudo apt-get update

# Install additional development tools
sudo apt-get install -y \
    curl \
    wget \
    unzip \
    jq \
    tree \
    htop \
    vim \
    nano \
    git-flow \
    build-essential \
    libssl-dev \
    libffi-dev \
    python3-dev \
    python3-pip

# Install PowerShell for cross-platform scripting
wget -q "https://packages.microsoft.com/config/ubuntu/$(lsb_release -rs)/packages-microsoft-prod.deb"
sudo dpkg -i packages-microsoft-prod.deb
sudo apt-get update
sudo apt-get install -y powershell
rm packages-microsoft-prod.deb

# Configure Git (if not already configured)
if ! git config --global user.name > /dev/null 2>&1; then
    echo "⚙️  Please configure Git with your name and email:"
    echo "  git config --global user.name 'Your Name'"
    echo "  git config --global user.email 'your.email@example.com'"
fi

# Trust HTTPS development certificates
echo "🔒 Setting up HTTPS development certificates..."
if command -v dotnet &> /dev/null; then
    dotnet dev-certs https --trust
fi

# Install global .NET tools
echo "🔧 Installing .NET global tools..."
dotnet tool install -g Microsoft.Web.LibraryManager.Cli
dotnet tool install -g dotnet-ef
dotnet tool install -g dotnet-dump
dotnet tool install -g dotnet-trace
dotnet tool install -g Microsoft.dotnet-httprepl

# Install global Node.js tools
echo "📦 Installing Node.js global tools..."
npm install -g \
    npm@latest \
    yarn \
    pnpm \
    typescript \
    ts-node \
    eslint \
    prettier \
    concurrently \
    npm-check-updates \
    serve \
    http-server

# Install Playwright browsers for testing
echo "🎭 Installing Playwright browsers..."
npx playwright install

# Set up workspace permissions
echo "📁 Setting up workspace permissions..."
sudo chown -R vscode:vscode /workspace
sudo chmod -R 755 /workspace

# Restore .NET packages for the semantic kernel backend
echo "📦 Restoring .NET packages..."
if [ -f "/workspace/src/semantic-kernel-dotnet/SemanticKernel.ContentDiscovery.csproj" ]; then
    cd /workspace/src/semantic-kernel-dotnet
    dotnet restore
    cd /workspace
fi

# Install npm dependencies for all Node.js projects
echo "📦 Installing npm dependencies..."

# Root workspace dependencies
if [ -f "/workspace/package.json" ]; then
    npm install
fi

# Frontend dependencies
if [ -f "/workspace/src/frontend/package.json" ]; then
    cd /workspace/src/frontend
    npm install
    cd /workspace
fi

# Browser extension dependencies
if [ -f "/workspace/src/browser-extension/package.json" ]; then
    cd /workspace/src/browser-extension
    npm install
    cd /workspace
fi

# Set up VS Code settings for better accessibility
echo "♿ Setting up accessibility features..."
mkdir -p /home/vscode/.vscode-server/data/User
cat > /home/vscode/.vscode-server/data/User/settings.json << 'EOF'
{
  "accessibility.signals.sounds.volume": 0.5,
  "workbench.colorTheme": "Default High Contrast",
  "editor.accessibilitySupport": "on",
  "editor.fontSize": 14,
  "editor.lineHeight": 1.6,
  "workbench.fontAliasing": "antialiased",
  "terminal.integrated.fontSize": 14
}
EOF

# Create useful aliases
echo "🔗 Setting up helpful aliases..."
cat >> /home/vscode/.bashrc << 'EOF'

# Microsoft Learn AI Discovery aliases
alias ll='ls -alF'
alias la='ls -A'
alias l='ls -CF'
alias ..='cd ..'
alias ...='cd ../..'

# Project-specific aliases
alias start-api='cd /workspace/src/semantic-kernel-dotnet && dotnet run'
alias start-frontend='cd /workspace/src/frontend && npm run dev'
alias start-extension='cd /workspace/src/browser-extension && npm run dev'
alias build-all='cd /workspace && npm run build'
alias test-all='cd /workspace && npm test'

# Development shortcuts
alias api='cd /workspace/src/semantic-kernel-dotnet'
alias frontend='cd /workspace/src/frontend'
alias extension='cd /workspace/src/browser-extension'
alias docs='cd /workspace/docs'

# Git shortcuts
alias gs='git status'
alias ga='git add'
alias gc='git commit'
alias gp='git push'
alias gl='git pull'
alias gd='git diff'

# Docker shortcuts
alias dps='docker ps'
alias dpa='docker ps -a'
alias di='docker images'
alias dc='docker-compose'
alias dcup='docker-compose up'
alias dcdown='docker-compose down'

# .NET shortcuts
alias dr='dotnet run'
alias db='dotnet build'
alias dt='dotnet test'
alias dw='dotnet watch run'

# npm shortcuts
alias ni='npm install'
alias ns='npm start'
alias nt='npm test'
alias nb='npm run build'
alias nd='npm run dev'

echo "🎯 Microsoft Learn AI Discovery development environment ready!"
EOF

# Set up zsh aliases if zsh is the default shell
if [ "$SHELL" = "/bin/zsh" ] || [ "$SHELL" = "/usr/bin/zsh" ]; then
    cp /home/vscode/.bashrc /home/vscode/.zshrc
fi

# Create development documentation
echo "📖 Creating development quick start guide..."
cat > /workspace/DEVELOPMENT.md << 'EOF'
# Microsoft Learn AI Discovery - Development Guide

Welcome to the Microsoft Learn AI Discovery development environment! This guide will help you get started quickly.

## 🚀 Quick Start

### Starting the Development Servers

1. **Start the .NET API Backend:**
   ```bash
   start-api
   # or manually:
   cd src/semantic-kernel-dotnet && dotnet run
   ```

2. **Start the React Frontend:**
   ```bash
   start-frontend
   # or manually:
   cd src/frontend && npm run dev
   ```

3. **Start the Browser Extension (optional):**
   ```bash
   start-extension
   # or manually:
   cd src/browser-extension && npm run dev
   ```

### Useful Aliases

- `api` - Navigate to API directory
- `frontend` - Navigate to frontend directory
- `extension` - Navigate to browser extension directory
- `build-all` - Build all projects
- `test-all` - Run all tests

## 🔧 Development Tools

### Available Ports
- **3000** - React Frontend
- **5000** - .NET API (HTTP)
- **5001** - .NET API (HTTPS)
- **8080** - Additional services
- **8081** - Browser extension dev server

### Testing APIs
Use the `SemanticKernel.ContentDiscovery.http` file in the API project to test endpoints with the REST Client extension.

### Code Quality
- ESLint and Prettier are configured for TypeScript/React code
- .NET Analyzers are enabled for C# code
- Accessibility linting is available via axe-linter

## 📚 Project Structure

```
src/
├── semantic-kernel-dotnet/  # C# Semantic Kernel backend
├── frontend/               # React frontend application
├── browser-extension/      # Chrome/Edge browser extension
└── copilot-prompts/       # M365 Copilot integration prompts
```

## 🔍 Debugging

### .NET API
- Use F5 in VS Code to start debugging the API
- Breakpoints work in Controllers, Services, and Plugins

### React Frontend
- Use the browser developer tools
- React Developer Tools extension is recommended

## 🧪 Testing

### .NET Tests
```bash
cd src/semantic-kernel-dotnet
dotnet test
```

### Frontend Tests
```bash
cd src/frontend
npm test
```

### Accessibility Testing
Use the axe-linter extension or run accessibility audits in browser dev tools.

## 📦 Building for Production

```bash
# Build all components
npm run build

# Individual builds
npm run build:frontend
npm run build:extension
cd src/semantic-kernel-dotnet && dotnet build --configuration Release
```

## 🌟 Features

### Microsoft Learn MCP Server Integration
The system integrates with Microsoft's official Learn MCP Server for real-time documentation access.

### Accessibility First
All components are built with WCAG 2.1 AA compliance in mind.

### ISE Playbook Compliance
The codebase follows Microsoft's ISE Playbook standards for enterprise development.

Happy coding! 🎉
EOF

# Set proper ownership for all created files
sudo chown -R vscode:vscode /home/vscode
sudo chown -R vscode:vscode /workspace

echo "✅ Microsoft Learn AI Discovery development environment setup complete!"
echo ""
echo "📖 Check out DEVELOPMENT.md for a quick start guide"
echo "🚀 Use the helpful aliases like 'start-api', 'start-frontend', etc."
echo "🔧 VS Code is configured with all necessary extensions"
echo "♿ Accessibility features are enabled by default"
echo ""
echo "Happy coding! 🎉"