# New Microsoft Sentinel Instance Deployment
# This scenario creates a complete new Microsoft Sentinel environment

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
  location    = var.location
  
  common_tags = merge(var.tags, {
    Environment = local.environment
    ManagedBy   = "Terraform"
    Purpose     = "Security"
    Owner       = "HSO"
    Scenario    = "NewSentinel"
  })
}

# Resource Group
resource "azurerm_resource_group" "sentinel" {
  name     = var.resource_group_name
  location = local.location
  tags     = local.common_tags
}

# Deploy Microsoft Sentinel
module "sentinel" {
  source = "../../modules/sentinel"

  resource_group_name           = azurerm_resource_group.sentinel.name
  location                     = local.location
  log_analytics_workspace_name = var.log_analytics_workspace_name
  workspace_sku               = var.workspace_sku
  retention_in_days           = var.retention_in_days
  enable_data_connectors      = var.enable_data_connectors
  enable_ueba                 = var.enable_ueba
  tags                        = local.common_tags

  depends_on = [azurerm_resource_group.sentinel]
}

# Deploy Analytics Rules
module "analytics_rules" {
  source = "../../modules/analytics-rules"

  workspace_id              = module.sentinel.workspace_id
  resource_group_name       = azurerm_resource_group.sentinel.name
  enable_entra_id_rules     = var.enable_entra_id_rules
  enable_dynamics365_rules  = var.enable_dynamics365_rules
  enable_owasp_rules        = var.enable_owasp_rules
  tags                      = local.common_tags

  depends_on = [module.sentinel]
}

# Deploy RBAC
module "rbac" {
  source = "../../modules/rbac"

  resource_group_name     = azurerm_resource_group.sentinel.name
  workspace_id           = module.sentinel.workspace_id
  sentinel_admins        = var.sentinel_admins
  sentinel_contributors  = var.sentinel_contributors
  sentinel_readers       = var.sentinel_readers
  security_operators     = var.security_operators
  tags                   = local.common_tags

  depends_on = [module.sentinel]
}

# Storage Account for playbooks and automation
resource "azurerm_storage_account" "sentinel" {
  name                     = "${replace(var.resource_group_name, "-", "")}sa"
  resource_group_name      = azurerm_resource_group.sentinel.name
  location                 = local.location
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

# Key Vault for secrets management
resource "azurerm_key_vault" "sentinel" {
  name                = "${var.resource_group_name}-kv"
  location            = local.location
  resource_group_name = azurerm_resource_group.sentinel.name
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