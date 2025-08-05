output "existing_resource_group_name" {
  description = "Name of the existing resource group"
  value       = data.azurerm_resource_group.existing.name
}

output "existing_workspace_id" {
  description = "ID of the existing Log Analytics workspace"
  value       = data.azurerm_log_analytics_workspace.existing.id
}

output "existing_workspace_name" {
  description = "Name of the existing Log Analytics workspace"
  value       = data.azurerm_log_analytics_workspace.existing.name
}

output "sentinel_workspace_id" {
  description = "ID of the enhanced Sentinel workspace"
  value       = module.sentinel.sentinel_workspace_id
}

output "automation_storage_account_name" {
  description = "Name of the automation storage account (if created)"
  value       = var.create_automation_storage ? azurerm_storage_account.automation[0].name : null
}

output "automation_key_vault_name" {
  description = "Name of the automation Key Vault (if created)"
  value       = var.create_automation_keyvault ? azurerm_key_vault.automation[0].name : null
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