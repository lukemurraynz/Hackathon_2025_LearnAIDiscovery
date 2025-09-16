// main.bicep - Root orchestration for Microsoft Learn AI Discovery System
targetScope = 'resourceGroup'

@minLength(1)
@maxLength(64)
@description('Name of the environment for resource naming (e.g., dev, prod)')
param environmentName string

@minLength(1)
@description('Primary location for all resources')
param location string

@description('Array of Azure OpenAI model deployments to create (multi-model support). First entry treated as primary chat model.')
param azureOpenAiDeployments array = [
  {
    name: 'gpt4o'
    modelName: 'gpt-4o'
    modelVersion: '2024-11-20'
    capacity: 5
  }
  {
    name: 'gpt35'
    modelName: 'gpt-35-turbo'
    modelVersion: '0125'
    capacity: 5
  }
  {
    name: 'embedsmall'
    modelName: 'text-embedding-3-small'
    modelVersion: '1'
    capacity: 30
  }
]

@description('Indicates whether to enable public network access to the container app')
param containerAppPublicNetworkAccess bool = true

var abbrs = loadJsonContent('./abbreviations.json')
var resourceToken = toLower(uniqueString(resourceGroup().id, environmentName, location))
var shortToken = substring(resourceToken, 0, 8)
var primaryDeploymentName = azureOpenAiDeployments[0].name
// Safe truncated naming helpers
var rawOpenAIBaseName = toLower('ao${environmentName}${shortToken}')
// Guarantee max 30 chars (well under 64)
var openAIAccountName = substring(rawOpenAIBaseName, 0, min(length(rawOpenAIBaseName), 30))
var rawAcrName = toLower('${abbrs.containerRegistryRegistries}${environmentName}${shortToken}')
// Guarantee max 40 chars (under 50)
var acrName = substring(rawAcrName, 0, min(length(rawAcrName), 40))

// Log Analytics workspace for monitoring
module logAnalytics 'br/public:avm/res/operational-insights/workspace:0.7.0' = {
  name: 'logAnalytics'
  params: {
    name: 'law-${environmentName}-${shortToken}'
    location: location
    dataRetention: environmentName == 'prod' ? 90 : 30
    enableTelemetry: false
  }
}

// Application Insights for telemetry
module applicationInsights 'br/public:avm/res/insights/component:0.4.1' = {
  name: 'applicationInsights'
  params: {
    name: '${abbrs.insightsComponents}${environmentName}-${shortToken}'
    location: location
    workspaceResourceId: logAnalytics.outputs.resourceId
    kind: 'web'
    applicationType: 'web'
    enableTelemetry: false
  }
}

// Azure Container Registry for storing container images
module containerRegistry 'br/public:avm/res/container-registry/registry:0.5.1' = {
  name: 'containerRegistry'
  params: {
    name: acrName
    location: location
    acrSku: 'Basic'
    acrAdminUserEnabled: true
    enableTelemetry: false
  }
}

// Azure OpenAI service for AI functionality with managed identity
resource azureOpenAI 'Microsoft.CognitiveServices/accounts@2023-05-01' = {
  name: openAIAccountName
  location: location
  kind: 'OpenAI'
  sku: {
    name: 'S0'
  }
  properties: {
    customSubDomainName: openAIAccountName
    publicNetworkAccess: 'Enabled'
  }
}

// Azure OpenAI model deployment
// Multi-model deployments
@batchSize(1)
resource azureOpenAIDeployments 'Microsoft.CognitiveServices/accounts/deployments@2023-05-01' = [
  for d in azureOpenAiDeployments: {
    parent: azureOpenAI
    name: d.name
    properties: {
      model: {
        format: 'OpenAI'
        name: d.modelName
        version: d.modelVersion
      }
    }
    sku: {
      name: 'Standard'
      capacity: int(d.capacity)
    }
  }
]

// Key Vault for storing secrets (reduced scope - no longer storing OpenAI API key)
var keyVaultName = 'kv${take(environmentName, 8)}${shortToken}'

module keyVault 'br/public:avm/res/key-vault/vault:0.9.0' = {
  name: 'keyVault'
  params: {
    name: keyVaultName
    location: location
    sku: 'standard'
    enableVaultForDeployment: true
    enableVaultForTemplateDeployment: true
    enableVaultForDiskEncryption: true
    enableRbacAuthorization: true
    enableSoftDelete: true
    softDeleteRetentionInDays: environmentName == 'prod' ? 90 : 7
    enableTelemetry: false
    secrets: [
      {
        name: 'azure-openai-endpoint'
        value: azureOpenAI.properties.endpoint
        contentType: 'text/plain'
      }
      {
        name: 'azure-openai-model-id'
        value: primaryDeploymentName
        contentType: 'text/plain'
      }
      {
        name: 'applicationinsights-connection-string'
        value: applicationInsights.outputs.connectionString
        contentType: 'text/plain'
      }
    ]
  }
}

// Container Apps Environment
resource containerAppsEnvironment 'Microsoft.App/managedEnvironments@2024-02-02-preview' = {
  name: '${abbrs.appManagedEnvironments}${environmentName}-${resourceToken}'
  location: location
  properties: {
    daprAIConnectionString: applicationInsights.outputs.connectionString
    workloadProfiles: [
      {
        name: 'Consumption'
        workloadProfileType: 'Consumption'
      }
    ]
  }
}

// Container App for the .NET API
module containerApp './modules/containerApp.bicep' = {
  name: 'containerApp'
  params: {
    name: '${abbrs.appContainerApps}api-${environmentName}-${resourceToken}'
    location: location
    managedEnvironmentResourceId: containerAppsEnvironment.id
    keyVaultName: keyVault.outputs.name
    containerRegistryName: containerRegistry.outputs.name
    azureOpenAIResourceId: azureOpenAI.id
    containerImage: 'mcr.microsoft.com/dotnet/aspnet:8.0' // Placeholder image
    containerPort: 8080
    enableIngress: true
    publicNetworkAccess: containerAppPublicNetworkAccess
    secrets: [
      {
        name: 'azure-openai-endpoint'
        keyVaultUrl: '${keyVault.outputs.uri}secrets/azure-openai-endpoint'
        identity: 'system'
      }
      {
        name: 'azure-openai-model-id'
        keyVaultUrl: '${keyVault.outputs.uri}secrets/azure-openai-model-id'
        identity: 'system'
      }
      {
        name: 'azure-openai-deployments'
        keyVaultUrl: '${keyVault.outputs.uri}secrets/azure-openai-deployments'
        identity: 'system'
      }
      {
        name: 'applicationinsights-connection-string'
        keyVaultUrl: '${keyVault.outputs.uri}secrets/applicationinsights-connection-string'
        identity: 'system'
      }
    ]
    environmentVariables: [
      {
        name: 'ASPNETCORE_ENVIRONMENT'
        value: environmentName == 'prod' ? 'Production' : 'Development'
      }
      {
        name: 'ASPNETCORE_URLS'
        value: 'http://+:8080'
      }
      {
        name: 'AZURE_OPENAI_ENDPOINT'
        secretRef: 'azure-openai-endpoint'
      }
      {
        name: 'AZURE_OPENAI_MODEL_ID'
        secretRef: 'azure-openai-model-id'
      }
      {
        name: 'APPLICATIONINSIGHTS_CONNECTION_STRING'
        secretRef: 'applicationinsights-connection-string'
      }
    ]
    scaleMinReplicas: environmentName == 'prod' ? 1 : 0
    scaleMaxReplicas: environmentName == 'prod' ? 10 : 3
  }
}

// Static Web App for the React frontend
resource staticWebApp 'Microsoft.Web/staticSites@2023-12-01' = {
  name: '${abbrs.webStaticSites}${environmentName}-${resourceToken}'
  location: 'Central US' // Static Web Apps has limited region availability
  sku: {
    name: environmentName == 'prod' ? 'Standard' : 'Free'
    tier: environmentName == 'prod' ? 'Standard' : 'Free'
  }
  properties: {
    stagingEnvironmentPolicy: 'Enabled'
    allowConfigFileUpdates: true
    provider: 'DevOps'
    enterpriseGradeCdnStatus: 'Disabled'
  }
}

// Outputs for azd and pipeline usage
output AZURE_LOCATION string = location
output AZURE_TENANT_ID string = tenant().tenantId
output AZURE_RESOURCE_GROUP_NAME string = resourceGroup().name

output API_URI string = containerApp.outputs.uri
output API_FQDN string = containerApp.outputs.fqdn
output WEB_URI string = 'https://${staticWebApp.properties.defaultHostname}'

output AZURE_OPENAI_ENDPOINT string = azureOpenAI.properties.endpoint
output AZURE_OPENAI_NAME string = azureOpenAI.name
output AZURE_OPENAI_MODEL_ID string = primaryDeploymentName
output AZURE_OPENAI_DEPLOYMENTS array = azureOpenAiDeployments

output AZURE_CONTAINER_REGISTRY_ENDPOINT string = containerRegistry.outputs.loginServer
output AZURE_CONTAINER_REGISTRY_NAME string = containerRegistry.outputs.name

output AZURE_KEY_VAULT_NAME string = keyVault.outputs.name
output AZURE_KEY_VAULT_ENDPOINT string = keyVault.outputs.uri

output APPLICATIONINSIGHTS_CONNECTION_STRING string = applicationInsights.outputs.connectionString
output AZURE_LOG_ANALYTICS_WORKSPACE_ID string = logAnalytics.outputs.logAnalyticsWorkspaceId
