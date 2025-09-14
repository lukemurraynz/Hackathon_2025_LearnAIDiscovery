# Azure Updates Generator - Complete Deployment Guide

This guide provides comprehensive instructions for deploying the Azure Updates Generator Function App using Infrastructure as Code (Bicep) and automated CI/CD pipelines.

## 🏗️ Solution Overview

The Azure Updates Generator is a serverless .NET 8 Function App that:

- **Monitors Azure RSS feeds** for updates and announcements
- **Uses Semantic Kernel** for AI-powered content analysis
- **Generates persona-based presentations** for different audiences
- **Integrates with Azure OpenAI** for intelligent content processing
- **Provides REST APIs** for programmatic access

## 📁 Repository Structure

```
├── infrastructure/                 # Infrastructure as Code
│   ├── main.bicep                 # Main Bicep template
│   ├── main.dev.parameters.json   # Development parameters
│   ├── main.prod.parameters.json  # Production parameters
│   └── README.md                  # Infrastructure documentation
├── .github/workflows/             # CI/CD Pipelines
│   ├── deploy-infrastructure.yml  # Infrastructure deployment
│   └── deploy-function.yml        # Function app deployment
├── src-dotnet/                    # Function App source code
├── deploy.sh                      # Bash deployment script
├── deploy.ps1                     # PowerShell deployment script
└── DEPLOYMENT.md                  # This file
```

## 🚀 Quick Start (5 minutes)

### Prerequisites

1. **Azure Subscription** with Owner/Contributor permissions
2. **Azure OpenAI Service** with GPT-4o deployment
3. **Azure CLI** installed locally
4. **.NET 8 SDK** installed locally

### Option 1: One-Command Deployment (Bash)

```bash
# Clone and deploy in one command
git clone <repository-url>
cd azure-updates-generator

# Deploy to development
./deploy.sh \
  --resource-group "rg-azure-updates-dev" \
  --subscription "your-subscription-id" \
  --openai-service "your-openai-service"
```

### Option 2: One-Command Deployment (PowerShell)

```powershell
# Clone and deploy in one command
git clone <repository-url>
cd azure-updates-generator

# Deploy to development
.\deploy.ps1 `
  -ResourceGroup "rg-azure-updates-dev" `
  -SubscriptionId "your-subscription-id" `
  -OpenAiServiceName "your-openai-service"
```

### Option 3: GitHub Actions (Recommended for Teams)

1. **Fork this repository**
2. **Configure GitHub secrets** (see Configuration section)
3. **Run Infrastructure workflow** from Actions tab
4. **Automatic deployments** on code changes

## 🔧 Detailed Setup Instructions

### Step 1: Azure Prerequisites

#### Create Azure OpenAI Service (if needed)

```bash
# Create resource group
az group create --name "rg-azure-updates" --location "East US"

# Create Azure OpenAI service
az cognitiveservices account create \
  --name "azure-updates-openai" \
  --resource-group "rg-azure-updates" \
  --kind "OpenAI" \
  --sku "S0" \
  --location "East US"

# Deploy GPT-4o model
az cognitiveservices account deployment create \
  --name "azure-updates-openai" \
  --resource-group "rg-azure-updates" \
  --deployment-name "gpt-4o" \
  --model-name "gpt-4o" \
  --model-version "2024-08-06" \
  --model-format "OpenAI" \
  --scale-type "Standard"
```

#### Create Service Principal (for GitHub Actions)

```bash
az ad sp create-for-rbac \
  --name "github-actions-azure-updates" \
  --role "Contributor" \
  --scopes "/subscriptions/your-subscription-id" \
  --sdk-auth
```

### Step 2: GitHub Configuration

Add these secrets to your GitHub repository:

| Secret Name | Description | Example |
|-------------|-------------|---------|
| `AZURE_CLIENT_ID` | Service principal client ID | `12345678-1234-1234-1234-123456789012` |
| `AZURE_TENANT_ID` | Azure tenant ID | `87654321-4321-4321-4321-210987654321` |
| `AZURE_SUBSCRIPTION_ID` | Azure subscription ID | `abcdefgh-abcd-abcd-abcd-abcdefghijkl` |
| `AZURE_FUNCTIONAPP_NAME_DEV` | Dev function app name | `azure-updates-generator-dev-func` |
| `AZURE_FUNCTIONAPP_NAME_PROD` | Prod function app name | `azure-updates-generator-prod-func` |

### Step 3: Local Development Setup

```bash
# Clone repository
git clone <repository-url>
cd azure-updates-generator

# Install .NET dependencies
cd src-dotnet
dotnet restore
dotnet build

# Set up local settings
cp local.settings.example.json local.settings.json
# Edit local.settings.json with your values

# Run locally
func start
```

## 🎯 Deployment Options

### Option A: Automated GitHub Actions (Production Ready)

#### Infrastructure Deployment

1. Go to **Actions** → **Deploy Infrastructure**
2. Click **Run workflow**
3. Enter parameters:
   - Environment: `dev` or `prod`
   - Azure OpenAI Service Name: `your-openai-service`
   - Resource Group Name: `rg-azure-updates`
   - Subscription ID: `your-subscription-id`

#### Function App Deployment

- **Automatic**: Push to `main` branch deploys to `dev`
- **Manual**: Use **Build and Deploy Function App** workflow

### Option B: Local Script Deployment

#### Bash Script (Linux/macOS/WSL)

```bash
# Full deployment with all options
./deploy.sh \
  --environment "prod" \
  --resource-group "rg-azure-updates-prod" \
  --subscription "your-subscription-id" \
  --openai-service "your-openai-service" \
  --location "West US 2" \
  --app-name "my-azure-updates"

# Quick development deployment
./deploy.sh -g "rg-dev" -s "sub-id" -o "openai-service"
```

#### PowerShell Script (Windows)

```powershell
# Full deployment
.\deploy.ps1 `
  -Environment "prod" `
  -ResourceGroup "rg-azure-updates-prod" `
  -SubscriptionId "your-subscription-id" `
  -OpenAiServiceName "your-openai-service" `
  -Location "West US 2" `
  -AppName "my-azure-updates"

# Quick development deployment
.\deploy.ps1 -ResourceGroup "rg-dev" -SubscriptionId "sub-id" -OpenAiServiceName "openai-service"
```

### Option C: Manual Azure CLI

```bash
# Deploy infrastructure
az deployment group create \
  --resource-group "your-resource-group" \
  --template-file "./infrastructure/main.bicep" \
  --parameters "./infrastructure/main.dev.parameters.json" \
  --parameters openAiServiceName="your-openai-service"

# Build and deploy function
cd src-dotnet
dotnet publish --configuration Release --output ./publish
cd publish && zip -r ../function-app.zip . && cd ..

az functionapp deployment source config-zip \
  --resource-group "your-resource-group" \
  --name "your-function-app-name" \
  --src "./function-app.zip"
```

## ⚙️ Configuration

### Environment Parameters

Update parameter files in `infrastructure/` folder:

**Development (`main.dev.parameters.json`):**
```json
{
  "parameters": {
    "sku": { "value": "Y1" },           // Consumption plan
    "environmentName": { "value": "dev" },
    "openAiServiceName": { "value": "your-openai-service" }
  }
}
```

**Production (`main.prod.parameters.json`):**
```json
{
  "parameters": {
    "sku": { "value": "S1" },           // Standard plan
    "environmentName": { "value": "prod" },
    "openAiServiceName": { "value": "your-openai-service" }
  }
}
```

### Application Settings

The following settings are automatically configured by Bicep:

| Setting | Description | Source |
|---------|-------------|--------|
| `AzureOpenAI:Endpoint` | OpenAI service endpoint | Bicep template |
| `AzureOpenAI:DeploymentName` | GPT model deployment | Parameter |
| `AzureUpdates:RssFeedUrl` | Primary RSS feed URL | Static |
| `APPLICATIONINSIGHTS_CONNECTION_STRING` | Monitoring | Bicep template |

## 🔍 Monitoring & Validation

### Post-Deployment Checks

```bash
# Test function endpoints
FUNCTION_URL="https://your-function-app.azurewebsites.net"

# Test RSS feed processing
curl "$FUNCTION_URL/api/GetLatestUpdates"

# Test content enrichment
curl -X POST "$FUNCTION_URL/api/EnrichContent" \
  -H "Content-Type: application/json" \
  -d '{"title":"Test Update","description":"Test description"}'

# Test presentation generation
curl -X POST "$FUNCTION_URL/api/GeneratePresentations" \
  -H "Content-Type: application/json" \
  -d '{"maxUpdates":5,"audienceType":"Technical"}'
```

### Application Insights Monitoring

```bash
# Get Application Insights connection string
az monitor app-insights component show \
  --app "azure-updates-generator-dev-ai" \
  --resource-group "your-resource-group" \
  --query "connectionString"

# View function app logs
az functionapp log tail \
  --name "your-function-app" \
  --resource-group "your-resource-group"
```

## 🔧 Troubleshooting

### Common Issues

#### 1. OpenAI Authentication Errors
```bash
# Check managed identity role assignment
az role assignment list \
  --assignee $(az functionapp identity show --name "your-function-app" --resource-group "your-rg" --query principalId -o tsv) \
  --scope "/subscriptions/your-sub-id/resourceGroups/your-rg/providers/Microsoft.CognitiveServices/accounts/your-openai"
```

#### 2. Function Startup Issues
```bash
# Check function app status
az functionapp show \
  --name "your-function-app" \
  --resource-group "your-rg" \
  --query "state"

# Check app settings
az functionapp config appsettings list \
  --name "your-function-app" \
  --resource-group "your-rg"
```

#### 3. Build/Deployment Failures
```bash
# Local build test
cd src-dotnet
dotnet clean
dotnet restore
dotnet build --configuration Release --verbosity detailed
```

### Resource Naming Issues

If you encounter naming conflicts:

1. **Storage Account Names**: Must be globally unique (3-24 characters, lowercase letters and numbers only)
2. **Function App Names**: Must be globally unique across Azure
3. **Solution**: Add a unique suffix or change the `appName` parameter

### Permission Issues

Ensure your account has the following roles:
- **Contributor** or **Owner** on the subscription/resource group
- **Cognitive Services Contributor** for OpenAI service access

## 📊 Cost Optimization

### Development Environment
- **Consumption Plan (Y1)**: Pay-per-execution (~$0.20/month base cost)
- **Storage Account**: Standard LRS (~$2-5/month)
- **Application Insights**: 5GB free tier

**Estimated Monthly Cost**: $2-10

### Production Environment
- **Standard Plan (S1)**: Fixed cost (~$56/month)
- **Storage Account**: Standard LRS (~$2-5/month)
- **Application Insights**: Pay-per-GB after free tier

**Estimated Monthly Cost**: $60-80

## 🔄 CI/CD Workflow

### Development Process

1. **Feature Development**: Create feature branch
2. **Pull Request**: Code review and validation
3. **Merge to Main**: Automatic deployment to dev environment
4. **Testing**: Validate in dev environment
5. **Production Release**: Manual workflow trigger for prod deployment

### Automated Quality Gates

- **.NET Build Validation**: Ensures code compiles
- **StyleCop Analysis**: Code quality and style enforcement
- **Security Scanning**: Microsoft.CodeAnalysis.NetAnalyzers
- **Infrastructure Validation**: Bicep template validation

## 🎯 Advanced Configuration

### Multi-Region Deployment

Deploy to multiple regions for high availability:

```bash
# Deploy to multiple regions
./deploy.sh -g "rg-updates-east" -s "sub-id" -o "openai-east" -l "East US"
./deploy.sh -g "rg-updates-west" -s "sub-id" -o "openai-west" -l "West US 2"
```

### Custom Domain Setup

```bash
# Add custom domain to function app
az functionapp config hostname add \
  --hostname "api.azureupdates.com" \
  --name "your-function-app" \
  --resource-group "your-rg"
```

### VNet Integration (Enterprise)

Modify `main.bicep` to add VNet integration for enhanced security:

```bicep
resource virtualNetwork 'Microsoft.Network/virtualNetworks@2023-05-01' = {
  name: 'vnet-azure-updates'
  location: location
  properties: {
    addressSpace: {
      addressPrefixes: ['10.0.0.0/16']
    }
    subnets: [
      {
        name: 'subnet-functions'
        properties: {
          addressPrefix: '10.0.1.0/24'
        }
      }
    ]
  }
}
```

## 📚 Additional Resources

- **[Azure Functions Documentation](https://docs.microsoft.com/en-us/azure/azure-functions/)**
- **[Bicep Documentation](https://docs.microsoft.com/en-us/azure/azure-resource-manager/bicep/)**
- **[Semantic Kernel Documentation](https://learn.microsoft.com/en-us/semantic-kernel/)**
- **[Azure OpenAI Documentation](https://docs.microsoft.com/en-us/azure/cognitive-services/openai/)**
- **[GitHub Actions Documentation](https://docs.github.com/en/actions)**

## 🤝 Support

For issues and questions:

1. **GitHub Issues**: Create an issue in this repository
2. **Azure Support**: Use Azure portal support for Azure-specific issues
3. **Documentation**: Check the infrastructure README and code comments

---

**🎉 You're all set!** Your Azure Updates Generator should now be running and processing RSS feeds with AI-powered analysis.