# Data sources
data "azurerm_client_config" "current" {}

data "azurerm_resource_group" "main" {
  name = var.resource_group_name
}

# Log Analytics Workspace (create new if existing_workspace_id is not provided)
resource "azurerm_log_analytics_workspace" "sentinel" {
  count = var.existing_workspace_id == null ? 1 : 0

  name                = var.log_analytics_workspace_name
  location            = var.location
  resource_group_name = var.resource_group_name
  sku                = var.workspace_sku
  retention_in_days   = var.retention_in_days

  tags = var.tags
}

# Use existing workspace if provided
data "azurerm_log_analytics_workspace" "existing" {
  count = var.existing_workspace_id != null ? 1 : 0
  
  name                = split("/", var.existing_workspace_id)[8]
  resource_group_name = split("/", var.existing_workspace_id)[4]
}

locals {
  workspace_id = var.existing_workspace_id != null ? data.azurerm_log_analytics_workspace.existing[0].id : azurerm_log_analytics_workspace.sentinel[0].id
  workspace_name = var.existing_workspace_id != null ? data.azurerm_log_analytics_workspace.existing[0].name : azurerm_log_analytics_workspace.sentinel[0].name
}

# Microsoft Sentinel
resource "azurerm_sentinel_log_analytics_workspace_onboarding" "sentinel" {
  workspace_id                 = local.workspace_id
  customer_managed_key_enabled = false
}

# Enable UEBA if requested
resource "azurerm_sentinel_data_connector_microsoft_cloud_app_security" "mcas" {
  count = var.enable_ueba ? 1 : 0

  name                       = "mcas-connector"
  log_analytics_workspace_id = local.workspace_id
  tenant_id                  = data.azurerm_client_config.current.tenant_id

  depends_on = [azurerm_sentinel_log_analytics_workspace_onboarding.sentinel]
}

# Azure Active Directory data connector
resource "azurerm_sentinel_data_connector_azure_active_directory" "aad" {
  count = var.enable_data_connectors ? 1 : 0

  name                       = "aad-connector"
  log_analytics_workspace_id = local.workspace_id
  tenant_id                  = data.azurerm_client_config.current.tenant_id

  depends_on = [azurerm_sentinel_log_analytics_workspace_onboarding.sentinel]
}

# Azure Activity data connector
resource "azurerm_sentinel_data_connector_azure_activity_log" "activity" {
  count = var.enable_data_connectors ? 1 : 0

  name                       = "activity-connector"
  log_analytics_workspace_id = local.workspace_id
  subscription_id            = data.azurerm_client_config.current.subscription_id

  depends_on = [azurerm_sentinel_log_analytics_workspace_onboarding.sentinel]
}

# Office 365 data connector for Dynamics 365 monitoring
resource "azurerm_sentinel_data_connector_office_365" "office365" {
  count = var.enable_data_connectors ? 1 : 0

  name                       = "office365-connector"
  log_analytics_workspace_id = local.workspace_id
  tenant_id                  = data.azurerm_client_config.current.tenant_id
  
  exchange_enabled   = true
  sharepoint_enabled = true
  teams_enabled      = true

  depends_on = [azurerm_sentinel_log_analytics_workspace_onboarding.sentinel]
}