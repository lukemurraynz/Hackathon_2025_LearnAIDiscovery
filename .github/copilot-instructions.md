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

## Azure Build, Provisioning & Deployment (Bicep + Azure Verified Modules)

Use Infrastructure-as-Code first. All Azure resources must be declared in Bicep using **Azure Verified Modules (AVM)** where available. Avoid manual portal drift.

### Target Azure Architecture (Recommended)
| Layer | Service | Rationale |
|-------|---------|-----------|
| API / AI Backend | Azure Container Apps (ACA) | Fast container deploys, Dapr/extensibility, scale-to-zero for cost | 
| Frontend | Azure Static Web Apps (SWA) or Storage Static Website + Front Door | Global edge caching, built-in CI, easy routing |
| Browser Extension Distribution | GitHub Releases / Edge Add-ons Store | Not Azure-hosted but pipeline-managed |
| Content Vector / Semantic (future) | Azure AI Search (optional future) | Native integration with SK for hybrid retrieval |
| Secrets & Keys | Azure Key Vault | Centralized secret + key management |
| Images | Azure Container Registry (ACR) | Secure private image store |
| Observability | Log Analytics + Azure Monitor (Diagnostic Settings) | Centralized logs/metrics |
| Identity | Managed Identity (System/User Assigned) | Eliminate embedded credentials |

### Repository Layout (Additions)
```
infra/
    main.bicep                 # Root orchestrator
    main.dev.parameters.json   # Dev parameters
    main.prod.parameters.json  # Prod parameters
    modules/
        containerApp.bicep       # Wrap / compose AVM module usage
        staticWebApp.bicep
        keyVault.bicep
        logAnalytics.bicep
        registry.bicep
```

### Bicep Authoring Principles
1. Prefer AVM module references (registry): `module containerApp 'br/public:avm/res/container-app/managed-environment:<version>' = { ... }`
2. **Pin versions** (no floating latest) for reproducibility.
3. Parameterize names, SKUs, and scaling thresholds; keep secure values as Key Vault secrets (not parameters).
4. Use consistent name prefixes: `cdai-<env>-<resource>`.
5. Emit outputs needed by app (e.g., `acrLoginServer`, `kvUri`).
6. Enable diagnostics via `Microsoft.Insights/diagnosticSettings` to Log Analytics for every deployable resource that supports it.
7. Use `what-if` in CI prior to apply for production branches.

### Environments
| Environment | Branch Trigger | Parameter File | Notes |
|-------------|----------------|----------------|-------|
| Dev | feature/* & PR | `main.dev.parameters.json` | Ephemeral or shared dev |
| Prod | main (tagged release) | `main.prod.parameters.json` | Requires manual approval & what-if review |

### Example Snippet (Container App via AVM – Simplified)
```
param env string
param location string = resourceGroup().location
param containerImage string
param ingressTargetPort int = 8080

module logAnalytics 'br/public:avm/res/operational-insights/workspace:0.2.0' = {
    name: 'law'
    params: {
        name: 'cdai-${env}-law'
        location: location
        retentionInDays: 30
    }
}

module acaEnv 'br/public:avm/res/container-app/managed-environment:0.2.0' = {
    name: 'acaenv'
    params: {
        name: 'cdai-${env}-env'
        location: location
        logsDestination: 'log-analytics'
        logAnalyticsWorkspaceId: logAnalytics.outputs.resourceId
    }
}

// Compose your app (could be separate module wrapper if complex)
resource app 'Microsoft.App/containerApps@2024-02-02-preview' = {
    name: 'cdai-${env}-api'
    location: location
    properties: {
        managedEnvironmentId: acaEnv.outputs.resourceId
        configuration: {
            ingress: {
                external: true
                targetPort: ingressTargetPort
            }
        }
        template: {
            containers: [
                {
                    name: 'api'
                    image: containerImage
                    env: [
                        { name: 'OPENAI_API_KEY' value: reference(keyVaultSecretId).value }
                    ]
                }
            ]
        }
    }
}
```
Use a Key Vault reference or Managed Identity for secrets; never inline secret values.

### Key Vault & Secret Flow
1. Provision Key Vault in Bicep (AVM: `avm/res/key-vault/vault`).
2. Grant access to system-assigned managed identity of Container App with an RBAC role or access policy.
3. Inject secret through environment variable using Key Vault reference (or mount if needed). Rotate without redeploying resources.

### CI/CD (GitHub Actions – Conceptual)
Workflow stages:
1. Lint & Build
     - `dotnet build --configuration Release`
     - `npm ci && npm run build` (frontend)
     - `bicep build infra/main.bicep`
2. Test
     - Run unit + integration + accessibility tests.
3. Container Build & Push
     - `docker build -t $ACR_LOGIN/cdai-api:${GIT_SHA}`
     - `docker push $ACR_LOGIN/cdai-api:${GIT_SHA}`
4. Infra What-If (Prod) / Deploy (Dev)
     - `az deployment group what-if` (prod pre-approval)
     - `az deployment group create` (apply)
5. App Deployment
     - Update Container App revision with new image if image tag changed.
6. Post-Deploy Smoke & Accessibility Scan.

### GitHub OIDC / Federated Auth
Configure a federated credential for the repo -> subscription; use `azure/login@v2` with `client-id`, `tenant-id`, `subscription-id` (no stored password/secret). This enables passwordless CI deployments.

### Security & Compliance
| Concern | Guidance |
|---------|----------|
| Secrets | Store only in Key Vault; use Managed Identity for retrieval |
| Least Privilege | Scope role assignments to resource group; avoid Owner role in pipelines |
| Egress Control | Restrict outbound with VNet integration (future enhancement) |
| Dependency Integrity | Enable Dependabot + `npm audit` + `dotnet list package --vulnerable` |
| Supply Chain | Sign container images (cosign) and verify before deploy |

### Observability
Configure:
- Structured logs (Serilog or built-in logger with JSON) forwarded to Log Analytics.
- Container App metrics (requests, errors, CPU) with alerts (HTTP 5xx rate, latency p95, AI call failures).
- Optional: OpenTelemetry exporter for distributed tracing.

### Performance & Cost Optimization
- Scale-to-zero backend for dev (ACA revision min replicas = 0; prod >= 1).
- Enable autoscale on HTTP concurrency & CPU.
- Use `sku: Free/Standard` for Static Web Apps depending on feature needs.
- Avoid over-retention: 30 day Log Analytics default unless auditing requires more.

### Deployment Quality Gates
1. PR: Lint, unit tests, accessibility tests, Bicep build.
2. Preview: Deploy ephemeral environment (name suffix = PR#) using same Bicep with param overrides.
3. Merge to main: Prod what-if diff must be < approved threshold; manual approval.
4. Post-deploy: Run smoke tests (`/health`), accessibility scan, rollback on failure.

### Rollback Strategy
- Keep previous container image tags (immutable by SHA).
- Use Container App revision history; set traffic back to previous revision on failure.
- Infra changes: use parameter file re-apply of prior commit (git tag for infra release).

### Checklist for Any Azure Deployment PR
- [ ] Bicep modules updated & versions pinned
- [ ] `what-if` screenshot / artifact attached (prod)
- [ ] No plaintext secrets committed
- [ ] Accessibility test results attached
- [ ] Added/updated monitoring & alert rules if new resource type introduced
- [ ] Documentation updated (this file or `infra/README.md`)

### Common Azure Pitfalls Avoided
1. Unpinned module versions -> drift (always pin AVM versions)
2. Hard-coded regions -> parameterize `location`
3. Secrets as parameters -> use Key Vault or Managed Identity
4. Orphaned resources after feature branch -> ephemeral env cleanup job
5. Missing diagnostic settings -> enforce module / policy to attach on deploy

### Future Enhancements (Optional Roadmap)
- Add Azure Policy or Deployment Stacks for guardrails.
- Introduce Azure AI Search for advanced semantic retrieval.
- Add caching layer (Azure Cache for Redis) if latency grows.
- Use Azure Front Door WAF for global edge + security.
- Add load testing workflow (e.g., Azure Load Testing) pre-prod.

> Note: If internal Azure best practice helper tools become available (e.g., automated lint), integrate them into CI before deployment stage.

---
These Azure sections guide consistent, secure, and scalable deployment using Bicep + Azure Verified Modules. Keep this file current when infra evolves.