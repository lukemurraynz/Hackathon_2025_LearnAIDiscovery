output "resource_group_name" {
  description = "Name of the created resource group"
  value       = azurerm_resource_group.sentinel.name
}

output "workspace_id" {
  description = "ID of the Log Analytics workspace"
  value       = module.sentinel.workspace_id
}

output "workspace_name" {
  description = "Name of the Log Analytics workspace"
  value       = module.sentinel.workspace_name
}

output "sentinel_workspace_id" {
  description = "ID of the Sentinel workspace"
  value       = module.sentinel.sentinel_workspace_id
}

output "storage_account_name" {
  description = "Name of the storage account"
  value       = azurerm_storage_account.sentinel.name
}

output "key_vault_name" {
  description = "Name of the Key Vault"
  value       = azurerm_key_vault.sentinel.name
}

output "sentinel_users_group_id" {
  description = "Object ID of the Sentinel Users Azure AD group"
  value       = module.rbac.sentinel_users_group_id
}

output "sentinel_admins_group_id" {
  description = "Object ID of the Sentinel Administrators Azure AD group"
  value       = module.rbac.sentinel_admins_group_id
}

output "analytics_rules" {
  description = "Analytics rules deployed"
  value = {
    entra_id_rules     = module.analytics_rules.entra_id_rules
    dynamics365_rules  = module.analytics_rules.dynamics365_rules
    owasp_rules        = module.analytics_rules.owasp_rules
  }
}