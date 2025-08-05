# Get data for workspace resource group
data "azurerm_resource_group" "main" {
  name = var.resource_group_name
}

# Define built-in role definitions for Sentinel
locals {
  sentinel_admin_role_id      = "ab8e14d6-4a74-4a29-9ba8-549422addade"  # Microsoft Sentinel Contributor
  sentinel_contributor_role_id = "ab8e14d6-4a74-4a29-9ba8-549422addade"  # Microsoft Sentinel Contributor
  sentinel_reader_role_id     = "8d289c81-5878-46d4-8554-54e1e3d8b5cb"  # Microsoft Sentinel Reader
  security_operator_role_id   = "5f2222b1-57c3-48ba-8ad5-d4759fbdbe00"  # Security Operator
  log_analytics_reader_role_id = "73c42c96-874c-492b-b04d-ab87d138a893"  # Log Analytics Reader
}

# Microsoft Sentinel Admin role assignments
resource "azurerm_role_assignment" "sentinel_admin" {
  count = length(var.sentinel_admins)

  scope                = data.azurerm_resource_group.main.id
  role_definition_id   = "/subscriptions/${data.azurerm_client_config.current.subscription_id}/providers/Microsoft.Authorization/roleDefinitions/${local.sentinel_admin_role_id}"
  principal_id         = var.sentinel_admins[count.index]
}

# Microsoft Sentinel Contributor role assignments
resource "azurerm_role_assignment" "sentinel_contributor" {
  count = length(var.sentinel_contributors)

  scope                = data.azurerm_resource_group.main.id
  role_definition_id   = "/subscriptions/${data.azurerm_client_config.current.subscription_id}/providers/Microsoft.Authorization/roleDefinitions/${local.sentinel_contributor_role_id}"
  principal_id         = var.sentinel_contributors[count.index]
}

# Microsoft Sentinel Reader role assignments
resource "azurerm_role_assignment" "sentinel_reader" {
  count = length(var.sentinel_readers)

  scope                = data.azurerm_resource_group.main.id
  role_definition_id   = "/subscriptions/${data.azurerm_client_config.current.subscription_id}/providers/Microsoft.Authorization/roleDefinitions/${local.sentinel_reader_role_id}"
  principal_id         = var.sentinel_readers[count.index]
}

# Security Operator role assignments
resource "azurerm_role_assignment" "security_operator" {
  count = length(var.security_operators)

  scope                = data.azurerm_resource_group.main.id
  role_definition_id   = "/subscriptions/${data.azurerm_client_config.current.subscription_id}/providers/Microsoft.Authorization/roleDefinitions/${local.security_operator_role_id}"
  principal_id         = var.security_operators[count.index]
}

# Custom role for HSO Security Analyst
resource "azurerm_role_definition" "hso_security_analyst" {
  name  = "HSO Security Analyst"
  scope = data.azurerm_resource_group.main.id

  description = "Custom role for HSO Security Analysts with specific Sentinel permissions"

  permissions {
    actions = [
      "Microsoft.SecurityInsights/*/read",
      "Microsoft.SecurityInsights/incidents/*",
      "Microsoft.SecurityInsights/cases/*",
      "Microsoft.SecurityInsights/bookmarks/*",
      "Microsoft.SecurityInsights/threatintelligence/read",
      "Microsoft.SecurityInsights/huntingqueries/read",
      "Microsoft.SecurityInsights/huntingqueries/run/action",
      "Microsoft.OperationalInsights/workspaces/analytics/query/action",
      "Microsoft.OperationalInsights/workspaces/read",
      "Microsoft.Authorization/*/read",
      "Microsoft.Insights/alertRules/*",
      "Microsoft.Resources/deployments/*",
      "Microsoft.Resources/subscriptions/resourceGroups/read",
      "Microsoft.Support/*"
    ]
    not_actions = [
      "Microsoft.SecurityInsights/cases/delete",
      "Microsoft.SecurityInsights/incidents/delete"
    ]
  }

  assignable_scopes = [
    data.azurerm_resource_group.main.id
  ]
}

# Get current client configuration
data "azurerm_client_config" "current" {}

# Create Azure AD group for JML automation
resource "azuread_group" "sentinel_users" {
  display_name     = "Sentinel Users - HSO"
  description      = "Group for users with access to Microsoft Sentinel - managed by JML process"
  security_enabled = true
  
  # Enable group writeback for hybrid scenarios
  writeback_enabled = false
  
  # Owners of the group (should be admin accounts)
  owners = [
    data.azurerm_client_config.current.object_id
  ]
}

# Create Azure AD group for privileged Sentinel access
resource "azuread_group" "sentinel_admins_group" {
  display_name     = "Sentinel Administrators - HSO"
  description      = "Group for administrators with full access to Microsoft Sentinel"
  security_enabled = true
  
  # Enable PIM eligibility (requires manual configuration in portal)
  assignable_to_role = true
  
  owners = [
    data.azurerm_client_config.current.object_id
  ]
}

# Assign the custom role to a group (for easier management)
resource "azurerm_role_assignment" "hso_analyst_group" {
  scope              = data.azurerm_resource_group.main.id
  role_definition_id = azurerm_role_definition.hso_security_analyst.role_definition_resource_id
  principal_id       = azuread_group.sentinel_users.object_id
}