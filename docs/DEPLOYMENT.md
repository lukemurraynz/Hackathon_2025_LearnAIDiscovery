# Azure Updates Solution - Deployment Guide

## Overview

This guide provides comprehensive instructions for deploying the Azure Updates PowerPoint Generator solution to Microsoft Azure.

## Prerequisites

### Azure Resources Required

1. **Azure OpenAI Service**
   - GPT-4o model deployment
   - Endpoint and API key access

2. **Azure Functions Premium Plan** (recommended)
   - Python 3.9+ runtime
   - Consumption plan also supported

3. **Azure Storage Account**
   - Blob storage for presentations
   - File shares for temporary storage

4. **Microsoft Graph API Permissions**
   - Application registration in Azure AD
   - PowerPoint and SharePoint permissions

5. **Optional: Azure Cosmos DB**
   - For storing update history and metadata

6. **Optional: Azure Application Insights**
   - For monitoring and analytics

### Development Tools

- Azure CLI (latest version)
- Azure Functions Core Tools v4
- Python 3.9+
- Git

## Step-by-Step Deployment

### 1. Azure Resource Creation

#### Create Resource Group
```bash
az group create \
  --name rg-azure-updates \
  --location "East US"
```

#### Create Azure OpenAI Service
```bash
az cognitiveservices account create \
  --name openai-azure-updates \
  --resource-group rg-azure-updates \
  --kind OpenAI \
  --sku S0 \
  --location "East US"
```

#### Deploy GPT-4o Model
```bash
az cognitiveservices account deployment create \
  --name openai-azure-updates \
  --resource-group rg-azure-updates \
  --deployment-name gpt-4o \
  --model-name gpt-4o \
  --model-version "2024-05-13" \
  --model-format OpenAI \
  --sku-capacity 10 \
  --sku-name "Standard"
```

#### Create Storage Account
```bash
az storage account create \
  --name stazureupdates \
  --resource-group rg-azure-updates \
  --location "East US" \
  --sku Standard_LRS \
  --kind StorageV2
```

#### Create Function App
```bash
az functionapp create \
  --resource-group rg-azure-updates \
  --consumption-plan-location "East US" \
  --runtime python \
  --runtime-version 3.9 \
  --functions-version 4 \
  --name func-azure-updates \
  --storage-account stazureupdates
```

### 2. Azure AD App Registration

#### Create App Registration
```bash
az ad app create \
  --display-name "Azure Updates PowerPoint Generator" \
  --sign-in-audience "AzureADMyOrg"
```

#### Add API Permissions
```bash
# Get the app ID from the previous command
APP_ID="your-app-id"

# Add Microsoft Graph permissions
az ad app permission add \
  --id $APP_ID \
  --api 00000003-0000-0000-c000-000000000000 \
  --api-permissions \
    "Files.ReadWrite.All=Role" \
    "Sites.ReadWrite.All=Role" \
    "User.Read=Scope"

# Grant admin consent
az ad app permission admin-consent --id $APP_ID
```

#### Create Client Secret
```bash
az ad app credential reset \
  --id $APP_ID \
  --display-name "Function App Secret"
```

### 3. Configuration Setup

#### Set Function App Settings
```bash
FUNCTION_APP_NAME="func-azure-updates"
RESOURCE_GROUP="rg-azure-updates"
OPENAI_ENDPOINT="https://openai-azure-updates.openai.azure.com/"
OPENAI_KEY="your-openai-key"
CLIENT_ID="your-client-id"
CLIENT_SECRET="your-client-secret"
TENANT_ID="your-tenant-id"

az functionapp config appsettings set \
  --name $FUNCTION_APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --settings \
    "AZURE_OPENAI_ENDPOINT=$OPENAI_ENDPOINT" \
    "AZURE_OPENAI_KEY=$OPENAI_KEY" \
    "AZURE_OPENAI_DEPLOYMENT=gpt-4o" \
    "GRAPH_CLIENT_ID=$CLIENT_ID" \
    "GRAPH_CLIENT_SECRET=$CLIENT_SECRET" \
    "GRAPH_TENANT_ID=$TENANT_ID" \
    "ENABLE_AI_ENRICHMENT=true" \
    "MAX_UPDATES_PER_RUN=10" \
    "DAYS_LOOKBACK=7" \
    "MIN_PRIORITY=Low"
```

### 4. Code Deployment

#### Deploy Function App
```bash
# From the repository root
cd azure_functions

# Initialize and deploy
func azure functionapp publish func-azure-updates --python
```

#### Alternative: ZIP Deployment
```bash
# Create deployment package
zip -r deployment.zip . -x "*.git*" "*.vscode*" "__pycache__*" "*.pyc"

# Deploy via Azure CLI
az functionapp deployment source config-zip \
  --resource-group rg-azure-updates \
  --name func-azure-updates \
  --src deployment.zip
```

### 5. SharePoint Integration (Optional)

#### Configure SharePoint Site
```bash
# Create or identify SharePoint site for presentations
SHAREPOINT_SITE_URL="https://yourtenant.sharepoint.com/sites/azure-updates"

# Get site ID using Graph API or SharePoint admin
SITE_ID="your-site-id"

# Update Function App settings
az functionapp config appsettings set \
  --name func-azure-updates \
  --resource-group rg-azure-updates \
  --settings \
    "SHAREPOINT_SITE_ID=$SITE_ID" \
    "ENABLE_SHAREPOINT_UPLOAD=true"
```

## Infrastructure as Code (Bicep)

### ARM Template Deployment

Create `deploy.bicep`:

```bicep
@description('Location for all resources')
param location string = resourceGroup().location

@description('Base name for all resources')
param baseName string = 'azure-updates'

// Azure OpenAI Service
resource openaiAccount 'Microsoft.CognitiveServices/accounts@2023-05-01' = {
  name: 'openai-${baseName}'
  location: location
  kind: 'OpenAI'
  sku: {
    name: 'S0'
  }
  properties: {
    customSubDomainName: 'openai-${baseName}'
    publicNetworkAccess: 'Enabled'
  }
}

// Storage Account
resource storageAccount 'Microsoft.Storage/storageAccounts@2023-01-01' = {
  name: 'st${replace(baseName, '-', '')}'
  location: location
  sku: {
    name: 'Standard_LRS'
  }
  kind: 'StorageV2'
  properties: {
    supportsHttpsTrafficOnly: true
    minimumTlsVersion: 'TLS1_2'
  }
}

// Function App Plan
resource hostingPlan 'Microsoft.Web/serverfarms@2023-01-01' = {
  name: 'plan-${baseName}'
  location: location
  sku: {
    name: 'Y1'
    tier: 'Dynamic'
  }
  properties: {
    reserved: true
  }
}

// Function App
resource functionApp 'Microsoft.Web/sites@2023-01-01' = {
  name: 'func-${baseName}'
  location: location
  kind: 'functionapp,linux'
  properties: {
    serverFarmId: hostingPlan.id
    siteConfig: {
      pythonVersion: '3.9'
      appSettings: [
        {
          name: 'AzureWebJobsStorage'
          value: 'DefaultEndpointsProtocol=https;AccountName=${storageAccount.name};EndpointSuffix=${environment().suffixes.storage};AccountKey=${storageAccount.listKeys().keys[0].value}'
        }
        {
          name: 'FUNCTIONS_EXTENSION_VERSION'
          value: '~4'
        }
        {
          name: 'FUNCTIONS_WORKER_RUNTIME'
          value: 'python'
        }
        {
          name: 'AZURE_OPENAI_ENDPOINT'
          value: openaiAccount.properties.endpoint
        }
      ]
    }
  }
}

// Application Insights
resource appInsights 'Microsoft.Insights/components@2020-02-02' = {
  name: 'ai-${baseName}'
  location: location
  kind: 'web'
  properties: {
    Application_Type: 'web'
    Request_Source: 'rest'
  }
}

output functionAppName string = functionApp.name
output openaiEndpoint string = openaiAccount.properties.endpoint
output storageAccountName string = storageAccount.name
```

Deploy with:
```bash
az deployment group create \
  --resource-group rg-azure-updates \
  --template-file deploy.bicep \
  --parameters baseName=azure-updates
```

## Monitoring and Troubleshooting

### Enable Application Insights
```bash
az functionapp config appsettings set \
  --name func-azure-updates \
  --resource-group rg-azure-updates \
  --settings \
    "APPINSIGHTS_INSTRUMENTATIONKEY=your-insights-key" \
    "APPLICATIONINSIGHTS_CONNECTION_STRING=your-connection-string"
```

### View Logs
```bash
# Stream logs
az functionapp log tail \
  --name func-azure-updates \
  --resource-group rg-azure-updates

# View specific function logs
func azure functionapp logstream func-azure-updates
```

### Common Issues and Solutions

1. **Authentication Errors**
   - Verify Azure AD app permissions
   - Check client secret expiration
   - Ensure proper consent is granted

2. **OpenAI API Errors**
   - Verify endpoint and key configuration
   - Check quota and rate limits
   - Ensure model deployment is successful

3. **Function Timeout Issues**
   - Increase timeout settings for Premium plan
   - Optimize code for better performance
   - Consider using Durable Functions for long-running operations

## Security Best Practices

### Key Vault Integration
```bash
# Create Key Vault
az keyvault create \
  --name kv-azure-updates \
  --resource-group rg-azure-updates \
  --location "East US"

# Store secrets
az keyvault secret set \
  --vault-name kv-azure-updates \
  --name "OpenAIKey" \
  --value "your-openai-key"

# Update Function App to use Key Vault
az functionapp config appsettings set \
  --name func-azure-updates \
  --resource-group rg-azure-updates \
  --settings \
    "AZURE_OPENAI_KEY=@Microsoft.KeyVault(SecretUri=https://kv-azure-updates.vault.azure.net/secrets/OpenAIKey/)"
```

### Managed Identity
```bash
# Enable system-assigned managed identity
az functionapp identity assign \
  --name func-azure-updates \
  --resource-group rg-azure-updates

# Grant Key Vault access
az keyvault set-policy \
  --name kv-azure-updates \
  --object-id "managed-identity-principal-id" \
  --secret-permissions get
```

## Testing the Deployment

### Manual Function Trigger
```bash
# Get function URL
FUNCTION_URL=$(az functionapp function show \
  --name func-azure-updates \
  --resource-group rg-azure-updates \
  --function-name HttpApi \
  --query "invokeUrlTemplate" -o tsv)

# Test status endpoint
curl "$FUNCTION_URL/status?code=your-function-key"

# Test manual generation
curl -X POST "$FUNCTION_URL/generate?code=your-function-key" \
  -H "Content-Type: application/json" \
  -d '{"max_updates": 5, "priority_filter": "High"}'
```

### Verify Timer Function
```bash
# Check timer trigger status
az functionapp function show \
  --name func-azure-updates \
  --resource-group rg-azure-updates \
  --function-name RSSMonitor
```

## Performance Optimization

### Function App Scaling
```bash
# Upgrade to Premium plan for better performance
az functionapp plan update \
  --name plan-azure-updates \
  --resource-group rg-azure-updates \
  --sku EP1

# Configure pre-warmed instances
az functionapp config appsettings set \
  --name func-azure-updates \
  --resource-group rg-azure-updates \
  --settings \
    "WEBSITE_PREWARMED_INSTANCE_COUNT=2"
```

### OpenAI Optimization
```bash
# Increase model capacity if needed
az cognitiveservices account deployment update \
  --name openai-azure-updates \
  --resource-group rg-azure-updates \
  --deployment-name gpt-4o \
  --sku-capacity 20
```

## Cost Management

### Set up Budgets
```bash
# Create budget alert
az consumption budget create \
  --budget-name "azure-updates-budget" \
  --amount 100 \
  --resource-group rg-azure-updates \
  --time-grain Monthly \
  --start-date "$(date +%Y-%m-01)" \
  --end-date "$(date -d '+1 year' +%Y-%m-01)"
```

### Monitor Costs
- Use Azure Cost Management to track spending
- Set up alerts for OpenAI token usage
- Monitor Function App execution counts

## Maintenance and Updates

### Update Function Code
```bash
# Deploy new version
func azure functionapp publish func-azure-updates --python

# Restart function app if needed
az functionapp restart \
  --name func-azure-updates \
  --resource-group rg-azure-updates
```

### Backup Configuration
```bash
# Export app settings
az functionapp config appsettings list \
  --name func-azure-updates \
  --resource-group rg-azure-updates \
  --output json > app-settings-backup.json
```

This deployment guide provides a comprehensive approach to deploying the Azure Updates solution with proper security, monitoring, and maintenance considerations.