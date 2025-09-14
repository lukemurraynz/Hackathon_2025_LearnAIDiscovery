# Azure Updates Generator - Infrastructure & Deployment

This directory contains the infrastructure as code (Bicep templates) and deployment workflows for the Azure Updates Generator Function App.

## 🏗️ Architecture Overview

The solution deploys the following Azure resources:

- **Azure Functions App** (.NET 8 Isolated) - Main application runtime
- **App Service Plan** (Consumption/Premium) - Hosting plan for the Function App
- **Storage Account** - Required for Azure Functions runtime
- **Azure Cosmos DB** (Serverless) - NoSQL database for data persistence
- **Application Insights** - Monitoring and telemetry
- **Role Assignments** - Managed identity access to Azure OpenAI and Cosmos DB

### Prerequisites

The following resources must exist before deployment:

- **Azure OpenAI Service** - With GPT-4o deployment
- **Azure Subscription** - With appropriate permissions
- **Resource Group** - Target deployment location

## 📁 Directory Structure

```
infrastructure/
├── main.bicep                      # Main Bicep template
├── main.dev.parameters.json        # Development environment parameters
├── main.prod.parameters.json       # Production environment parameters
└── README.md                       # This file

.github/workflows/
├── deploy-infrastructure.yml       # Infrastructure deployment workflow
└── deploy-function.yml            # Function app deployment workflow

deploy.sh                          # Local deployment script
```

## 🚀 Deployment Options

### Option 1: Automated GitHub Actions

#### 1. Infrastructure Deployment

Manually trigger the infrastructure deployment:

1. Go to **Actions** tab in GitHub
2. Select **Deploy Infrastructure** workflow
3. Click **Run workflow**
4. Provide required parameters:
   - Environment (dev/prod)
   - Azure OpenAI Service Name
   - Resource Group Name
   - Subscription ID

#### 2. Function App Deployment

**Automatic (Recommended):**
- Push changes to `main` branch → Automatically deploys to `dev`
- Changes to `src-dotnet/**` trigger builds and deployments

**Manual:**
- Use **Build and Deploy Function App** workflow
- Select environment and function app name

### Option 2: Local Deployment Script

Use the provided `deploy.sh` script for local deployments:

```bash
# Make script executable
chmod +x deploy.sh

# Deploy to development
./deploy.sh \
  --environment dev \
  --resource-group "rg-azure-updates-dev" \
  --subscription "your-subscription-id" \
  --openai-service "your-openai-service-name"

# Deploy to production
./deploy.sh \
  --environment prod \
  --resource-group "rg-azure-updates-prod" \
  --subscription "your-subscription-id" \
  --openai-service "your-openai-service-name" \
  --location "West US 2"
```

#### Script Parameters

| Parameter | Required | Default | Description |
|-----------|----------|---------|-------------|
| `--environment` | No | dev | Target environment (dev/prod) |
| `--resource-group` | Yes | - | Azure resource group name |
| `--subscription` | Yes | - | Azure subscription ID |
| `--openai-service` | Yes | - | Azure OpenAI service name |
| `--location` | No | East US | Azure region |
| `--app-name` | No | azure-updates-generator | Application name prefix |

### Option 3: Manual Azure CLI

```bash
# Login to Azure
az login
az account set --subscription "your-subscription-id"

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

### Required Azure Setup

1. **Azure OpenAI Service:**
   ```bash
   # Create Azure OpenAI service (if needed)
   az cognitiveservices account create \
     --name "your-openai-service" \
     --resource-group "your-resource-group" \
     --kind "OpenAI" \
     --sku "S0" \
     --location "East US"
   
   # Deploy GPT-4o model
   az cognitiveservices account deployment create \
     --name "your-openai-service" \
     --resource-group "your-resource-group" \
     --deployment-name "gpt-4o" \
     --model-name "gpt-4o" \
     --model-version "2024-08-06" \
     --model-format "OpenAI" \
     --scale-type "Standard"
   ```

2. **GitHub Secrets (for Actions):**
   ```
   AZURE_CLIENT_ID              # Service principal client ID
   AZURE_TENANT_ID               # Azure tenant ID
   AZURE_SUBSCRIPTION_ID         # Azure subscription ID
   AZURE_FUNCTIONAPP_NAME_DEV    # Dev function app name
   AZURE_FUNCTIONAPP_NAME_PROD   # Prod function app name
   ```

3. **Service Principal (for GitHub Actions):**
   ```bash
   # Create service principal
   az ad sp create-for-rbac \
     --name "github-actions-azure-updates" \
     --role "Contributor" \
     --scopes "/subscriptions/your-subscription-id" \
     --sdk-auth
   ```

### Environment Parameters

Update the parameter files with your specific values:

**Development (`main.dev.parameters.json`):**
- Uses Consumption plan (Y1) for cost optimization
- Basic monitoring setup

**Production (`main.prod.parameters.json`):**
- Uses Standard plan (S1) for better performance
- Enhanced security and monitoring

### Post-Deployment Configuration

After deployment, configure these application settings:

1. **Azure OpenAI** (automatically configured by Bicep)
2. **Microsoft Graph** (if using SharePoint):
   - `MicrosoftGraph:TenantId`
   - `MicrosoftGraph:ClientId`
   - `SharePoint:SiteId`
   - `SharePoint:DriveId`

## 🔍 Monitoring & Troubleshooting

### Application Insights

Monitor your Function App using Application Insights:

```bash
# Get Application Insights connection string
az monitor app-insights component show \
  --app "azure-updates-generator-dev-ai" \
  --resource-group "your-resource-group" \
  --query "connectionString"
```

### Common Issues

1. **OpenAI Authentication Errors:**
   - Verify the managed identity has "Cognitive Services User" role
   - Check OpenAI service endpoint and deployment name

2. **Function Startup Issues:**
   - Check Application Insights logs
   - Verify all required app settings are configured
   - Ensure .NET 8 runtime is properly set

3. **Deployment Failures:**
   - Check resource naming conventions (must be globally unique)
   - Verify subscription permissions
   - Review Bicep template validation errors

### Useful Commands

```bash
# Check function app status
az functionapp show --name "your-function-app" --resource-group "your-rg"

# View function app logs
az functionapp log tail --name "your-function-app" --resource-group "your-rg"

# Test function endpoints
curl "https://your-function-app.azurewebsites.net/api/GetLatestUpdates"
```

## 🔐 Security Considerations

- **Managed Identity:** Function App uses system-assigned managed identity for Azure OpenAI access
- **HTTPS Only:** All communication encrypted in transit
- **Function Authorization:** API endpoints use function-level authorization
- **Storage Security:** Storage account uses TLS 1.2 minimum, blocks public blob access
- **Network Security:** Consider implementing VNet integration for production environments

## 📊 Cost Optimization

- **Development:** Uses Consumption plan, pay-per-execution
- **Production:** Uses Standard plan for predictable costs and better performance
- **Storage:** Standard LRS for cost-effective storage
- **Application Insights:** Automatic data retention and sampling

## 🚀 Next Steps

1. **Deploy Infrastructure:** Use one of the deployment options above
2. **Configure Settings:** Update OpenAI and Graph settings as needed
3. **Test Endpoints:** Verify all API functions work correctly
4. **Monitor Performance:** Set up alerts and dashboards in Application Insights
5. **Scale as Needed:** Adjust hosting plan based on usage patterns