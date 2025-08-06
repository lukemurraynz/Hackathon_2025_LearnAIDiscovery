# New Deployment Scenario

## Microsoft Sentinel HSO Offering - New Instance Deployment

This scenario deploys a new Microsoft Sentinel instance with the complete HSO security offering, including all analytics rules, hunting queries, workbooks, and playbooks.

### Prerequisites

- Azure subscription with Owner or Contributor permissions
- Azure CLI or PowerShell with appropriate modules
- Terraform 1.5.0 or later
- Service Principal with appropriate permissions (optional, for automation)

### Deployment Configuration

Create a `terraform.tfvars` file with your specific configuration:

```hcl
# Basic Configuration
resource_group_name = "rg-sentinel-hso-prod-aue"
location           = "Australia East"
tenant_id         = "00000000-0000-0000-0000-000000000000"
subscription_id   = "00000000-0000-0000-0000-000000000000"

# Log Analytics Configuration
log_analytics_workspace_name = "law-sentinel-hso-prod-aue"
log_analytics_sku           = "PerGB2018"
log_retention_days          = 90
daily_quota_gb             = 50

# Storage and Key Vault
storage_account_name      = "sthsosentinelprodaue001"
key_vault_name           = "kv-hso-sentinel-prod-aue"
key_vault_admin_object_id = "00000000-0000-0000-0000-000000000000"

# Automation
automation_account_name  = "aa-hso-sentinel-prod-aue"
managed_identity_name    = "mi-hso-sentinel-prod-aue"
application_insights_name = "ai-hso-sentinel-prod-aue"

# Feature Enablement
enable_office365_exchange    = true
enable_office365_sharepoint  = true
enable_office365_teams       = true
enable_dynamics365_connector = true

# Analytics Rules Configuration
enable_entra_id_rules    = true
enable_dynamics365_rules = true
enable_office365_rules  = true

# UEBA Configuration
ueba_data_sources = [
  "AuditLogs",
  "AzureActivity", 
  "SecurityEvent",
  "SigninLogs",
  "OfficeActivity",
  "ThreatIntelligenceIndicator"
]

# Tagging
tags = {
  Environment   = "Production"
  Project      = "HSO-Sentinel"
  Owner        = "Security-Team"
  CostCenter   = "IT-Security"
  Compliance   = "SOCI-Essential8-ISM-ISO27001"
  Classification = "Confidential"
  DataResidency = "Australia"
}
```

### Step-by-Step Deployment

1. **Initialize Terraform**
   ```bash
   cd terraform/scenarios/new-deployment
   terraform init
   ```

2. **Plan Deployment**
   ```bash
   terraform plan -var-file="terraform.tfvars"
   ```

3. **Deploy Infrastructure**
   ```bash
   terraform apply -var-file="terraform.tfvars"
   ```

4. **Verify Deployment**
   ```bash
   # Check resource group
   az group show --name "rg-sentinel-hso-prod-aue"
   
   # Verify Sentinel workspace
   az sentinel workspace show --resource-group "rg-sentinel-hso-prod-aue" --workspace-name "law-sentinel-hso-prod-aue"
   ```

### Post-Deployment Configuration

1. **Configure Data Connectors**
   - Verify Entra ID connector is active
   - Confirm Azure Activity logs are flowing
   - Test Office 365 data ingestion (if enabled)
   - Validate Dynamics 365 connector (if enabled)

2. **Validate Analytics Rules**
   ```kql
   // Check analytics rules are active
   SecurityAlert
   | where TimeGenerated > ago(1h)
   | where AlertName startswith "HSO-"
   | summarize count() by AlertName
   ```

3. **Test Hunting Queries**
   ```kql
   // Test cross-platform correlation hunt
   let timeRange = 24h;
   AuditLogs
   | where TimeGenerated > ago(timeRange)
   | where OperationName contains "Add member to role"
   | take 5
   ```

4. **Verify Workbooks**
   - Open "HSO Security Overview Dashboard"
   - Check "HSO Entra ID Detailed Analysis"
   - Review "HSO Compliance Dashboard"

### Expected Deployment Time

- **Infrastructure Deployment**: 15-20 minutes
- **Data Connector Configuration**: 5-10 minutes
- **Initial Data Ingestion**: 30-60 minutes
- **Full Operational Status**: 2-4 hours

### Deployment Validation Checklist

- [ ] Resource group created successfully
- [ ] Log Analytics workspace deployed with correct retention
- [ ] Sentinel workspace activated
- [ ] All analytics rules enabled and operational
- [ ] Data connectors configured and ingesting data
- [ ] Hunting queries accessible and functional
- [ ] Workbooks displaying data correctly
- [ ] Managed identity has appropriate permissions
- [ ] Key Vault accessible with required permissions
- [ ] Storage account configured for playbook data
- [ ] Application Insights collecting telemetry

### Troubleshooting Common Issues

1. **Permission Issues**
   ```bash
   # Check current permissions
   az role assignment list --assignee $(az account show --query user.name -o tsv) --scope /subscriptions/{subscription-id}
   ```

2. **Data Ingestion Delays**
   ```kql
   // Check data ingestion status
   Usage
   | where TimeGenerated > ago(1h)
   | where DataType in ("AuditLogs", "SigninLogs", "AzureActivity")
   | summarize RecordsIngested = sum(Quantity) by DataType
   ```

3. **Analytics Rule Failures**
   ```kql
   // Check for analytics rule errors
   SecurityAlert
   | where TimeGenerated > ago(24h)
   | where AlertName contains "Failed"
   | project TimeGenerated, AlertName, Description
   ```

### Cost Estimation

Based on typical HSO environment (1000 users, moderate activity):

- **Log Analytics Workspace**: $300-500/month (10-20GB/day)
- **Sentinel Analytics**: $150-250/month
- **Storage Account**: $10-20/month
- **Key Vault**: $5-10/month
- **Automation Account**: $10-15/month
- **Application Insights**: $20-30/month

**Total Estimated Monthly Cost**: $495-825

### Security Considerations

1. **Network Security**
   - All resources deployed with private endpoints where possible
   - NSGs configured with least privilege access
   - No public internet access to sensitive resources

2. **Identity Security**
   - Managed identity used for service-to-service authentication
   - Key Vault access restricted to authorized identities
   - PIM enabled for administrative access

3. **Data Protection**
   - All data encrypted at rest with customer-managed keys
   - Data residency maintained within Australia
   - Retention policies aligned with compliance requirements

### Compliance Validation

After deployment, run these queries to validate compliance:

```kql
// SOCI Compliance Check
SecurityIncident
| where TimeGenerated > ago(7d)
| summarize 
    TotalIncidents = count(),
    HighSeverityIncidents = countif(Severity == "High"),
    AvgResolutionTime = avg(datetime_diff('hour', ClosedTime, CreatedTime))

// Essential 8 Validation
SecurityEvent
| where TimeGenerated > ago(24h)
| where EventID in (865, 866, 867, 868)
| summarize ApplicationControlEvents = count() by Computer

// ISO27001 Access Control Check
AuditLogs
| where TimeGenerated > ago(7d)
| where OperationName in ("Add member to role", "Remove member from role")
| summarize AccessChanges = count() by Result
```

This new deployment scenario provides a complete, production-ready Microsoft Sentinel instance tailored for HSO requirements with comprehensive security monitoring and compliance alignment.