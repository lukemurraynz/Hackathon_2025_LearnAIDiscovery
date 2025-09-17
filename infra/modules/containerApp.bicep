// modules/containerApp.bicep - Container App for the .NET API backend
@description('The name of the container app')
param name string

@description('The location for the resource')
param location string = resourceGroup().location

@description('The resource ID of the managed environment')
param managedEnvironmentResourceId string

@description('The name of the Key Vault for secrets')
param keyVaultName string

@description('The name of the Container Registry')
param containerRegistryName string

@description('The resource ID of the Azure OpenAI service')
param azureOpenAIResourceId string

@description('The container image to deploy')
param containerImage string

@description('The port the container app listens on')
param containerPort int = 8080

@description('Whether to enable ingress')
param enableIngress bool = true

@description('Whether to allow public network access')
param publicNetworkAccess bool = true

@description('Secrets for the container app')
param secrets array = []

@description('Environment variables for the container app')
param environmentVariables array = []

@description('Minimum number of replicas')
param scaleMinReplicas int = 0

@description('Maximum number of replicas')
param scaleMaxReplicas int = 10

@description('Tags to apply to the Container App resource')
param tags object = {}

@description('User-assigned managed identity resource ID to attach to the container app')
param userAssignedIdentityResourceId string

@description('Principal ID of the user-assigned managed identity (used for role assignments)')
param userAssignedIdentityPrincipalId string

// Get existing resources
resource keyVault 'Microsoft.KeyVault/vaults@2023-07-01' existing = {
  name: keyVaultName
}

resource containerRegistry 'Microsoft.ContainerRegistry/registries@2023-11-01-preview' existing = {
  name: containerRegistryName
}

// Existing Azure OpenAI account (used for RBAC scope)
resource azureOpenAIExisting 'Microsoft.CognitiveServices/accounts@2023-05-01' existing = {
  name: last(split(azureOpenAIResourceId, '/'))
}

// Container App
resource containerApp 'Microsoft.App/containerApps@2024-02-02-preview' = {
  name: name
  location: location
  tags: tags
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: {
      '${userAssignedIdentityResourceId}': {}
    }
  }
  properties: {
    managedEnvironmentId: managedEnvironmentResourceId
    workloadProfileName: 'Consumption'
    configuration: {
      activeRevisionsMode: 'Single'
      ingress: enableIngress
        ? {
            external: publicNetworkAccess
            targetPort: containerPort
            transport: 'http'
            allowInsecure: false
            corsPolicy: {
              allowedOrigins: ['*']
              allowedMethods: ['GET', 'POST', 'PUT', 'DELETE', 'OPTIONS']
              allowedHeaders: ['*']
              allowCredentials: false
            }
          }
        : null
      secrets: secrets
      // Configure ACR registry with user-assigned identity so future image updates can pull
      registries: [
        {
          server: containerRegistry.properties.loginServer
          identity: userAssignedIdentityResourceId
        }
      ]
    }
    template: {
      containers: [
        {
          name: 'api'
          image: containerImage
          resources: {
            cpu: json('0.25')
            memory: '0.5Gi'
          }
          probes: [
            {
              type: 'Liveness'
              httpGet: {
                path: '/'
                port: containerPort
                scheme: 'HTTP'
              }
              initialDelaySeconds: 30
              periodSeconds: 30
              timeoutSeconds: 10
              failureThreshold: 3
            }
            {
              type: 'Readiness'
              httpGet: {
                path: '/'
                port: containerPort
                scheme: 'HTTP'
              }
              initialDelaySeconds: 5
              periodSeconds: 10
              timeoutSeconds: 5
              failureThreshold: 3
            }
          ]
          env: environmentVariables
        }
      ]
      scale: {
        minReplicas: scaleMinReplicas
        maxReplicas: scaleMaxReplicas
        rules: [
          {
            name: 'http-requests'
            http: {
              metadata: {
                concurrentRequests: '10'
              }
            }
          }
        ]
      }
    }
  }
}

// Role assignment for container app to access ACR
resource acrPullRole 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(containerApp.id, containerRegistry.id, 'AcrPull')
  scope: containerRegistry
  properties: {
    principalId: userAssignedIdentityPrincipalId
    roleDefinitionId: subscriptionResourceId(
      'Microsoft.Authorization/roleDefinitions',
      '7f951dda-4ed3-4680-a7ca-43fe172d538d'
    ) // AcrPull
    principalType: 'ServicePrincipal'
  }
}

// Role assignment for container app to access Azure OpenAI
resource azureOpenAIUserRole 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(containerApp.id, azureOpenAIResourceId, 'CognitiveServicesOpenAIUser')
  scope: azureOpenAIExisting
  properties: {
    principalId: userAssignedIdentityPrincipalId
    roleDefinitionId: subscriptionResourceId(
      'Microsoft.Authorization/roleDefinitions',
      '5e0bd9bd-7b93-4f28-af87-19fc36ad61bd'
    ) // Cognitive Services OpenAI User
    principalType: 'ServicePrincipal'
  }
}

// Role assignment for container app to access Key Vault
resource keyVaultSecretsUserRole 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(containerApp.id, keyVault.id, 'KeyVaultSecretsUser')
  scope: keyVault
  properties: {
    principalId: userAssignedIdentityPrincipalId
    roleDefinitionId: subscriptionResourceId(
      'Microsoft.Authorization/roleDefinitions',
      '4633458b-17de-408a-b874-0445c86b69e6'
    ) // Key Vault Secrets User
    principalType: 'ServicePrincipal'
  }
}

// Outputs
output id string = containerApp.id
output name string = containerApp.name
output fqdn string = enableIngress ? containerApp.properties.configuration.ingress!.fqdn : ''
output uri string = enableIngress ? 'https://${containerApp.properties.configuration.ingress!.fqdn}' : ''
// Note: System-assigned identity is not enabled for this app, so no principalId output
