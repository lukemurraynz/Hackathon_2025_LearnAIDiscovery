# Microsoft Learn AI Discovery - Development Container

This directory contains the development container configuration for the Microsoft Learn AI Discovery System. The development container provides a consistent, fully-configured development environment with all necessary tools and dependencies.

## 🚀 Quick Start

### Using GitHub Codespaces
1. Click "Code" → "Codespaces" → "Create codespace on main"
2. Wait for the environment to initialize (3-5 minutes)
3. Start developing immediately with all tools pre-configured!

### Using VS Code Dev Containers
1. Install the [Dev Containers extension](https://marketplace.visualstudio.com/items?itemName=ms-vscode-remote.remote-containers)
2. Open the project in VS Code
3. Press `F1` and select "Dev Containers: Reopen in Container"
4. Wait for the container to build and start

### Using Docker Compose
```bash
# Start the development environment
docker-compose up -d

# Attach to the workspace container
docker exec -it microsoft-learn-ai-discovery-dev bash
```

## 🛠️ What's Included

### Development Tools
- **.NET 8.0 SDK** - Official Microsoft Semantic Kernel support
- **Node.js 20** - With npm, yarn, and pnpm package managers
- **TypeScript** - Full type safety for frontend development
- **PowerShell Core** - Cross-platform scripting support
- **Git & GitHub CLI** - Version control and GitHub integration
- **Azure CLI** - Azure deployment and management tools
- **Docker-in-Docker** - Container building and deployment

### VS Code Extensions
- **C# DevKit** - Complete C# development experience
- **Semantic Kernel Extension** - AI development support
- **React & TypeScript** - Modern web development tools
- **ESLint & Prettier** - Code quality and formatting
- **GitLens & GitHub** - Enhanced Git integration
- **REST Client** - API testing and development
- **Docker & Azure** - Cloud deployment tools
- **Accessibility Tools** - WCAG compliance and testing
- **GitHub Copilot** - AI-powered code assistance

### Accessibility Features
- **High Contrast Theme** - Better visibility for all users
- **Screen Reader Support** - Optimized for assistive technologies
- **Accessibility Linting** - Built-in WCAG 2.1 AA compliance checking
- **Keyboard Navigation** - Full keyboard accessibility
- **Font Scaling** - Adjustable text size and line height

## 🔧 Configuration Files

### `devcontainer.json`
Main configuration file defining:
- Container features and tools
- VS Code extensions and settings
- Port forwarding configuration
- Environment variables
- Accessibility settings

### `docker-compose.yml`
Docker Compose configuration providing:
- Multi-service development environment
- Volume mounts for persistent data
- Network configuration
- Optional services (Redis, PostgreSQL)

### `post-create.sh`
Initialization script that:
- Installs additional development tools
- Sets up project dependencies
- Configures development certificates
- Creates helpful aliases and shortcuts
- Sets up accessibility features

### `post-start.sh`
Startup script that:
- Displays helpful information
- Checks environment configuration
- Creates VS Code tasks
- Shows available commands and services

## 🌐 Available Services

| Service | Port | Description |
|---------|------|-------------|
| React Frontend | 3000 | Main web application |
| .NET API (HTTP) | 5000 | Semantic Kernel backend |
| .NET API (HTTPS) | 5001 | Secure API endpoint |
| Swagger UI | 5000/swagger | API documentation |
| Extension Dev | 8081 | Browser extension development |

## 📦 Development Commands

The container includes helpful aliases for common development tasks:

### Project Navigation
- `api` - Navigate to C# Semantic Kernel backend
- `frontend` - Navigate to React frontend
- `extension` - Navigate to browser extension
- `docs` - Navigate to documentation

### Development Servers
- `start-api` - Start the .NET Semantic Kernel backend
- `start-frontend` - Start the React development server
- `start-extension` - Start browser extension development
- `build-all` - Build all projects
- `test-all` - Run all tests

### Git Shortcuts
- `gs` - git status
- `ga` - git add
- `gc` - git commit
- `gp` - git push
- `gl` - git pull

## 🔒 Security Features

### Development Certificates
- HTTPS development certificates are automatically generated and trusted
- Self-signed certificates for local development
- Secure API communication during development

### Environment Variables
The following environment variables can be configured:
- `OPENAI_API_KEY` - OpenAI API access for AI features
- `AZURE_OPENAI_ENDPOINT` - Azure OpenAI service endpoint
- `AZURE_OPENAI_API_KEY` - Azure OpenAI API key

### Container Security
- Non-root user (vscode) for enhanced security
- Seccomp profiles for container isolation
- Volume mounts for persistent development data

## 🧪 Testing Environment

### Automated Testing
- **xUnit** for .NET unit testing
- **Vitest** for frontend testing
- **Playwright** for end-to-end testing
- **Accessibility Testing** with axe-core integration

### Code Quality
- **ESLint** for TypeScript/JavaScript linting
- **.NET Analyzers** for C# code analysis
- **Prettier** for consistent code formatting
- **SonarLint** for security and quality analysis

## 🚀 Deployment Support

### Azure Integration
- Azure CLI pre-installed and configured
- Azure Container Registry support
- Azure App Service deployment tools
- Azure Functions development support

### Container Building
- Docker-in-Docker for container builds
- Multi-stage build support
- Container registry integration
- Kubernetes development tools

## ♿ Accessibility First Development

### Built-in Accessibility Tools
- **axe-linter** for real-time accessibility checking
- **High contrast themes** for better visibility
- **Screen reader testing** environment
- **Keyboard navigation** optimization tools

### WCAG 2.1 AA Compliance
- Automated accessibility auditing
- Color contrast validation
- Semantic HTML verification
- ARIA label checking

## 🤝 Contributing

### Code Standards
- Follow ISE Playbook guidelines
- Use provided linting and formatting tools
- Maintain accessibility compliance
- Write comprehensive tests

### Development Workflow
1. Use the development container for consistent environment
2. Follow Git flow for feature development
3. Run tests before committing changes
4. Use provided VS Code tasks for common operations

## 📚 Additional Resources

- [Development Guide](../DEVELOPMENT.md) - Detailed development instructions
- [API Documentation](../src/semantic-kernel-dotnet/README.md) - Backend API reference
- [ISE Playbook](https://microsoft.github.io/code-with-engineering-playbook/) - Microsoft engineering standards
- [Semantic Kernel Documentation](https://learn.microsoft.com/semantic-kernel/) - AI development guidance

## 🆘 Troubleshooting

### Container Issues
- Rebuild container: `Dev Containers: Rebuild Container`
- Clear cache: `Dev Containers: Rebuild Container Without Cache`
- Check Docker logs: `docker-compose logs workspace`

### Port Conflicts
- Check running processes: `sudo lsof -i :PORT`
- Modify port configuration in `docker-compose.yml`
- Restart the development container

### Permission Issues
- Run post-create script manually: `.devcontainer/post-create.sh`
- Check file ownership: `sudo chown -R vscode:vscode /workspace`
- Verify container user: `whoami` (should be 'vscode')

---

**Happy coding with accessibility and inclusivity in mind! 🎉**