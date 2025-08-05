# Microsoft Sentinel HSO Offering - Deployment Guide

## Prerequisites

### Azure Subscription Requirements
- Azure subscription with sufficient permissions
- Global Administrator or Security Administrator role
- Minimum 100GB Log Analytics workspace daily ingestion capacity
- Azure Resource Manager (ARM) deployment permissions

### Required Licenses
- Microsoft 365 E5 or equivalent security licenses
- Azure Active Directory Premium P2
- Microsoft Defender for Cloud (Standard tier)
- Microsoft Sentinel (consumption-based pricing)

### Network Requirements
- Internet connectivity for Azure services
- Firewall rules for Microsoft service endpoints
- DNS resolution for Azure services
- TLS 1.2 support for all communications

## Quick Start Deployment

### Option 1: New Sentinel Instance

1. **Clone the Repository**
   ```bash
   git clone https://github.com/your-org/sentinel-hso-offering.git
   cd sentinel-hso-offering
   ```

2. **Configure Variables**
   ```bash
   cd terraform/scenarios/new-sentinel
   cp terraform.tfvars.example terraform.tfvars
   # Edit terraform.tfvars with your specific values
   ```

3. **Deploy Infrastructure**
   ```bash
   # Initialize Terraform
   terraform init
   
   # Plan deployment
   terraform plan
   
   # Apply configuration
   terraform apply
   ```

4. **Verify Deployment**
   ```bash
   # Check Sentinel workspace
   az sentinel workspace show --resource-group <rg-name> --workspace-name <workspace-name>
   
   # Verify data connectors
   az sentinel data-connector list --resource-group <rg-name> --workspace-name <workspace-name>
   ```

### Option 2: Existing Sentinel Instance

1. **Configure for Existing Environment**
   ```bash
   cd terraform/scenarios/existing-sentinel
   cp terraform.tfvars.example terraform.tfvars
   # Update with existing resource information
   ```

2. **Deploy Enhancements**
   ```bash
   terraform init
   terraform plan
   terraform apply
   ```

## Detailed Configuration

### Azure Active Directory Setup

1. **Create Service Principal**
   ```bash
   az ad sp create-for-rbac --name "SentinelHSOServicePrincipal" \
     --role "Security Admin" \
     --scopes /subscriptions/<subscription-id>
   ```

2. **Configure Conditional Access**
   ```json
   {
     "displayName": "Sentinel Admin MFA Required",
     "state": "enabled",
     "conditions": {
       "applications": {
         "includeApplications": ["all"]
       },
       "users": {
         "includeGroups": ["sentinel-admins-group-id"]
       }
     },
     "grantControls": {
       "operator": "AND",
       "builtInControls": ["mfa"]
     }
   }
   ```

### Data Connector Configuration

#### Azure Active Directory
```bash
# Enable AAD data connector
az sentinel data-connector create \
  --resource-group $RESOURCE_GROUP \
  --workspace-name $WORKSPACE_NAME \
  --name "AzureActiveDirectory" \
  --kind "AzureActiveDirectory" \
  --tenant-id $TENANT_ID
```

#### Office 365
```bash
# Enable Office 365 data connector
az sentinel data-connector create \
  --resource-group $RESOURCE_GROUP \
  --workspace-name $WORKSPACE_NAME \
  --name "Office365" \
  --kind "Office365" \
  --tenant-id $TENANT_ID \
  --exchange true \
  --sharepoint true \
  --teams true
```

#### Microsoft Defender for Cloud
```bash
# Enable Defender for Cloud connector
az sentinel data-connector create \
  --resource-group $RESOURCE_GROUP \
  --workspace-name $WORKSPACE_NAME \
  --name "AzureSecurityCenter" \
  --kind "AzureSecurityCenter" \
  --subscription-id $SUBSCRIPTION_ID
```

### Analytics Rules Deployment

1. **Import Custom Rules**
   ```bash
   # Deploy Entra ID rules
   az sentinel alert-rule create \
     --resource-group $RESOURCE_GROUP \
     --workspace-name $WORKSPACE_NAME \
     --rule-id "suspicious-signin-location" \
     --display-name "Suspicious Sign-in from Unfamiliar Location" \
     --enabled true \
     --query-frequency "PT1H" \
     --query-period "P7D" \
     --severity "Medium" \
     --query "$(cat security/analytics-rules/entra-id-suspicious-signin.kql)"
   ```

2. **Enable Built-in Rules**
   ```bash
   # List available rule templates
   az sentinel alert-rule-template list \
     --resource-group $RESOURCE_GROUP \
     --workspace-name $WORKSPACE_NAME
   
   # Create rule from template
   az sentinel alert-rule create \
     --resource-group $RESOURCE_GROUP \
     --workspace-name $WORKSPACE_NAME \
     --alert-rule-template-name "template-id"
   ```

### RBAC Configuration

1. **Create Security Groups**
   ```bash
   # Create Sentinel Users group
   az ad group create \
     --display-name "Sentinel Users - HSO" \
     --mail-nickname "SentinelUsers" \
     --description "Users with access to Microsoft Sentinel"
   
   # Create Sentinel Admins group
   az ad group create \
     --display-name "Sentinel Administrators - HSO" \
     --mail-nickname "SentinelAdmins" \
     --description "Administrators with full Sentinel access"
   ```

2. **Assign Role Permissions**
   ```bash
   # Assign Sentinel Contributor role
   az role assignment create \
     --assignee-object-id $GROUP_OBJECT_ID \
     --role "Microsoft Sentinel Contributor" \
     --scope /subscriptions/$SUBSCRIPTION_ID/resourceGroups/$RESOURCE_GROUP
   ```

### Workbook Deployment

1. **Deploy Security Dashboards**
   ```bash
   # Deploy HSO Security Overview workbook
   az sentinel workbook create \
     --resource-group $RESOURCE_GROUP \
     --workspace-name $WORKSPACE_NAME \
     --workbook-id "hso-security-overview" \
     --display-name "HSO Security Overview" \
     --serialized-data "$(cat security/workbooks/hso-overview.json)"
   ```

2. **Configure Custom Workbooks**
   - Compliance Dashboard
   - Threat Hunting Workbook
   - Incident Response Dashboard
   - User Activity Analysis

### Playbook Configuration

1. **Deploy Logic Apps**
   ```bash
   # Deploy compromised account response playbook
   az deployment group create \
     --resource-group $RESOURCE_GROUP \
     --template-file security/playbooks/compromised-account-response.json \
     --parameters @security/playbooks/parameters.json
   ```

2. **Configure API Connections**
   ```bash
   # Configure Azure AD connection
   az resource create \
     --resource-group $RESOURCE_GROUP \
     --resource-type "Microsoft.Web/connections" \
     --name "azuread" \
     --properties '{
       "api": {
         "id": "/subscriptions/subscription-id/providers/Microsoft.Web/locations/location/managedApis/azuread"
       },
       "displayName": "Azure AD Connection"
     }'
   ```

## Post-Deployment Configuration

### 1. Data Source Verification

```bash
# Verify data ingestion
az monitor log-analytics query \
  --workspace $WORKSPACE_ID \
  --analytics-query "
    union *
    | where TimeGenerated > ago(1h)
    | summarize count() by Type
    | order by count_ desc
  "
```

### 2. Alert Rule Testing

```kql
-- Test analytics rule
SecurityEvent
| where TimeGenerated > ago(1h)
| where EventID == 4625  // Failed logon
| limit 1
```

### 3. Incident Response Testing

```bash
# Create test incident
az sentinel incident create \
  --resource-group $RESOURCE_GROUP \
  --workspace-name $WORKSPACE_NAME \
  --incident-id "test-incident-001" \
  --title "Test Incident - Deployment Verification" \
  --description "Test incident created during deployment verification" \
  --severity "Informational" \
  --status "New"
```

### 4. Compliance Validation

```bash
# Run compliance assessment
az policy state list \
  --resource-group $RESOURCE_GROUP \
  --filter "ComplianceState eq 'NonCompliant'"
```

## Monitoring and Maintenance

### Health Monitoring

1. **Workspace Health**
   ```kql
   _LogOperation
   | where TimeGenerated > ago(1h)
   | where Level == "Error"
   | summarize ErrorCount = count() by Category
   ```

2. **Data Connector Status**
   ```kql
   Heartbeat
   | where TimeGenerated > ago(15m)
   | summarize LastHeartbeat = max(TimeGenerated) by Computer
   | where LastHeartbeat < ago(10m)
   ```

3. **Alert Rule Performance**
   ```kql
   SecurityIncident
   | where TimeGenerated > ago(24h)
   | summarize 
       TotalIncidents = count(),
       HighSeverity = countif(Severity == "High"),
       FalsePositives = countif(Classification == "FalsePositive")
   by bin(TimeGenerated, 1h)
   ```

### Regular Maintenance Tasks

1. **Weekly Tasks**
   - Review new incidents
   - Update threat intelligence
   - Check data connector health
   - Review false positives

2. **Monthly Tasks**
   - Analytics rule tuning
   - Access review completion
   - Compliance reporting
   - Performance optimization

3. **Quarterly Tasks**
   - Security assessment
   - Playbook effectiveness review
   - User training updates
   - Architecture review

## Troubleshooting

### Common Issues

1. **Data Ingestion Problems**
   ```bash
   # Check workspace quota
   az monitor log-analytics workspace show \
     --resource-group $RESOURCE_GROUP \
     --workspace-name $WORKSPACE_NAME \
     --query "properties.retentionInDays,properties.sku"
   ```

2. **Analytics Rule Failures**
   ```kql
   _LogOperation
   | where TimeGenerated > ago(1h)
   | where Category == "Query"
   | where Level == "Error"
   | project TimeGenerated, OperationName, Detail
   ```

3. **Playbook Execution Issues**
   ```bash
   # Check Logic App run history
   az logic workflow show \
     --resource-group $RESOURCE_GROUP \
     --name $PLAYBOOK_NAME \
     --query "properties.state"
   ```

### Performance Optimization

1. **Query Optimization**
   - Use time filters in all queries
   - Limit result sets appropriately
   - Use summarize operations efficiently
   - Optimize join operations

2. **Alert Tuning**
   - Reduce false positive rates
   - Adjust threshold values
   - Implement proper exclusions
   - Use allow lists where appropriate

3. **Cost Management**
   - Monitor daily ingestion volumes
   - Implement data retention policies
   - Use sampling for high-volume logs
   - Regular cost analysis and optimization

## Support and Documentation

### Getting Help
- [Microsoft Sentinel Documentation](https://docs.microsoft.com/azure/sentinel/)
- [HSO Security Team Contact](mailto:security@hso.com)
- [Azure Support Portal](https://portal.azure.com/#blade/Microsoft_Azure_Support/HelpAndSupportBlade)

### Additional Resources
- [Sentinel Community](https://github.com/Azure/Azure-Sentinel)
- [KQL Query Language Reference](https://docs.microsoft.com/azure/data-explorer/kql-quick-reference)
- [Security Best Practices](docs/security-best-practices.md)
- [Compliance Frameworks](compliance/frameworks/)

### Training Materials
- Security Analyst Training Guide
- Administrator Quick Start Guide
- End User Security Awareness
- Compliance and Governance Training