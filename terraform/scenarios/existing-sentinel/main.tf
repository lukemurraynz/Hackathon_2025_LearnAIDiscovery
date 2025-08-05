# Existing Microsoft Sentinel Instance Enhancement
# This scenario enhances an existing Microsoft Sentinel deployment

terraform {
  required_version = ">= 1.5.0"
  required_providers {
    azurerm = {
      source  = "hashicorp/azurerm"
      version = "~> 3.0"
    }
    azuread = {
      source  = "hashicorp/azuread"
      version = "~> 2.0"
    }
  }
}

# Local variables
locals {
  environment = var.environment
  
  common_tags = merge(var.tags, {
    Environment = local.environment
    ManagedBy   = "Terraform"
    Purpose     = "Security"
    Owner       = "HSO"
    Scenario    = "ExistingSentinel"
  })
}

# Data sources for existing resources
data "azurerm_resource_group" "existing" {
  name = var.existing_resource_group_name
}

data "azurerm_log_analytics_workspace" "existing" {
  name                = var.existing_workspace_name
  resource_group_name = var.existing_resource_group_name
}

# Enhance existing Sentinel with additional configurations
module "sentinel" {
  source = "../../modules/sentinel"

  resource_group_name           = data.azurerm_resource_group.existing.name
  location                     = data.azurerm_resource_group.existing.location
  log_analytics_workspace_name = data.azurerm_log_analytics_workspace.existing.name
  existing_workspace_id        = data.azurerm_log_analytics_workspace.existing.id
  enable_data_connectors       = var.enable_additional_connectors
  enable_ueba                  = var.enable_ueba
  tags                         = local.common_tags
}

# Deploy Analytics Rules
module "analytics_rules" {
  source = "../../modules/analytics-rules"

  workspace_id              = data.azurerm_log_analytics_workspace.existing.id
  resource_group_name       = data.azurerm_resource_group.existing.name
  enable_entra_id_rules     = var.enable_entra_id_rules
  enable_dynamics365_rules  = var.enable_dynamics365_rules
  enable_owasp_rules        = var.enable_owasp_rules
  tags                      = local.common_tags

  depends_on = [module.sentinel]
}

# Deploy RBAC enhancements
module "rbac" {
  source = "../../modules/rbac"

  resource_group_name     = data.azurerm_resource_group.existing.name
  workspace_id           = data.azurerm_log_analytics_workspace.existing.id
  sentinel_admins        = var.sentinel_admins
  sentinel_contributors  = var.sentinel_contributors
  sentinel_readers       = var.sentinel_readers
  security_operators     = var.security_operators
  tags                   = local.common_tags

  depends_on = [module.sentinel]
}

# Create additional storage account if needed for new automation
resource "azurerm_storage_account" "automation" {
  count = var.create_automation_storage ? 1 : 0

  name                     = "${replace(var.existing_resource_group_name, "-", "")}auto"
  resource_group_name      = data.azurerm_resource_group.existing.name
  location                 = data.azurerm_resource_group.existing.location
  account_tier             = "Standard"
  account_replication_type = "LRS"
  
  min_tls_version = "TLS1_2"
  
  blob_properties {
    versioning_enabled = true
    
    delete_retention_policy {
      days = 30
    }
  }

  tags = local.common_tags
}

# Key Vault for enhanced secrets management
resource "azurerm_key_vault" "automation" {
  count = var.create_automation_keyvault ? 1 : 0

  name                = "${var.existing_resource_group_name}-auto-kv"
  location            = data.azurerm_resource_group.existing.location
  resource_group_name = data.azurerm_resource_group.existing.name
  tenant_id           = data.azurerm_client_config.current.tenant_id
  sku_name            = "standard"

  soft_delete_retention_days = 90
  purge_protection_enabled   = true

  access_policy {
    tenant_id = data.azurerm_client_config.current.tenant_id
    object_id = data.azurerm_client_config.current.object_id

    secret_permissions = [
      "Get", "List", "Set", "Delete", "Purge", "Recover"
    ]
  }

  tags = local.common_tags
}

# Data sources
data "azurerm_client_config" "current" {}