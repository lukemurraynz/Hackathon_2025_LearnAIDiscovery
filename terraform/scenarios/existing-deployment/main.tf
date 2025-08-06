# Existing Deployment - Main Configuration

terraform {
  required_version = ">= 1.5.0"
  required_providers {
    azurerm = {
      source  = "hashicorp/azurerm"
      version = "~> 3.80"
    }
    azapi = {
      source  = "Azure/azapi"
      version = "~> 1.10"
    }
  }
  
  # Optional: Configure remote state storage
  # backend "azurerm" {
  #   resource_group_name  = "rg-terraform-state"
  #   storage_account_name = "sttfstatehso001"
  #   container_name       = "tfstate"
  #   key                  = "sentinel-hso-existing.tfstate"
  # }
}

provider "azurerm" {
  features {
    key_vault {
      purge_soft_delete_on_destroy    = true
      recover_soft_deleted_key_vaults = true
    }
  }
}

provider "azapi" {}

# Extend existing Microsoft Sentinel instance with HSO capabilities
module "sentinel_existing" {
  source = "../../modules/sentinel-existing"

  # Existing Environment Configuration
  existing_resource_group_name           = var.existing_resource_group_name
  existing_log_analytics_workspace_name = var.existing_log_analytics_workspace_name
  tenant_id                             = var.tenant_id

  # HSO Data Connector Configuration
  configure_entra_id_connector    = var.configure_entra_id_connector
  configure_dynamics365_connector = var.configure_dynamics365_connector

  # Enhancement Configuration
  enhance_ueba             = var.enhance_ueba
  enhance_entity_analytics = var.enhance_entity_analytics
  ueba_data_sources       = var.ueba_data_sources

  # Optional Additional Resources
  create_additional_storage          = var.create_additional_storage
  create_additional_key_vault        = var.create_additional_key_vault
  create_additional_managed_identity = var.create_additional_managed_identity

  # Resource Configuration (if creating new resources)
  storage_account_name      = var.storage_account_name
  key_vault_name           = var.key_vault_name
  key_vault_admin_object_id = var.key_vault_admin_object_id
  managed_identity_name     = var.managed_identity_name

  # Existing Resource References (if not creating new resources)
  existing_managed_identity_id = var.existing_managed_identity_id
  existing_key_vault_id       = var.existing_key_vault_id

  # HSO Analytics Rules Configuration
  enable_entra_id_rules    = var.enable_entra_id_rules
  enable_dynamics365_rules = var.enable_dynamics365_rules
  enable_office365_rules  = var.enable_office365_rules

  # HSO Threat Intelligence
  hso_threat_indicators_csv = var.hso_threat_indicators_csv
  hso_threat_indicators     = var.hso_threat_indicators

  # Tagging
  tags = var.tags
}

# Output integration summary
output "integration_summary" {
  description = "Summary of HSO integration with existing Sentinel"
  value = {
    scenario                    = "Existing Microsoft Sentinel Extension"
    existing_resource_group     = module.sentinel_existing.existing_resource_group_name
    existing_log_analytics      = module.sentinel_existing.existing_log_analytics_workspace_name
    existing_sentinel_workspace = module.sentinel_existing.existing_sentinel_workspace_id
    hso_enhancements = {
      entra_id_connector         = var.configure_entra_id_connector
      dynamics365_connector      = var.configure_dynamics365_connector
      enhanced_ueba             = var.enhance_ueba
      enhanced_entity_analytics = var.enhance_entity_analytics
      additional_storage        = var.create_additional_storage
      additional_key_vault      = var.create_additional_key_vault
      additional_managed_identity = var.create_additional_managed_identity
    }
    hso_components = {
      analytics_rules           = "Enhanced with HSO-specific detection rules"
      hunting_queries          = "Added advanced threat hunting capabilities"
      workbooks               = "Deployed HSO security and compliance dashboards"
      playbooks               = "Configured automated response workflows"
      threat_intelligence     = "Integrated HSO threat indicators and watchlists"
    }
  }
}

output "hso_specific_resources" {
  description = "HSO-specific resources created"
  value = {
    additional_storage_account  = module.sentinel_existing.additional_storage_account_name
    additional_key_vault       = module.sentinel_existing.additional_key_vault_name
    additional_managed_identity = module.sentinel_existing.additional_managed_identity_name
    hso_data_connectors        = module.sentinel_existing.hso_data_connectors
    hso_watchlist             = module.sentinel_existing.hso_watchlist_id
    threat_indicators_count    = module.sentinel_existing.hso_threat_indicators_count
  }
}

output "integration_guidance" {
  description = "Post-integration guidance and recommendations"
  value = module.sentinel_existing.integration_guidance
}

output "validation_queries" {
  description = "Queries to validate HSO integration"
  value = {
    hso_analytics_rules = "SecurityAlert | where AlertName startswith 'HSO-' | summarize count() by AlertName"
    hso_hunting_queries = "SecurityIncident | where Title contains 'HSO' | project TimeGenerated, Title, Severity"
    hso_data_connectors = "AuditLogs | where OperationName contains 'HSO' | take 10"
    hso_threat_intelligence = "_GetWatchlist('hso-threat-indicators') | take 10"
    cross_platform_correlation = <<-EOT
      let timeRange = 24h;
      AuditLogs
      | where TimeGenerated > ago(timeRange)
      | where OperationName contains "Add member to role"
      | join kind=inner (
          CommonSecurityLog
          | where TimeGenerated > ago(timeRange)
          | where DeviceProduct == "Dynamics365"
      ) on $left.InitiatedBy.user.userPrincipalName == $right.SourceUserName
      | project TimeGenerated, UserPrincipalName, OperationName, Activity
    EOT
  }
}

# Cost monitoring for HSO extension
resource "azurerm_consumption_budget_resource_group" "hso_extension_budget" {
  count = var.enable_cost_monitoring ? 1 : 0
  
  name              = "budget-hso-extension-monthly"
  resource_group_id = module.sentinel_existing.existing_resource_group_id

  amount     = var.monthly_budget_amount
  time_grain = "Monthly"

  time_period {
    start_date = formatdate("YYYY-MM-01'T'00:00:00Z", timestamp())
    end_date   = timeadd(formatdate("YYYY-MM-01'T'00:00:00Z", timestamp()), "8760h")
  }

  filter {
    dimension {
      name = "ResourceGroupName"
      values = [
        module.sentinel_existing.existing_resource_group_name,
      ]
    }
    
    tag {
      name = "Project"
      values = ["HSO-Sentinel-Extension"]
    }
  }

  notification {
    enabled   = true
    threshold = 75
    operator  = "GreaterThan"

    contact_emails = var.budget_notification_emails
  }

  notification {
    enabled   = true
    threshold = 90
    operator  = "GreaterThan"

    contact_emails = var.budget_notification_emails
  }
}

# Monitor HSO extension performance
resource "azapi_resource" "hso_performance_monitoring" {
  type      = "Microsoft.SecurityInsights/alertRules@2023-02-01"
  name      = "HSO-PerformanceMonitoring"
  parent_id = module.sentinel_existing.existing_sentinel_workspace_id

  body = jsonencode({
    kind = "Scheduled"
    properties = {
      displayName = "HSO Extension Performance Monitoring"
      description = "Monitors performance and health of HSO extension components"
      severity = "Low"
      enabled = true
      query = <<-EOT
        // Monitor HSO analytics rule performance
        SecurityAlert
        | where TimeGenerated > ago(1h)
        | where AlertName startswith "HSO-"
        | summarize 
            AlertCount = count(),
            UniqueRules = dcount(AlertName),
            AvgProcessingTime = avg(ProcessingEndTime - TimeGenerated)
            by bin(TimeGenerated, 15m)
        | extend PerformanceStatus = case(
            AvgProcessingTime > 5, "Degraded",
            AvgProcessingTime > 2, "Warning", 
            "Normal"
        )
        | where PerformanceStatus != "Normal"
        | project TimeGenerated, AlertCount, UniqueRules, AvgProcessingTime, PerformanceStatus
      EOT
      queryFrequency = "PT1H"
      queryPeriod = "PT1H"
      triggerOperator = "GreaterThan"
      triggerThreshold = 0
      suppressionDuration = "PT4H"
      suppressionEnabled = true
      tactics = []
      incidentConfiguration = {
        createIncident = false
        groupingConfiguration = {
          enabled = false
        }
      }
    }
  })
}

# HSO integration health check
resource "azapi_resource" "hso_health_check" {
  type      = "Microsoft.SecurityInsights/alertRules@2023-02-01"
  name      = "HSO-HealthCheck"
  parent_id = module.sentinel_existing.existing_sentinel_workspace_id

  body = jsonencode({
    kind = "Scheduled"
    properties = {
      displayName = "HSO Integration Health Check"
      description = "Validates HSO components are functioning correctly"
      severity = "Medium"
      enabled = true
      query = <<-EOT
        // Check HSO data connector health
        let HSORules = dynamic(["HSO-EntraID-SuspiciousSignIn", "HSO-Dynamics365-DataExfiltration", "HSO-CrossPlatform-IntegrationHunt"]);
        SecurityAlert
        | where TimeGenerated > ago(4h)
        | where AlertName has_any (HSORules)
        | summarize LastAlert = max(TimeGenerated) by AlertName
        | extend MinutesAgo = datetime_diff('minute', now(), LastAlert)
        | extend HealthStatus = case(
            MinutesAgo > 240, "Critical - No alerts in 4 hours",
            MinutesAgo > 120, "Warning - No alerts in 2 hours",
            "Healthy"
        )
        | where HealthStatus != "Healthy"
        | project AlertName, LastAlert, MinutesAgo, HealthStatus
      EOT
      queryFrequency = "PT4H"
      queryPeriod = "PT4H"
      triggerOperator = "GreaterThan"
      triggerThreshold = 0
      suppressionDuration = "PT8H"
      suppressionEnabled = true
      incidentConfiguration = {
        createIncident = true
        groupingConfiguration = {
          enabled = true
          reopenClosedIncident = false
          lookbackDuration = "PT8H"
          matchingMethod = "Selected"
          groupByAlertDetails = ["AlertName"]
        }
      }
    }
  })
}