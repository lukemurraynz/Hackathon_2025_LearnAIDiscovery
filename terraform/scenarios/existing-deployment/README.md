# Existing Deployment Scenario

## Microsoft Sentinel HSO Offering - Extend Existing Instance

This scenario extends an existing Microsoft Sentinel instance with the HSO security offering, adding specialized analytics rules, hunting queries, workbooks, and playbooks while preserving existing configurations.

### Prerequisites

- Existing Microsoft Sentinel instance
- Microsoft Sentinel Contributor permissions
- Log Analytics Contributor permissions
- Logic App Contributor permissions (for playbooks)
- Azure CLI or PowerShell with appropriate modules
- Terraform 1.5.0 or later

### Pre-Deployment Assessment

Before deploying the HSO extensions, assess your existing environment:

1. **Document Current State**
   ```bash
   # List existing analytics rules
   az sentinel alert-rule list --resource-group "your-rg" --workspace-name "your-workspace"
   
   # Check data connectors
   az sentinel data-connector list --resource-group "your-rg" --workspace-name "your-workspace"
   
   # Review current workbooks
   az monitor workbook list --resource-group "your-rg"
   ```

2. **Identify Integration Points**
   - Existing SIEM integrations
   - Current notification channels
   - Established incident response procedures
   - Existing custom rules and queries

3. **Plan Resource Naming**
   - Use "HSO-" prefix to identify new components
   - Maintain existing naming conventions where possible
   - Document new resource dependencies

### Deployment Configuration

Create a `terraform.tfvars` file with your existing environment details:

```hcl
# Existing Environment
existing_resource_group_name           = "rg-security-prod-aue"
existing_log_analytics_workspace_name = "law-security-prod-aue"
tenant_id                             = "00000000-0000-0000-0000-000000000000"

# HSO Connector Configuration
configure_entra_id_connector    = true
configure_dynamics365_connector = true  # Set based on your D365 usage

# Enhancement Configuration
enhance_ueba                  = true
enhance_entity_analytics      = true

# Additional Resources (optional)
create_additional_storage        = false  # Use existing storage if available
create_additional_key_vault      = true   # Recommended for HSO-specific secrets
create_additional_managed_identity = true # Recommended for HSO operations

# HSO-specific Resource Names (if creating additional resources)
storage_account_name      = "sthsosecurityprodaue001"
key_vault_name           = "kv-hso-security-prod-aue"
key_vault_admin_object_id = "00000000-0000-0000-0000-000000000000"
managed_identity_name     = "mi-hso-security-prod-aue"

# Existing Resources (if not creating new ones)
existing_managed_identity_id = "/subscriptions/.../mi-existing-security-identity"
existing_key_vault_id       = "/subscriptions/.../kv-existing-security-vault"

# Analytics Rules Configuration
enable_entra_id_rules    = true
enable_dynamics365_rules = true  # Set based on your D365 usage
enable_office365_rules  = true

# Enhanced UEBA Data Sources
ueba_data_sources = [
  "AuditLogs",
  "AzureActivity", 
  "SecurityEvent",
  "SigninLogs",
  "OfficeActivity",
  "ThreatIntelligenceIndicator",
  "SecurityIncident",
  "SecurityAlert"
]

# HSO Threat Intelligence
hso_threat_indicators_csv = <<EOF
indicator,type,description
suspicious-domain.example.com,domain,HSO identified malicious domain
192.168.100.100,ip,HSO identified suspicious IP
malware-hash-example,hash,HSO identified malware signature
EOF

# Custom Threat Indicators
hso_threat_indicators = [
  {
    displayName = "HSO Malicious Domain Pattern"
    description = "Domain pattern identified by HSO threat intelligence"
    pattern     = "[domain-name:value = 'malicious-domain.example.com']"
    patternType = "stix"
    confidence  = 85
    severity    = "High"
    killChainPhases = [
      {
        killChainName = "mitre-attack"
        phaseName     = "command-and-control"
      }
    ]
  }
]

# Tagging for HSO Resources
tags = {
  Environment   = "Production"
  Project      = "HSO-Sentinel-Extension"
  Owner        = "Security-Team"
  Compliance   = "SOCI-Essential8-ISM-ISO27001"
  Scenario     = "Existing-Instance"
  Integration  = "HSO-Extension"
}
```

### Step-by-Step Deployment

1. **Initialize Terraform**
   ```bash
   cd terraform/scenarios/existing-deployment
   terraform init
   ```

2. **Review Integration Plan**
   ```bash
   terraform plan -var-file="terraform.tfvars"
   ```

3. **Deploy HSO Extensions**
   ```bash
   terraform apply -var-file="terraform.tfvars"
   ```

4. **Verify Integration**
   ```bash
   # Check new analytics rules
   az sentinel alert-rule list --resource-group "your-rg" --workspace-name "your-workspace" --query "[?contains(displayName, 'HSO-')]"
   
   # Verify hunting queries
   az sentinel hunting-query list --resource-group "your-rg" --workspace-name "your-workspace" --query "[?contains(displayName, 'HSO-')]"
   ```

### Integration Validation

1. **Analytics Rules Integration**
   ```kql
   // Check HSO analytics rules are active
   SecurityAlert
   | where TimeGenerated > ago(1h)
   | where AlertName startswith "HSO-"
   | summarize count() by AlertName, Severity
   ```

2. **Data Connector Validation**
   ```kql
   // Verify new connector data
   AuditLogs
   | where TimeGenerated > ago(1h)
   | where OperationName contains "HSO"
   | take 10
   ```

3. **Hunting Query Testing**
   ```kql
   // Test HSO cross-platform correlation
   let timeRange = 24h;
   AuditLogs
   | where TimeGenerated > ago(timeRange)
   | where OperationName contains "Add member to role"
   | join kind=inner (
       CommonSecurityLog
       | where TimeGenerated > ago(timeRange)
       | where DeviceProduct == "Dynamics365"
   ) on $left.InitiatedBy.user.userPrincipalName == $right.SourceUserName
   | take 5
   ```

4. **Workbook Integration**
   - Verify "HSO Security Overview Dashboard" shows data
   - Check "HSO Compliance Dashboard" for compliance metrics
   - Test filtering and time range selection

### Conflict Resolution

When extending existing instances, potential conflicts may arise:

1. **Duplicate Analytics Rules**
   ```bash
   # Check for similar rules before deployment
   az sentinel alert-rule list --resource-group "your-rg" --workspace-name "your-workspace" --query "[?contains(displayName, 'Suspicious') || contains(displayName, 'Privilege')]"
   ```

2. **Overlapping Data Connectors**
   - HSO connectors use unique naming (e.g., "entra-id-hso-connector")
   - Monitor for duplicate data ingestion
   - Review connector configuration for conflicts

3. **Resource Naming Conflicts**
   - All HSO resources use "HSO-" prefix
   - Additional resources have unique suffixes
   - Managed identities have descriptive names

### Performance Considerations

1. **Query Performance Impact**
   ```kql
   // Monitor query performance
   Usage
   | where TimeGenerated > ago(24h)
   | where DataType == "SecurityAlert"
   | summarize AlertVolume = sum(Quantity) by bin(TimeGenerated, 1h)
   | render timechart
   ```

2. **Data Ingestion Monitoring**
   ```kql
   // Track data ingestion rates
   Heartbeat
   | where TimeGenerated > ago(24h)
   | summarize ComputerCount = dcount(Computer) by bin(TimeGenerated, 1h)
   | render timechart
   ```

3. **Cost Impact Assessment**
   - Monitor Log Analytics ingestion costs
   - Track analytics rule execution frequency
   - Review storage requirements for additional data

### Migration Strategy

For environments requiring gradual adoption:

1. **Phase 1: Core Analytics Rules**
   ```hcl
   enable_entra_id_rules = true
   enable_dynamics365_rules = false
   enable_office365_rules = false
   ```

2. **Phase 2: Enhanced Monitoring**
   ```hcl
   enhance_ueba = true
   enhance_entity_analytics = true
   configure_dynamics365_connector = true
   ```

3. **Phase 3: Full Integration**
   ```hcl
   enable_dynamics365_rules = true
   enable_office365_rules = true
   create_additional_storage = true
   ```

### Rollback Procedures

If rollback is required:

1. **Disable HSO Analytics Rules**
   ```bash
   # Disable HSO rules via CLI
   for rule in $(az sentinel alert-rule list --resource-group "your-rg" --workspace-name "your-workspace" --query "[?contains(displayName, 'HSO-')].name" -o tsv); do
     az sentinel alert-rule update --rule-id "$rule" --resource-group "your-rg" --workspace-name "your-workspace" --enabled false
   done
   ```

2. **Remove HSO Resources**
   ```bash
   terraform destroy -target="module.hso_extension" -var-file="terraform.tfvars"
   ```

3. **Clean Up Watchlists**
   ```bash
   az sentinel watchlist delete --resource-group "your-rg" --workspace-name "your-workspace" --watchlist-alias "hso-threat-indicators"
   ```

### Expected Integration Timeline

- **HSO Extension Deployment**: 10-15 minutes
- **Data Connector Configuration**: 5-10 minutes
- **Rule Activation and Testing**: 15-30 minutes
- **Full Integration Validation**: 1-2 hours

### Success Metrics

Track these metrics to validate successful integration:

1. **Alert Generation**
   - HSO rules generating appropriate alerts
   - No significant increase in false positives
   - Proper alert routing and escalation

2. **Data Quality**
   - All data sources feeding HSO analytics
   - No gaps in data ingestion
   - Proper data correlation across platforms

3. **Performance**
   - Query response times within acceptable limits
   - No degradation of existing functionality
   - Cost increases within expected parameters

4. **Compliance**
   - All compliance frameworks properly monitored
   - Audit trails complete and accessible
   - Reporting functions operational

This existing deployment scenario ensures seamless integration of HSO security capabilities with your current Microsoft Sentinel environment while maintaining operational continuity.