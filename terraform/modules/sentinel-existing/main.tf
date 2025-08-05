# Existing Microsoft Sentinel Instance Module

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

# Data source for existing resource group
data "azurerm_resource_group" "existing" {
  name = var.existing_resource_group_name
}

# Data source for existing Log Analytics workspace
data "azurerm_log_analytics_workspace" "existing" {
  name                = var.existing_log_analytics_workspace_name
  resource_group_name = var.existing_resource_group_name
}

# Data source for existing Sentinel workspace
data "azapi_resource" "existing_sentinel" {
  type      = "Microsoft.SecurityInsights/workspaces@2023-02-01"
  name      = "default"
  parent_id = data.azurerm_log_analytics_workspace.existing.id
}

# Additional Data Connectors (if not already configured)
resource "azapi_resource" "entra_id_connector" {
  count     = var.configure_entra_id_connector ? 1 : 0
  type      = "Microsoft.SecurityInsights/dataConnectors@2023-02-01"
  name      = "entra-id-hso-connector"
  parent_id = data.azapi_resource.existing_sentinel.id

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

resource "azapi_resource" "dynamics365_connector" {
  count     = var.configure_dynamics365_connector ? 1 : 0
  type      = "Microsoft.SecurityInsights/dataConnectors@2023-02-01"
  name      = "dynamics365-hso-connector"
  parent_id = data.azapi_resource.existing_sentinel.id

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

# Enhanced UEBA Configuration
resource "azapi_resource" "ueba_enhancement" {
  count     = var.enhance_ueba ? 1 : 0
  type      = "Microsoft.SecurityInsights/settings@2023-02-01"
  name      = "Ueba"
  parent_id = data.azapi_resource.existing_sentinel.id

  body = jsonencode({
    kind = "Ueba"
    properties = {
      dataSources = var.ueba_data_sources
    }
  })
}

# Enhanced Entity Analytics
resource "azapi_resource" "entity_analytics_enhancement" {
  count     = var.enhance_entity_analytics ? 1 : 0
  type      = "Microsoft.SecurityInsights/settings@2023-02-01"
  name      = "EntityAnalytics"
  parent_id = data.azapi_resource.existing_sentinel.id

  body = jsonencode({
    kind = "EntityAnalytics"
    properties = {
      entityProviders = [
        "AzureActiveDirectory",
        "MicrosoftDefenderForIdentity",
        "MicrosoftCloudAppSecurity"
      ]
    }
  })
}

# Additional Storage Account for HSO-specific data (if needed)
resource "azurerm_storage_account" "hso_sentinel" {
  count                    = var.create_additional_storage ? 1 : 0
  name                     = var.storage_account_name
  resource_group_name      = data.azurerm_resource_group.existing.name
  location                 = data.azurerm_resource_group.existing.location
  account_tier             = "Standard"
  account_replication_type = "LRS"
  min_tls_version          = "TLS1_2"

  blob_properties {
    delete_retention_policy {
      days = 30
    }
    versioning_enabled = true
  }

  tags = merge(var.tags, {
    Purpose = "HSO Sentinel Extension"
    Scenario = "Existing Instance"
  })
}

# Additional Key Vault for HSO-specific secrets (if needed)
resource "azurerm_key_vault" "hso_sentinel" {
  count               = var.create_additional_key_vault ? 1 : 0
  name                = var.key_vault_name
  location            = data.azurerm_resource_group.existing.location
  resource_group_name = data.azurerm_resource_group.existing.name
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

  tags = merge(var.tags, {
    Purpose = "HSO Sentinel Extension"
    Scenario = "Existing Instance"
  })
}

# Additional Managed Identity for HSO-specific operations
resource "azurerm_user_assigned_identity" "hso_sentinel" {
  count               = var.create_additional_managed_identity ? 1 : 0
  name                = var.managed_identity_name
  resource_group_name = data.azurerm_resource_group.existing.name
  location            = data.azurerm_resource_group.existing.location

  tags = merge(var.tags, {
    Purpose = "HSO Sentinel Extension"
    Scenario = "Existing Instance"
  })
}

# Role Assignments for additional Managed Identity
resource "azurerm_role_assignment" "hso_sentinel_contributor" {
  count                = var.create_additional_managed_identity ? 1 : 0
  scope                = data.azurerm_resource_group.existing.id
  role_definition_name = "Microsoft Sentinel Contributor"
  principal_id         = azurerm_user_assigned_identity.hso_sentinel[0].principal_id
}

resource "azurerm_role_assignment" "hso_logic_app_contributor" {
  count                = var.create_additional_managed_identity ? 1 : 0
  scope                = data.azurerm_resource_group.existing.id
  role_definition_name = "Logic App Contributor"
  principal_id         = azurerm_user_assigned_identity.hso_sentinel[0].principal_id
}

# HSO-specific Analytics Rules
module "analytics_rules" {
  source = "../shared/analytics-rules"
  
  sentinel_workspace_id = data.azapi_resource.existing_sentinel.id
  log_analytics_workspace_name = data.azurerm_log_analytics_workspace.existing.name
  resource_group_name = data.azurerm_resource_group.existing.name
  
  enable_entra_id_rules = var.enable_entra_id_rules
  enable_dynamics365_rules = var.enable_dynamics365_rules
  enable_office365_rules = var.enable_office365_rules
  
  # HSO-specific rule naming prefix
  rule_name_prefix = "HSO-"
}

# HSO-specific Hunting Queries
module "hunting_queries" {
  source = "../shared/hunting-queries"
  
  sentinel_workspace_id = data.azapi_resource.existing_sentinel.id
  log_analytics_workspace_name = data.azurerm_log_analytics_workspace.existing.name
  resource_group_name = data.azurerm_resource_group.existing.name
  
  # HSO-specific query naming prefix
  query_name_prefix = "HSO-"
}

# HSO-specific Workbooks
module "workbooks" {
  source = "../shared/workbooks"
  
  sentinel_workspace_id = data.azapi_resource.existing_sentinel.id
  log_analytics_workspace_id = data.azurerm_log_analytics_workspace.existing.id
  resource_group_name = data.azurerm_resource_group.existing.name
  location = data.azurerm_resource_group.existing.location
  
  # HSO-specific workbook naming prefix
  workbook_name_prefix = "HSO-"
}

# HSO-specific Playbooks
module "playbooks" {
  source = "../shared/playbooks"
  
  resource_group_name = data.azurerm_resource_group.existing.name
  location = data.azurerm_resource_group.existing.location
  log_analytics_workspace_id = data.azurerm_log_analytics_workspace.existing.id
  managed_identity_id = var.create_additional_managed_identity ? azurerm_user_assigned_identity.hso_sentinel[0].id : var.existing_managed_identity_id
  key_vault_id = var.create_additional_key_vault ? azurerm_key_vault.hso_sentinel[0].id : var.existing_key_vault_id
  
  # HSO-specific playbook naming prefix
  playbook_name_prefix = "HSO-"
}

# Watchlist for HSO-specific indicators
resource "azapi_resource" "hso_watchlist" {
  type      = "Microsoft.SecurityInsights/watchlists@2023-02-01"
  name      = "hso-threat-indicators"
  parent_id = data.azapi_resource.existing_sentinel.id

  body = jsonencode({
    properties = {
      displayName = "HSO Threat Indicators"
      description = "Custom threat indicators for HSO security offering"
      provider = "HSO Security Team"
      source = "HSO Threat Intelligence"
      itemsSearchKey = "indicator"
      contentType = "text/csv"
      numberOfLinesToSkip = 1
      rawContent = base64encode(var.hso_threat_indicators_csv)
      labels = [
        "HSO",
        "ThreatIntelligence",
        "EntraID",
        "Dynamics365"
      ]
    }
  })
}

# Custom Threat Intelligence Indicator
resource "azapi_resource" "hso_threat_intelligence" {
  count     = length(var.hso_threat_indicators)
  type      = "Microsoft.SecurityInsights/threatIntelligence/indicators@2023-02-01"
  name      = "hso-indicator-${count.index}"
  parent_id = data.azapi_resource.existing_sentinel.id

  body = jsonencode({
    properties = merge(var.hso_threat_indicators[count.index], {
      source = "HSO Security Team"
      threatIntelligenceTags = [
        "HSO",
        "Custom",
        "EntraID",
        "Dynamics365"
      ]
    })
  })
}