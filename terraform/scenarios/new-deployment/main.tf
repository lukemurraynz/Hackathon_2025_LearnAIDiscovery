# New Deployment - Main Configuration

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
  #   key                  = "sentinel-hso-new.tfstate"
  # }
}

provider "azurerm" {
  features {
    key_vault {
      purge_soft_delete_on_destroy    = true
      recover_soft_deleted_key_vaults = true
    }
    log_analytics_workspace {
      permanently_delete_on_destroy = true
    }
  }
}

provider "azapi" {}

# Deploy new Microsoft Sentinel instance
module "sentinel_new" {
  source = "../../modules/sentinel-new"

  # Basic Configuration
  resource_group_name = var.resource_group_name
  location           = var.location
  tenant_id         = var.tenant_id
  subscription_id   = var.subscription_id

  # Log Analytics Configuration
  log_analytics_workspace_name = var.log_analytics_workspace_name
  log_analytics_sku           = var.log_analytics_sku
  log_retention_days          = var.log_retention_days
  daily_quota_gb             = var.daily_quota_gb

  # Storage and Security
  storage_account_name      = var.storage_account_name
  key_vault_name           = var.key_vault_name
  key_vault_admin_object_id = var.key_vault_admin_object_id

  # Automation and Monitoring
  automation_account_name  = var.automation_account_name
  managed_identity_name    = var.managed_identity_name
  application_insights_name = var.application_insights_name

  # Data Connectors
  enable_office365_exchange    = var.enable_office365_exchange
  enable_office365_sharepoint  = var.enable_office365_sharepoint
  enable_office365_teams       = var.enable_office365_teams
  enable_dynamics365_connector = var.enable_dynamics365_connector

  # Analytics Rules
  enable_entra_id_rules    = var.enable_entra_id_rules
  enable_dynamics365_rules = var.enable_dynamics365_rules
  enable_office365_rules  = var.enable_office365_rules

  # UEBA Configuration
  ueba_data_sources = var.ueba_data_sources

  # Tagging
  tags = var.tags
}

# Output important information
output "deployment_summary" {
  description = "Summary of the new Sentinel deployment"
  value = {
    scenario = "New Microsoft Sentinel Instance"
    resource_group = module.sentinel_new.resource_group_name
    log_analytics_workspace = module.sentinel_new.log_analytics_workspace_name
    sentinel_workspace = module.sentinel_new.sentinel_workspace_id
    managed_identity = module.sentinel_new.managed_identity_name
    key_vault = module.sentinel_new.key_vault_name
    storage_account = module.sentinel_new.storage_account_name
    deployment_region = var.location
    data_connectors = module.sentinel_new.data_connectors
    compliance_frameworks = [
      "SOCI", "Essential 8", "ASD ISM", "ISO27001"
    ]
  }
}

output "next_steps" {
  description = "Post-deployment configuration steps"
  value = [
    "1. Verify data connector configuration and data ingestion",
    "2. Review and tune analytics rules for your environment", 
    "3. Configure notification endpoints for incident response",
    "4. Set up regular access reviews and privilege management",
    "5. Train security operations team on new capabilities",
    "6. Validate compliance dashboard functionality",
    "7. Test incident response playbooks",
    "8. Schedule regular security posture reviews"
  ]
}

output "important_endpoints" {
  description = "Important service endpoints for operations"
  value = {
    sentinel_portal = "https://portal.azure.com/#view/Microsoft_Azure_Security_Insights/MainMenuBlade/~/0/id/${module.sentinel_new.log_analytics_workspace_id}"
    key_vault_uri = module.sentinel_new.key_vault_uri
    log_analytics_workspace_id = module.sentinel_new.log_analytics_workspace_customer_id
    application_insights_connection_string = "See Key Vault for secure storage"
  }
  sensitive = false
}

output "compliance_queries" {
  description = "Key compliance validation queries"
  value = {
    soci_incident_monitoring = "SecurityIncident | where TimeGenerated > ago(7d) | summarize count() by Severity"
    essential8_app_control = "SecurityEvent | where EventID in (865, 866, 867, 868) | summarize count() by Computer"
    ism_access_control = "AuditLogs | where OperationName contains 'role' | summarize count() by Result"
    iso27001_security_events = "SecurityAlert | where TimeGenerated > ago(24h) | summarize count() by AlertSeverity"
  }
}

# Cost management and monitoring
resource "azurerm_consumption_budget_resource_group" "sentinel_budget" {
  name              = "budget-sentinel-hso-monthly"
  resource_group_id = module.sentinel_new.resource_group_id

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
        module.sentinel_new.resource_group_name,
      ]
    }
  }

  notification {
    enabled   = true
    threshold = 80
    operator  = "GreaterThan"

    contact_emails = var.budget_notification_emails
  }

  notification {
    enabled   = true
    threshold = 90
    operator  = "GreaterThan"

    contact_emails = var.budget_notification_emails
  }

  notification {
    enabled   = true
    threshold = 100
    operator  = "GreaterThan"

    contact_emails = var.budget_notification_emails
  }
}

# Diagnostic settings for monitoring deployment health
resource "azurerm_monitor_diagnostic_setting" "sentinel_diagnostics" {
  name                       = "diag-sentinel-hso-monitoring"
  target_resource_id         = module.sentinel_new.log_analytics_workspace_id
  log_analytics_workspace_id = module.sentinel_new.log_analytics_workspace_id

  enabled_log {
    category = "Audit"
  }

  metric {
    category = "AllMetrics"
    enabled  = true

    retention_policy {
      enabled = true
      days    = 30
    }
  }
}