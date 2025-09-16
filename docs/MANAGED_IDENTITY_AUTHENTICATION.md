# Azure OpenAI Managed Identity Authentication

This document explains how the Microsoft Learn Content Discovery system has been updated to use Azure OpenAI with Managed Identity authentication instead of API keys for improved security.

## Overview

The system now supports two authentication methods with automatic fallback:

1. **Primary**: Azure OpenAI with Managed Identity (recommended for production)
2. **Fallback**: OpenAI with API Key (for development/testing)

## Architecture Changes

### Before
```
Container App → OpenAI API
Authentication: API Key stored in Key Vault
```

### After
```
Container App (System-Assigned Managed Identity) → Azure OpenAI
Authentication: RBAC role assignment (Cognitive Services OpenAI User)
```

## Configuration

### Environment Variables

#### For Azure OpenAI (Managed Identity)
- `AZURE_OPENAI_ENDPOINT`: The Azure OpenAI service endpoint URL
- `AZURE_OPENAI_MODEL_ID`: The deployment name for the model (default: gpt-4)

#### For OpenAI Fallback (API Key)
- `OPENAI_API_KEY`: OpenAI API key for fallback authentication
- `OpenAI__ModelId`: OpenAI model ID (default: gpt-4)

### Azure Resources

The infrastructure provisions:

1. **Azure OpenAI Service** (`aoai-{env}-{token}`)
   - SKU: S0 (Standard)
   - Model Deployment: GPT-4 (Standard, 20 capacity)
   - Public network access enabled

2. **Role Assignment**
   - Principal: Container App system-assigned managed identity
   - Role: Cognitive Services OpenAI User (`5e0bd9bd-7b93-4f28-af87-19fc36ad61bd`)
   - Scope: Resource group level

3. **Key Vault Updates**
   - Stores Azure OpenAI endpoint URL
   - Stores deployment model ID
   - No longer stores API keys

## Authentication Flow

1. **Startup**: Application attempts Azure OpenAI with `DefaultAzureCredential`
2. **Local Development**: Uses Azure CLI or Visual Studio credentials
3. **Azure Deployment**: Uses Container App system-assigned managed identity
4. **Fallback**: If Azure OpenAI fails, falls back to OpenAI with API key

## Health Check

The `/health` endpoint now reports the configured authentication method:

```json
{
  "status": "healthy",
  "timestamp": "2025-01-XX...",
  "service": "Microsoft Learn Content Discovery - Semantic Kernel C#",
  "version": "1.0.0",
  "aiService": "Azure OpenAI (Managed Identity)",
  "managedIdentity": true
}
```

## Benefits

1. **Security**: No API keys to manage or rotate
2. **Audit Trail**: All API calls are logged with the managed identity
3. **Principle of Least Privilege**: Specific role assignment for OpenAI access only
4. **Automatic Credential Management**: Azure handles credential lifecycle
5. **Zero Trust**: Authentication based on Azure AD identity

## Deployment Requirements

### Prerequisites
- Azure subscription with Azure OpenAI access
- Sufficient quota for GPT-4 deployments
- Container Apps environment
- Key Vault with RBAC enabled

### Deployment Steps

1. **Deploy Infrastructure**:
   ```bash
   azd provision
   ```

2. **Deploy Application**:
   ```bash
   azd deploy
   ```

3. **Verify Authentication**:
   ```bash
   curl https://{app-url}/health
   ```

### Role Assignments

The infrastructure automatically creates the following role assignment:

```bicep
resource azureOpenAIUserRole 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(containerApp.id, azureOpenAIResourceId, 'CognitiveServicesOpenAIUser')
  scope: resourceGroup()
  properties: {
    principalId: containerApp.identity.principalId
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', '5e0bd9bd-7b93-4f28-af87-19fc36ad61bd')
    principalType: 'ServicePrincipal'
  }
}
```

## Troubleshooting

### Common Issues

1. **Access Denied Errors**
   - Verify role assignment exists
   - Check managed identity is enabled
   - Ensure Azure OpenAI resource is accessible

2. **Quota Limitations**
   - Check Azure OpenAI quota in the region
   - Consider using different regions or deployment types

3. **Local Development**
   - Run `az login` to authenticate
   - Set `AZURE_OPENAI_ENDPOINT` environment variable
   - Ensure user has appropriate Azure OpenAI permissions

### Logs

Monitor application logs for authentication status:
- "Configured Azure OpenAI with Managed Identity authentication" - Success
- "Failed to configure Azure OpenAI with Managed Identity" - Will fallback to API key
- "WARNING: No AI service configured" - No valid configuration found

## Migration from API Keys

Existing deployments will automatically benefit from this change:

1. Deploy new infrastructure with Azure OpenAI
2. Application will automatically detect and use Azure OpenAI
3. Remove OPENAI_API_KEY environment variable when ready
4. Keep API key as fallback during transition period

## Cost Implications

- Azure OpenAI pricing is consumption-based
- No additional cost for managed identity authentication
- Standard pricing for GPT-4 usage applies
- Key Vault storage costs reduced (fewer secrets)

## Security Considerations

- Managed identity cannot be exported or shared
- Role assignments can be audited and monitored
- Automatic credential rotation (no manual intervention)
- Reduced attack surface (no stored credentials)
- Compliant with zero-trust security principles