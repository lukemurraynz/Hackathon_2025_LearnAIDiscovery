# New Microsoft Sentinel Instance Module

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
}

# Resource Group for Sentinel Resources
resource "azurerm_resource_group" "sentinel" {
  name     = var.resource_group_name
  location = var.location

  tags = merge(var.tags, {
    Purpose = "Microsoft Sentinel HSO"
    Scenario = "New Instance"
  })
}

# Log Analytics Workspace
resource "azurerm_log_analytics_workspace" "sentinel" {
  name                = var.log_analytics_workspace_name
  location            = azurerm_resource_group.sentinel.location
  resource_group_name = azurerm_resource_group.sentinel.name
  sku                 = var.log_analytics_sku
  retention_in_days   = var.log_retention_days
  daily_quota_gb      = var.daily_quota_gb

  tags = var.tags
}

# Microsoft Sentinel Workspace
resource "azapi_resource" "sentinel" {
  type      = "Microsoft.SecurityInsights/workspaces@2023-02-01"
  name      = "default"
  parent_id = azurerm_log_analytics_workspace.sentinel.id

  body = jsonencode({
    properties = {}
  })

  depends_on = [azurerm_log_analytics_workspace.sentinel]
}

# Data Connectors
resource "azapi_resource" "entra_id_connector" {
  type      = "Microsoft.SecurityInsights/dataConnectors@2023-02-01"
  name      = "entra-id-connector"
  parent_id = azapi_resource.sentinel.id

  body = jsonencode({
    kind = "AzureActiveDirectory"
    properties = {
      tenantId = var.tenant_id
      dataTypes = {
        alerts = {
          state = "Enabled"
        }
      }
    }
  })
}

resource "azapi_resource" "azure_activity_connector" {
  type      = "Microsoft.SecurityInsights/dataConnectors@2023-02-01"
  name      = "azure-activity-connector"
  parent_id = azapi_resource.sentinel.id

  body = jsonencode({
    kind = "AzureActivity"
    properties = {
      subscriptionId = var.subscription_id
      dataTypes = {
        logs = {
          state = "Enabled"
        }
      }
    }
  })
}

resource "azapi_resource" "office365_connector" {
  type      = "Microsoft.SecurityInsights/dataConnectors@2023-02-01"
  name      = "office365-connector"
  parent_id = azapi_resource.sentinel.id

  body = jsonencode({
    kind = "Office365"
    properties = {
      tenantId = var.tenant_id
      dataTypes = {
        exchange = {
          state = var.enable_office365_exchange ? "Enabled" : "Disabled"
        }
        sharePoint = {
          state = var.enable_office365_sharepoint ? "Enabled" : "Disabled"
        }
        teams = {
          state = var.enable_office365_teams ? "Enabled" : "Disabled"
        }
      }
    }
  })
}

# Dynamics 365 Custom Connector (if applicable)
resource "azapi_resource" "dynamics365_connector" {
  count     = var.enable_dynamics365_connector ? 1 : 0
  type      = "Microsoft.SecurityInsights/dataConnectors@2023-02-01"
  name      = "dynamics365-connector"
  parent_id = azapi_resource.sentinel.id

  body = jsonencode({
    kind = "Dynamics365"
    properties = {
      tenantId = var.tenant_id
      dataTypes = {
        dynamics365CdsActivities = {
          state = "Enabled"
        }
      }
    }
  })
}

# User and Entity Behavior Analytics (UEBA)
resource "azapi_resource" "ueba" {
  type      = "Microsoft.SecurityInsights/settings@2023-02-01"
  name      = "Ueba"
  parent_id = azapi_resource.sentinel.id

  body = jsonencode({
    kind = "Ueba"
    properties = {
      dataSources = var.ueba_data_sources
    }
  })
}

# Entity Analytics
resource "azapi_resource" "entity_analytics" {
  type      = "Microsoft.SecurityInsights/settings@2023-02-01"
  name      = "EntityAnalytics"
  parent_id = azapi_resource.sentinel.id

  body = jsonencode({
    kind = "EntityAnalytics"
    properties = {
      entityProviders = [
        "AzureActiveDirectory"
      ]
    }
  })
}

# Threat Intelligence Settings
resource "azapi_resource" "threat_intelligence" {
  type      = "Microsoft.SecurityInsights/threatIntelligence/indicators@2023-02-01"
  name      = "default"
  parent_id = azapi_resource.sentinel.id

  body = jsonencode({
    properties = {
      source = "Microsoft"
      displayName = "HSO Threat Intelligence"
      description = "Threat intelligence for HSO security offering"
      threatIntelligenceTags = [
        "HSO",
        "EntraID",
        "Dynamics365"
      ]
    }
  })
}

# Storage Account for Playbook Data
resource "azurerm_storage_account" "sentinel" {
  name                     = var.storage_account_name
  resource_group_name      = azurerm_resource_group.sentinel.name
  location                 = azurerm_resource_group.sentinel.location
  account_tier             = "Standard"
  account_replication_type = "LRS"
  min_tls_version          = "TLS1_2"

  blob_properties {
    delete_retention_policy {
      days = 30
    }
    versioning_enabled = true
  }

  tags = var.tags
}

# Key Vault for Secrets
resource "azurerm_key_vault" "sentinel" {
  name                = var.key_vault_name
  location            = azurerm_resource_group.sentinel.location
  resource_group_name = azurerm_resource_group.sentinel.name
  tenant_id           = var.tenant_id
  sku_name            = "standard"

  access_policy {
    tenant_id = var.tenant_id
    object_id = var.key_vault_admin_object_id

    key_permissions = [
      "Get", "List", "Update", "Create", "Import", "Delete", "Recover", "Backup", "Restore"
    ]

    secret_permissions = [
      "Get", "List", "Set", "Delete", "Recover", "Backup", "Restore"
    ]

    certificate_permissions = [
      "Get", "List", "Update", "Create", "Import", "Delete", "Recover", "Backup", "Restore"
    ]
  }

  tags = var.tags
}

# Automation Account for Playbooks
resource "azurerm_automation_account" "sentinel" {
  name                = var.automation_account_name
  location            = azurerm_resource_group.sentinel.location
  resource_group_name = azurerm_resource_group.sentinel.name
  sku_name           = "Basic"

  tags = var.tags
}

# Managed Identity for Sentinel
resource "azurerm_user_assigned_identity" "sentinel" {
  name                = var.managed_identity_name
  resource_group_name = azurerm_resource_group.sentinel.name
  location            = azurerm_resource_group.sentinel.location

  tags = var.tags
}

# Role Assignments for Managed Identity
resource "azurerm_role_assignment" "sentinel_contributor" {
  scope                = azurerm_resource_group.sentinel.id
  role_definition_name = "Microsoft Sentinel Contributor"
  principal_id         = azurerm_user_assigned_identity.sentinel.principal_id
}

resource "azurerm_role_assignment" "logic_app_contributor" {
  scope                = azurerm_resource_group.sentinel.id
  role_definition_name = "Logic App Contributor"
  principal_id         = azurerm_user_assigned_identity.sentinel.principal_id
}

# Application Insights for Monitoring
resource "azurerm_application_insights" "sentinel" {
  name                = var.application_insights_name
  location            = azurerm_resource_group.sentinel.location
  resource_group_name = azurerm_resource_group.sentinel.name
  workspace_id        = azurerm_log_analytics_workspace.sentinel.id
  application_type    = "web"

  tags = var.tags
}

# Import Analytics Rules Module
module "analytics_rules" {
  source = "../shared/analytics-rules"
  
  sentinel_workspace_id = azapi_resource.sentinel.id
  log_analytics_workspace_name = azurerm_log_analytics_workspace.sentinel.name
  resource_group_name = azurerm_resource_group.sentinel.name
  
  enable_entra_id_rules = var.enable_entra_id_rules
  enable_dynamics365_rules = var.enable_dynamics365_rules
  enable_office365_rules = var.enable_office365_rules
}

# Import Hunting Queries Module
module "hunting_queries" {
  source = "../shared/hunting-queries"
  
  sentinel_workspace_id = azapi_resource.sentinel.id
  log_analytics_workspace_name = azurerm_log_analytics_workspace.sentinel.name
  resource_group_name = azurerm_resource_group.sentinel.name
}

# Import Workbooks Module
module "workbooks" {
  source = "../shared/workbooks"
  
  sentinel_workspace_id = azapi_resource.sentinel.id
  log_analytics_workspace_id = azurerm_log_analytics_workspace.sentinel.id
  resource_group_name = azurerm_resource_group.sentinel.name
  location = azurerm_resource_group.sentinel.location
}

# Import Playbooks Module
module "playbooks" {
  source = "../shared/playbooks"
  
  resource_group_name = azurerm_resource_group.sentinel.name
  location = azurerm_resource_group.sentinel.location
  log_analytics_workspace_id = azurerm_log_analytics_workspace.sentinel.id
  managed_identity_id = azurerm_user_assigned_identity.sentinel.id
  key_vault_id = azurerm_key_vault.sentinel.id
}