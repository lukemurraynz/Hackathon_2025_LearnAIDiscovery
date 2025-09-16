# Azure Developer CLI (azd) Deployment Guide

This guide provides comprehensive instructions for deploying the Microsoft Learn AI Discovery System to Azure using Azure Developer CLI (azd) with Infrastructure as Code (Bicep).

## 🚀 Quick Start

### Prerequisites

1. **Azure Developer CLI (azd)**: [Install azd](https://aka.ms/azd-install)
2. **Azure CLI**: [Install Azure CLI](https://docs.microsoft.com/en-us/cli/azure/install-azure-cli)
3. **Azure Subscription**: With Contributor access
4. **OpenAI API Key**: Required for AI functionality

### One-Command Deployment

```bash
# Initialize and deploy in one command
azd up
```

The deployment will prompt you for:

- Environment name (e.g., `dev`, `prod`)
- Azure location (e.g., `eastus2`)
- Azure subscription
- OpenAI API key

## 📋 Detailed Setup

### 1. Environment Configuration

```bash
# Create a new environment
azd env new <environment-name>

# Set required configuration
azd env set AZURE_LOCATION "eastus2"
azd env set OPENAI_API_KEY "<your-openai-api-key>"

# Optional: Set specific subscription
azd env set AZURE_SUBSCRIPTION_ID "<subscription-id>"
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

## 🏗️ Architecture Deployed

The `azd up` command deploys the following Azure resources:

### Core Services

- **Azure Container Apps**: Hosts the .NET Semantic Kernel API
- **Azure Static Web Apps**: Hosts the React frontend
- **Azure Container Registry**: Stores container images
- **Azure Key Vault**: Manages secrets securely

### Supporting Services

- **Log Analytics Workspace**: Centralized logging
- **Application Insights**: Application performance monitoring
- **Managed Identities**: Secure service-to-service authentication

### Network & Security

- **HTTPS Only**: All communications encrypted
- **RBAC**: Minimal required permissions
- **Private Container Registry**: Secure image storage

## 🎯 Service Configuration

### Backend API (Container Apps)

```text
URL: https://<container-app-name>.<region>.azurecontainerapps.io
Health Check: /health
Scaling: 0-10 replicas (auto-scale)
Port: 8080
```

### Frontend (Static Web Apps)

```text
URL: https://<static-web-app-name>.<region>.azurestaticapps.net
Build: React (Vite)
CDN: Global distribution
API Integration: Automatic proxy to backend
```

## ⚙️ Environment Management

### Development Environment

```bash
azd env new dev
azd env set AZURE_LOCATION "eastus2"
azd env set OPENAI_API_KEY "<your-key>"
azd up
```

### Production Environment

```bash
azd env new prod
azd env set AZURE_LOCATION "eastus"
azd env set OPENAI_API_KEY "<your-prod-key>"
azd up
```

### Switch Environments

```bash
# List environments
azd env list

# Select environment
azd env select <environment-name>

# View current environment
azd env show
```

## 🔧 Advanced Configuration

### Custom Parameters

Create an `.azure/<env-name>/.env` file with custom settings:

```env
# Resource naming
AZURE_ENV_NAME=myproject
AZURE_LOCATION=eastus2

# AI Configuration
OPENAI_API_KEY=sk-...
OPENAI_MODEL_ID=gpt-4-turbo

# Scaling Configuration
CONTAINER_APP_MIN_REPLICAS=1
CONTAINER_APP_MAX_REPLICAS=20

# Environment-specific settings
ASPNETCORE_ENVIRONMENT=Production
```

### Resource Customization

Modify `infra/main.bicep` for custom requirements:

```bicep
// Example: Change container app CPU/memory
resource: {
  cpu: json('0.5')        // 0.5 CPU cores
  memory: '1.0Gi'         // 1 GB memory
}

// Example: Custom domain
customDomains: [
  {
    name: 'api.yourdomain.com'
    certificateId: '<certificate-resource-id>'
  }
]
```

## 🛠️ Development Workflow

### Local Development

```bash
# Start local development
cd src/semantic-kernel-dotnet && dotnet run
cd src/frontend && npm run dev

# Test with local backend
export VITE_API_BASE_URL=http://localhost:5000
```

### Build and Test

```bash
# Use the provided script
./scripts/deploy.sh build
./scripts/deploy.sh test

# Or manually
cd src/semantic-kernel-dotnet && dotnet build --configuration Release
cd src/frontend && npm ci && npm run build
```

### Deploy Changes

```bash
# Deploy all changes
azd deploy

# Deploy specific service
azd deploy api
azd deploy web
```

## 📊 Monitoring and Logs

### Application Insights

```bash
# Get Application Insights connection string
azd env get-value APPLICATIONINSIGHTS_CONNECTION_STRING

# View in Azure Portal
az portal
```

### Container App Logs

```bash
# View logs using azd
azd monitor --live

# Or with Azure CLI
az containerapp logs show \
  --name <container-app-name> \
  --resource-group <resource-group-name> \
  --follow
```

### Log Analytics Queries

```kusto
// View API health checks
ContainerAppConsoleLogs_CL
| where ContainerName_s == "api"
| where Log_s contains "health"
| order by TimeGenerated desc

// View application errors
AppExceptions
| where TimeGenerated > ago(1h)
| order by TimeGenerated desc
```

## 🚨 Troubleshooting

### Common Issues

#### Predeploy hook fails on Windows with '/bin/bash' or temp script path

Symptoms:

- error executing step command 'deploy --all': failed running pre hooks: 'predeploy' hook failed with exit code: '127', No such file or directory
- References a temporary .sh file under C:\Users\...\AppData\Local\Temp

Cause: The azd hook was configured to run with `shell: sh`, which invokes bash on Windows where path translation can fail.

Fix: Use PowerShell for hooks on Windows.

Example in `azure.yaml`:

```yaml
hooks:
  predeploy:
    shell: pwsh
    run: |
      Write-Host "Preparing deployment..."
      # build backend and frontend, etc.
```

Also prefer PowerShell-safe file edits (Get-Content/Set-Content) instead of GNU tools (sed) on Windows.

#### azd cannot find service resource (tagging)

Symptom:

```text
error: resource not found: unable to find a resource tagged with 'azd-service-name: api'
```

Cause: Bicep templates did not tag deployed resources for azd discovery.

Fix: Ensure your resources include the `azd-service-name` tag matching the service name from `azure.yaml` (e.g., `api`, `web`).

Examples:

```bicep
// Static Web App
resource staticWebApp 'Microsoft.Web/staticSites@2023-12-01' = {
  name: '...'
  tags: {
    'azd-service-name': 'web'
  }
  // ...
}

// Container App module param
param tags object
resource containerApp 'Microsoft.App/containerApps@2024-02-02-preview' = {
  name: name
  tags: tags
  // ...
}
```

Then pass `tags: { 'azd-service-name': 'api' }` from the caller.

#### Container App cannot pull image from ACR (UNAUTHORIZED)

Symptom: `UNAUTHORIZED: authentication required` when updating the container app image.

Fix: Configure the container app registries section with the ACR login server and use the system-assigned managed identity. For robustness, always include the registry config regardless of initial image.

```bicep
configuration: {
  registries: [
    { server: containerRegistry.properties.loginServer, identity: 'system' }
  ]
}
```

#### 1. Container App Won't Start

```bash
# Check container logs
azd monitor --live

# Check container app status
az containerapp show \
  --name <app-name> \
  --resource-group <rg-name> \
  --query "properties.latestRevisionFqdn"
```

#### 2. Static Web App Build Fails

```bash
# Check build logs in Azure Portal
# Verify package.json scripts
# Check environment variables
```

#### 3. Key Vault Access Denied

```bash
# Verify managed identity permissions
az role assignment list \
  --assignee <managed-identity-principal-id> \
  --scope <key-vault-resource-id>
```

#### 4. OpenAI API Issues

```bash
# Test API key
curl -H "Authorization: Bearer $OPENAI_API_KEY" \
  https://api.openai.com/v1/models

# Check Key Vault secret
az keyvault secret show \
  --vault-name <keyvault-name> \
  --name openai-api-key
```

#### 5. Verify Azure OpenAI RBAC

The Container App uses a system-assigned managed identity. The deployment assigns the built-in role "Cognitive Services OpenAI User" on the Azure OpenAI account so the API can call AOAI without keys.

```bash
# Get the principalId of the container app
az containerapp show \
  --name <app-name> \
  --resource-group <rg-name> \
  --query identity.principalId -o tsv

# List role assignments at the AOAI scope
az role assignment list \
  --assignee <principalId> \
  --scope <aoai-resource-id> \
  --query "[].roleDefinitionName"
```

Expected: `Cognitive Services OpenAI User` is present.

### Debug Commands

```bash
# Validate Bicep templates
az deployment group validate \
  --resource-group <rg-name> \
  --template-file infra/main.bicep \
  --parameters @infra/main.parameters.json

# Test container locally
docker build -t test-api ./src/semantic-kernel-dotnet
docker run -p 8080:8080 -e OPENAI_API_KEY="test" test-api

# Check resource deployment status
az deployment group show \
  --resource-group <rg-name> \
  --name <deployment-name> \
  --query "properties.provisioningState"
```

## 💰 Cost Management

### Estimated Costs (Monthly USD)

| Environment | Storage | Compute | Networking | Total |
|-------------|---------|---------|------------|-------|
| **Development** | $3 | $5-15 | $2 | **$10-20** |
| **Production** | $5 | $30-100 | $10 | **$45-115** |

### Cost Optimization

- Development environments scale to zero when idle
- Use Azure Cost Management alerts
- Review and cleanup unused resources monthly
- Consider Azure Reserved Instances for production

### Monitor Costs

```bash
# Set up cost alerts
az consumption budget create \
  --resource-group <rg-name> \
  --budget-name "monthly-budget" \
  --amount 100 \
  --time-grain Monthly
```

## 🔄 CI/CD Integration

### GitHub Actions

The included workflow (`.github/workflows/azure-dev.yml`) provides:

- Automated deployment on push to main
- Environment-specific deployments
- Federated authentication with Azure
- Build and test validation

### Setup CI/CD

```bash
# Create service principal
az ad sp create-for-rbac \
  --name "github-actions-sp" \
  --role Contributor \
  --scopes /subscriptions/<subscription-id>

# Configure federated credentials
az ad app federated-credential create \
  --id <app-id> \
  --parameters credential.json
```

## 📚 Additional Resources

### Documentation

- [Azure Developer CLI Documentation](https://docs.microsoft.com/en-us/azure/developer/azure-developer-cli/)
- [Azure Container Apps Documentation](https://docs.microsoft.com/en-us/azure/container-apps/)
- [Azure Static Web Apps Documentation](https://docs.microsoft.com/en-us/azure/static-web-apps/)

### Templates and Examples

- [Azure Developer CLI Templates](https://github.com/Azure/awesome-azd)
- [Bicep Examples](https://github.com/Azure/bicep)
- [Container Apps Samples](https://github.com/microsoft/container-apps)

### Support

- [Azure Developer CLI Issues](https://github.com/Azure/azure-dev/issues)
- [Microsoft Q&A](https://docs.microsoft.com/en-us/answers/topics/azure-developer-cli.html)
- [Azure Support](https://azure.microsoft.com/en-us/support/options/)

## 🎉 Next Steps

After successful deployment:

1. **Configure Custom Domain**: Set up custom domains for production
2. **Set Up Monitoring**: Configure alerts and dashboards
3. **Security Review**: Review RBAC permissions and network access
4. **Performance Testing**: Load test the deployed application
5. **Backup Strategy**: Set up backup for Key Vault and configuration

Happy deploying! 🚀
