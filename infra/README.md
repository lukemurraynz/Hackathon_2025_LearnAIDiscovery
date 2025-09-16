# Infrastructure Documentation

This directory contains the Infrastructure as Code (IaC) for the Microsoft Learn AI Discovery System using Azure Bicep and Azure Verified Modules (AVM).

## Architecture Overview

The solution deploys a modern, scalable architecture on Azure:

```mermaid
graph TB
    Internet[Internet] --> SWA[Azure Static Web Apps]
    Internet --> ACA[Azure Container Apps]
    
    SWA --> |API Calls| ACA
    ACA --> KV[Azure Key Vault]
    ACA --> ACR[Azure Container Registry]
    ACA --> LAW[Log Analytics]
    
    KV --> |Secrets| ACA
    ACR --> |Container Images| ACA
    LAW --> |Logs & Metrics| AppInsights[Application Insights]
    
    subgraph "Azure Resource Group"
        SWA
        ACA
        KV
        ACR
        LAW
        AppInsights
        ACAE[Container Apps Environment]
    end
```

## Components

### Azure Resources

| Resource | Purpose | SKU/Tier |
|----------|---------|----------|
| **Static Web Apps** | React frontend hosting with global CDN | Free/Standard |
| **Container Apps** | .NET API backend with auto-scaling | Consumption |
| **Container Registry** | Private Docker image storage | Basic |
| **Key Vault** | Secure secrets management | Standard |
| **Log Analytics** | Centralized logging and monitoring | Pay-as-you-go |
| **Application Insights** | Application performance monitoring | Standard |

### Security Features

- **Managed Identity**: Passwordless authentication between services
- **RBAC**: Principle of least privilege access control
- **Key Vault**: Encrypted secret storage with audit logs
- **Private Container Registry**: Secure image storage
- **HTTPS Only**: TLS encryption for all communications

### Cost Optimization

- **Scale-to-Zero**: Container Apps scale down to 0 replicas when idle
- **Consumption Billing**: Pay only for actual usage
- **Shared Resources**: Log Analytics workspace shared across services
- **Basic SKUs**: Cost-effective tiers for non-production environments

## Deployment

### Prerequisites

1. **Azure CLI** installed and authenticated
2. **Azure Developer CLI (azd)** installed
3. **OpenAI API Key** for AI functionality
4. **Azure Subscription** with Contributor access

### Quick Start

```bash
# Clone the repository
git clone <repository-url>
cd microsoft-learn-ai-discovery

# Initialize azd environment
azd env new <environment-name>

# Set required environment variables
azd env set AZURE_LOCATION "eastus2"
azd env set OPENAI_API_KEY "<your-openai-api-key>"

# Deploy infrastructure and applications
azd up
```

### Environment Configuration

The deployment supports multiple environments with different configurations:

#### Development Environment
```bash
azd env new dev
azd env set AZURE_LOCATION "eastus2"
azd env set OPENAI_API_KEY "<your-openai-api-key>"
```

#### Production Environment  
```bash
azd env new prod
azd env set AZURE_LOCATION "eastus2" 
azd env set OPENAI_API_KEY "<your-openai-api-key>"
```

### Manual Deployment Steps

If you prefer manual deployment:

```bash
# 1. Build applications
cd src/semantic-kernel-dotnet && dotnet build --configuration Release
cd ../frontend && npm ci && npm run build

# 2. Deploy infrastructure
az deployment sub create \
  --location eastus2 \
  --template-file infra/main.bicep \
  --parameters @infra/main.parameters.json

# 3. Build and push container image
az acr build --registry <acr-name> --image api:latest ./src/semantic-kernel-dotnet

# 4. Update container app with new image
az containerapp update \
  --name <container-app-name> \
  --resource-group <resource-group-name> \
  --image <acr-name>.azurecr.io/api:latest
```

## Configuration

### Environment Variables

The following environment variables are required:

| Variable | Description | Example |
|----------|-------------|---------|
| `AZURE_ENV_NAME` | Environment name for resource naming | `dev`, `prod` |
| `AZURE_LOCATION` | Azure region for deployment | `eastus2` |
| `AZURE_SUBSCRIPTION_ID` | Target Azure subscription | `12345678-1234-1234-1234-123456789012` |
| `OPENAI_API_KEY` | OpenAI API key for AI features | `sk-...` |

### Application Settings

The container app is configured with:

```bash
ASPNETCORE_ENVIRONMENT=Production
ASPNETCORE_URLS=http://+:8080
OpenAI__ApiKey=<from-key-vault>
OpenAI__ModelId=gpt-4
APPLICATIONINSIGHTS_CONNECTION_STRING=<from-key-vault>
```

## Monitoring and Observability

### Health Checks

- **API Health Endpoint**: `GET /health`
- **Container Health Probes**: Liveness and readiness probes configured
- **Application Insights**: Automatic telemetry collection

### Logging

- **Structured Logging**: JSON-formatted logs for easy parsing
- **Log Analytics**: Centralized log aggregation
- **Application Insights**: Performance and error tracking

### Scaling

- **Auto-scaling**: Based on HTTP request concurrency
- **Scale Rules**: 
  - Min Replicas: 0 (dev), 1 (prod)
  - Max Replicas: 3 (dev), 10 (prod)
  - Scale Trigger: 10 concurrent requests

## Troubleshooting

### Common Issues

1. **Container App Won't Start**
   ```bash
   # Check logs
   az containerapp logs show --name <app-name> --resource-group <rg-name>
   
   # Check revisions
   az containerapp revision list --name <app-name> --resource-group <rg-name>
   ```

2. **Key Vault Access Denied**
   ```bash
   # Verify managed identity permissions
   az role assignment list --assignee <managed-identity-principal-id>
   ```

3. **Container Registry Access Issues**
   ```bash
   # Check ACR login server and credentials
   az acr show --name <acr-name> --query loginServer
   az acr credential show --name <acr-name>
   ```

### Debug Commands

```bash
# View deployment status
azd monitor --live

# Check resource group
az group show --name <resource-group-name>

# Validate Bicep templates
az deployment group validate \
  --resource-group <resource-group-name> \
  --template-file infra/main.bicep \
  --parameters @infra/main.parameters.json
```

## Security Considerations

### Network Security
- All resources deployed with TLS/HTTPS encryption
- Container Apps ingress configured for HTTPS only
- CORS policies configured for frontend-backend communication

### Identity and Access Management
- System-assigned managed identities for service-to-service authentication
- RBAC role assignments with minimal required permissions
- Key Vault access auditing enabled

### Secrets Management
- OpenAI API key stored in Key Vault
- Connection strings and sensitive configuration in Key Vault
- No secrets in source code or environment variables

## Cost Management

### Estimated Monthly Costs (USD)

| Component | Development | Production |
|-----------|-------------|------------|
| Static Web Apps | Free | $9 |
| Container Apps | $0-5 | $20-50 |
| Container Registry | $5 | $5 |
| Key Vault | $1 | $3 |
| Log Analytics | $2-5 | $10-25 |
| **Total** | **$8-16** | **$47-92** |

*Costs are estimates and may vary based on usage patterns and region*

### Cost Optimization Tips

1. Use scale-to-zero for development environments
2. Set up cost alerts and budgets
3. Review and clean up unused resources regularly
4. Use Azure Advisor recommendations

## Updates and Maintenance

### Infrastructure Updates
```bash
# Update to latest Bicep templates
azd deploy

# Update individual services
azd deploy api
azd deploy web
```

### Application Updates
```bash
# Deploy code changes
azd deploy

# Or deploy specific service
azd deploy api
```

### Monitoring Updates
- Review Application Insights telemetry monthly
- Check Log Analytics retention policies
- Update alert rules based on operational learnings