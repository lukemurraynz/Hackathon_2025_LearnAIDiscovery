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

@description('Microsoft Graph application settings')
param graphTenantId string = ''
param graphClientId string = ''
param sharePointSiteId string = ''
param sharePointDriveId string = ''

@description('CosmosDB database name')
param cosmosDbDatabaseName string = 'AzureUpdatesDB'

@description('CosmosDB container name')
param cosmosDbContainerName string = 'AzureUpdates'

var functionAppName = '${appName}-${environmentName}-func'
var hostingPlanName = '${appName}-${environmentName}-plan'
var applicationInsightsName = '${appName}-${environmentName}-ai'
var storageAccountName = '${replace(appName, '-', '')}${environmentName}st'
var cosmosDbAccountName = '${replace(appName, '-', '')}-${environmentName}-cosmos'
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

// Cosmos DB Account
resource cosmosDbAccount 'Microsoft.DocumentDB/databaseAccounts@2023-04-15' = {
  name: cosmosDbAccountName
  location: location
  kind: 'GlobalDocumentDB'
  properties: {
    databaseAccountOfferType: 'Standard'
    consistencyPolicy: {
      defaultConsistencyLevel: 'Session'
    }
    locations: [
      {
        locationName: location
        failoverPriority: 0
      }
    ]
    capabilities: [
      {
        name: 'EnableServerless'
      }
    ]
    backupPolicy: {
      type: 'Continuous'
    }
    enableAutomaticFailover: false
    enableMultipleWriteLocations: false
  }
}

// Cosmos DB Database
resource cosmosDbDatabase 'Microsoft.DocumentDB/databaseAccounts/sqlDatabases@2023-04-15' = {
  name: cosmosDbDatabaseName
  parent: cosmosDbAccount
  properties: {
    resource: {
      id: cosmosDbDatabaseName
    }
  }
}

// Cosmos DB Container for Azure Updates
resource cosmosDbContainer 'Microsoft.DocumentDB/databaseAccounts/sqlDatabases/containers@2023-04-15' = {
  name: cosmosDbContainerName
  parent: cosmosDbDatabase
  properties: {
    resource: {
      id: cosmosDbContainerName
      partitionKey: {
        paths: [
          '/id'
        ]
        kind: 'Hash'
      }
      indexingPolicy: {
        indexingMode: 'consistent'
        automatic: true
        includedPaths: [
          {
            path: '/*'
          }
        ]
        excludedPaths: [
          {
            path: '/"_etag"/?'
          }
        ]
        compositeIndexes: [
          [
            {
              path: '/publishedDate'
              order: 'descending'
            }
            {
              path: '/priority'
              order: 'ascending'
            }
          ]
          [
            {
              path: '/category'
              order: 'ascending'
            }
            {
              path: '/publishedDate'
              order: 'descending'
            }
          ]
        ]
      }
      uniqueKeyPolicy: {
        uniqueKeys: []
      }
    }
  }
}

// Cosmos DB Container for Presentations
resource cosmosDbPresentationsContainer 'Microsoft.DocumentDB/databaseAccounts/sqlDatabases/containers@2023-04-15' = {
  name: 'Presentations'
  parent: cosmosDbDatabase
  properties: {
    resource: {
      id: 'Presentations'
      partitionKey: {
        paths: [
          '/audienceType'
        ]
        kind: 'Hash'
      }
      indexingPolicy: {
        indexingMode: 'consistent'
        automatic: true
        includedPaths: [
          {
            path: '/*'
          }
        ]
        excludedPaths: [
          {
            path: '/"_etag"/?'
          }
        ]
        compositeIndexes: [
          [
            {
              path: '/createdDate'
              order: 'descending'
            }
            {
              path: '/audienceType'
              order: 'ascending'
            }
          ]
        ]
      }
    }
  }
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
          name: 'MicrosoftGraph:TenantId'
          value: graphTenantId
        }
        {
          name: 'MicrosoftGraph:ClientId'
          value: graphClientId
        }
        {
          name: 'SharePoint:SiteId'
          value: sharePointSiteId
        }
        {
          name: 'SharePoint:DriveId'
          value: sharePointDriveId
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
        {
          name: 'CosmosDB:Endpoint'
          value: cosmosDbAccount.properties.documentEndpoint
        }
        {
          name: 'CosmosDB:DatabaseName'
          value: cosmosDbDatabaseName
        }
        {
          name: 'CosmosDB:ContainerName'
          value: cosmosDbContainerName
        }
        {
          name: 'CosmosDB:PresentationsContainerName'
          value: 'Presentations'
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

// Cosmos DB native RBAC - Create role assignment for Function App managed identity
var roleDefinitionId = '00000000-0000-0000-0000-000000000002' // Cosmos DB Built-in Data Contributor
var roleAssignmentId = guid(roleDefinitionId, functionAppName, cosmosDbAccount.id)

resource cosmosDbRoleAssignment 'Microsoft.DocumentDB/databaseAccounts/sqlRoleAssignments@2024-11-15' = {
  parent: cosmosDbAccount
  name: roleAssignmentId
  properties: {
    roleDefinitionId: '${cosmosDbAccount.id}/sqlRoleDefinitions/${roleDefinitionId}'
    principalId: functionApp.identity.principalId
    scope: cosmosDbAccount.id
  }
}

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

@description('The Cosmos DB account endpoint.')
output cosmosDbEndpoint string = cosmosDbAccount.properties.documentEndpoint

@description('The Cosmos DB account name.')
output cosmosDbAccountName string = cosmosDbAccount.name

@description('The Cosmos DB database name.')
output cosmosDbDatabaseName string = cosmosDbDatabaseName