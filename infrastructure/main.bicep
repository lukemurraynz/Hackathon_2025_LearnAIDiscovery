@description('The name of the function app that you wish to create.')
param appName string = 'azure-updates-generator'

@description('The language worker runtime to load in the function app.')
@allowed([
  'dotnet-isolated'
  'node'
  'python'
  'java'
])
param runtime string = 'dotnet-isolated'

@description('Location for all resources.')
param location string = resourceGroup().location

@description('The SKU for the hosting plan.')
param sku string = 'Y1'

@description('Azure OpenAI service name')
param openAiServiceName string

@description('Azure OpenAI deployment name for GPT-4o')
param openAiDeploymentName string = 'gpt-4o'

@description('Environment name (dev, staging, prod)')
param environmentName string = 'dev'

@description('SharePoint site configuration for presentation storage')
param sharePointSiteUrl string = ''
param sharePointSiteId string = ''
param sharePointLibraryId string = ''

var functionAppName = '${appName}-${environmentName}-func'
var hostingPlanName = '${appName}-${environmentName}-plan'
var applicationInsightsName = '${appName}-${environmentName}-ai'
var storageAccountName = '${replace(appName, '-', '')}${environmentName}st'
var functionWorkerRuntime = runtime

// Storage Account for Azure Functions
resource storageAccount 'Microsoft.Storage/storageAccounts@2023-01-01' = {
  name: storageAccountName
  location: location
  sku: {
    name: 'Standard_LRS'
  }
  kind: 'Storage'
  properties: {
    supportsHttpsTrafficOnly: true
    defaultToOAuthAuthentication: true
    allowBlobPublicAccess: false
    minimumTlsVersion: 'TLS1_2'
  }
}

// Application Insights
resource applicationInsights 'Microsoft.Insights/components@2020-02-02' = {
  name: applicationInsightsName
  location: location
  kind: 'web'
  properties: {
    Application_Type: 'web'
    Request_Source: 'rest'
  }
}

// Hosting Plan (Consumption Plan)
resource hostingPlan 'Microsoft.Web/serverfarms@2023-01-01' = {
  name: hostingPlanName
  location: location
  sku: {
    name: sku
    tier: 'Dynamic'
  }
  properties: {}
}

// Reference to existing Azure OpenAI service
resource openAiService 'Microsoft.CognitiveServices/accounts@2023-05-01' existing = {
  name: openAiServiceName
}

// Function App
resource functionApp 'Microsoft.Web/sites@2023-01-01' = {
  name: functionAppName
  location: location
  kind: 'functionapp'
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    serverFarmId: hostingPlan.id
    siteConfig: {
      appSettings: [
        {
          name: 'AzureWebJobsStorage'
          value: 'DefaultEndpointsProtocol=https;AccountName=${storageAccountName};EndpointSuffix=${environment().suffixes.storage};AccountKey=${storageAccount.listKeys().keys[0].value}'
        }
        {
          name: 'WEBSITE_CONTENTAZUREFILECONNECTIONSTRING'
          value: 'DefaultEndpointsProtocol=https;AccountName=${storageAccountName};EndpointSuffix=${environment().suffixes.storage};AccountKey=${storageAccount.listKeys().keys[0].value}'
        }
        {
          name: 'WEBSITE_CONTENTSHARE'
          value: toLower(functionAppName)
        }
        {
          name: 'FUNCTIONS_EXTENSION_VERSION'
          value: '~4'
        }
        {
          name: 'WEBSITE_NODE_DEFAULT_VERSION'
          value: '~18'
        }
        {
          name: 'APPINSIGHTS_INSTRUMENTATIONKEY'
          value: applicationInsights.properties.InstrumentationKey
        }
        {
          name: 'APPLICATIONINSIGHTS_CONNECTION_STRING'
          value: applicationInsights.properties.ConnectionString
        }
        {
          name: 'FUNCTIONS_WORKER_RUNTIME'
          value: functionWorkerRuntime
        }
        {
          name: 'AzureOpenAI:Endpoint'
          value: openAiService.properties.endpoint
        }
        {
          name: 'AzureOpenAI:DeploymentName'
          value: openAiDeploymentName
        }
        {
          name: 'SharePoint:SiteUrl'
          value: sharePointSiteUrl
        }
        {
          name: 'SharePoint:SiteId'
          value: sharePointSiteId
        }
        {
          name: 'SharePoint:LibraryId'
          value: sharePointLibraryId
        }
        {
          name: 'AzureUpdates:RssFeedUrl'
          value: 'https://azurecomcdn.azureedge.net/en-us/updates/feed/'
        }
        {
          name: 'AzureUpdates:MaxUpdatesPerRun'
          value: '10'
        }
        {
          name: 'AzureUpdates:DaysLookback'
          value: '7'
        }
      ]
      ftpsState: 'FtpsOnly'
      minTlsVersion: '1.2'
      netFrameworkVersion: 'v8.0'
    }
    httpsOnly: true
  }
}

// Assign Cognitive Services User role to Function App for Azure OpenAI access
resource cognitiveServicesUserRoleAssignment 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(openAiService.id, functionApp.id, 'Cognitive Services User')
  scope: openAiService
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', 'a97b65f3-24c7-4388-baec-2e87135dc908') // Cognitive Services User
    principalId: functionApp.identity.principalId
    principalType: 'ServicePrincipal'
  }
}

// Note: Microsoft Graph API permissions for the Function App's managed identity
// must be configured manually after deployment using Azure CLI or PowerShell:
//
// Required API permissions:
// - Files.ReadWrite.All (for SharePoint document libraries)
// - Sites.ReadWrite.All (for SharePoint sites access)
//
// To grant these permissions, run after deployment:
// az ad app permission admin-consent --id <function-app-managed-identity-object-id>
//
// Or use Microsoft Graph PowerShell:
// Connect-MgGraph -Scopes Application.ReadWrite.All
// New-MgServicePrincipalAppRoleAssignment -ServicePrincipalId <managed-identity-id> -AppRoleId <graph-app-role-id> -ResourceId <graph-service-principal-id>

@description('The name of the function app.')
output functionAppName string = functionApp.name

@description('The hostname of the function app.')
output functionAppHostName string = functionApp.properties.defaultHostName

@description('The resource ID of the function app.')
output functionAppResourceId string = functionApp.id

@description('The Application Insights Instrumentation Key.')
output applicationInsightsInstrumentationKey string = applicationInsights.properties.InstrumentationKey

@description('The Application Insights Connection String.')
output applicationInsightsConnectionString string = applicationInsights.properties.ConnectionString