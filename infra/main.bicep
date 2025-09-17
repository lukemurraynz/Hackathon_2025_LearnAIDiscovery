// main.bicep - Clean rebuilt orchestration with multi-model OpenAI support
targetScope = 'resourceGroup'

@minLength(1)
@maxLength(64)
@description('Environment name (e.g. dev, prod)')
param environmentName string

@minLength(1)
@description('Primary location for all resources')
param location string

@description('Indicates whether to enable public network access to the container app')
param containerAppPublicNetworkAccess bool = true

@description('Azure OpenAI deployments (multi-model). First item is primary chat model.')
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
    capacity: 1
  }
]

@description('Optional: Brave Search API key for community search. Leave empty to skip.')
@secure()
param braveSearchApiKey string = ''

// Variables
var abbrs = loadJsonContent('./abbreviations.json')
// Required token format per deployment policy: must contain this exact uniqueString expression
var resourceToken = uniqueString(subscription().id, resourceGroup().id, location, environmentName)
var shortToken = substring(resourceToken, 0, 8)
var primaryDeploymentName = azureOpenAiDeployments[0].name
var rawOpenAIBaseName = toLower('ao${environmentName}${shortToken}')
var openAIAccountName = substring(rawOpenAIBaseName, 0, min(length(rawOpenAIBaseName), 30))
var rawAcrName = toLower('${abbrs.containerRegistryRegistries}${environmentName}${shortToken}')
var acrName = substring(rawAcrName, 0, min(length(rawAcrName), 40))
var keyVaultName = 'kv${take(environmentName, 8)}${shortToken}'

// Log Analytics workspace
module logAnalytics 'br/public:avm/res/operational-insights/workspace:0.7.0' = {
  name: 'logAnalytics'
  params: {
    name: 'law-${environmentName}-${shortToken}'
    location: location
    dataRetention: environmentName == 'prod' ? 90 : 30
    enableTelemetry: false
  }
}

// Application Insights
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

// Container Registry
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

// Azure OpenAI Account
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

// Azure OpenAI Deployments (loop)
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

// Key Vault (store reference secrets)
// Compose secrets list with optional Brave search key
var baseSecrets = [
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
var extraSecrets = empty(braveSearchApiKey)
  ? []
  : [
      {
        name: 'brave-search-api-key'
        value: braveSearchApiKey
        contentType: 'text/plain'
      }
    ]
var kvSecrets = concat(baseSecrets, extraSecrets)

// Base environment variables for the API container
var baseEnvVars = [
  {
    name: 'ASPNETCORE_ENVIRONMENT'
    value: environmentName == 'prod' ? 'Production' : 'Development'
  }
  {
    name: 'ASPNETCORE_URLS'
    value: 'http://+:8080'
  }
  // Hierarchical keys for Program.cs IConfiguration binding
  {
    name: 'AzureOpenAI__Endpoint'
    value: azureOpenAI.properties.endpoint
  }
  {
    name: 'AzureOpenAI__ModelId'
    value: primaryDeploymentName
  }
  {
    name: 'APPLICATIONINSIGHTS_CONNECTION_STRING'
    value: applicationInsights.outputs.connectionString
  }
]

// Conditionally include Brave key env var
var braveEnvVars = empty(braveSearchApiKey)
  ? []
  : [
      {
        name: 'BRAVE_SEARCH_API_KEY'
        secretRef: 'brave-search-api-key'
      }
    ]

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
    secrets: kvSecrets
  }
}

// Container Apps Environment (no appLogsConfiguration to avoid shared key requirement)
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

// User-assigned managed identity for the Container App
resource userAssignedIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2018-11-30' = {
  name: '${abbrs.managedIdentityUserAssignedIdentities}${environmentName}-${resourceToken}'
  location: location
}

// Container App (.NET API) - direct env var injection (no KV secrets to avoid race)
module containerApp './modules/containerApp.bicep' = {
  name: 'containerApp'
  params: {
    name: '${abbrs.appContainerApps}api-${environmentName}-${resourceToken}'
    location: location
    managedEnvironmentResourceId: containerAppsEnvironment.id
    keyVaultName: keyVault.outputs.name
    containerRegistryName: containerRegistry.outputs.name
    azureOpenAIResourceId: azureOpenAI.id
    // Use required base image for initial provision; azd deployment will update with built image.
    containerImage: 'mcr.microsoft.com/azuredocs/containerapps-helloworld:latest'
    containerPort: 8080
    enableIngress: true
    publicNetworkAccess: containerAppPublicNetworkAccess
    // Attach user-assigned managed identity
    userAssignedIdentityResourceId: userAssignedIdentity.id
    userAssignedIdentityPrincipalId: userAssignedIdentity.properties.principalId
    secrets: empty(braveSearchApiKey)
      ? []
      : [
          {
            name: 'brave-search-api-key'
            // Key Vault secret reference for Container Apps (system assigned identity used)
            keyVaultUrl: '${keyVault.outputs.uri}secrets/brave-search-api-key'
            // Use user-assigned managed identity for secret resolution
            identity: userAssignedIdentity.id
          }
        ]
    environmentVariables: concat(baseEnvVars, braveEnvVars)
    // Ensure at least one replica to complete initial readiness
    scaleMinReplicas: 1
    scaleMaxReplicas: environmentName == 'prod' ? 10 : 3
    tags: {
      'azd-service-name': 'api'
      'azd-env-name': environmentName
    }
  }
}

// Ensure the user-assigned managed identity has AcrPull permission. Assign at the resource group scope
// (covers the container registry within the group and avoids cross-module dependency issues).
resource acrPullRoleMain 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(resourceGroup().id, userAssignedIdentity.id, 'AcrPullMain')
  scope: resourceGroup()
  properties: {
    principalId: userAssignedIdentity.properties.principalId
    roleDefinitionId: subscriptionResourceId(
      'Microsoft.Authorization/roleDefinitions',
      '7f951dda-4ed3-4680-a7ca-43fe172d538d'
    )
    principalType: 'ServicePrincipal'
  }
}

// Static Web App (React frontend)
resource staticWebApp 'Microsoft.Web/staticSites@2023-12-01' = {
  name: '${abbrs.webStaticSites}${environmentName}-${resourceToken}'
  location: 'Central US'
  tags: {
    'azd-service-name': 'web'
    'azd-env-name': environmentName
  }
  sku: {
    // Linked backends require the Standard plan
    name: 'Standard'
    tier: 'Standard'
  }
  properties: {
    stagingEnvironmentPolicy: 'Enabled'
    allowConfigFileUpdates: true
    provider: 'DevOps'
    enterpriseGradeCdnStatus: 'Disabled'
  }
}

// Link the Static Web App to the Container App backend so requests to /api/*
// are proxied automatically by SWA to the Container App.
resource swaLinkedBackend 'Microsoft.Web/staticSites/linkedBackends@2023-12-01' = {
  name: 'containerapp'
  parent: staticWebApp
  properties: {
    backendResourceId: containerApp.outputs.id
  }
}

// Outputs
output AZURE_LOCATION string = location
output AZURE_TENANT_ID string = tenant().tenantId
output AZURE_RESOURCE_GROUP_NAME string = resourceGroup().name
output RESOURCE_GROUP_ID string = resourceGroup().id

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
