output "workspace_id" {
  description = "ID of the Log Analytics workspace"
  value       = local.workspace_id
}

output "workspace_name" {
  description = "Name of the Log Analytics workspace"
  value       = local.workspace_name
}

output "sentinel_workspace_id" {
  description = "ID of the Sentinel workspace"
  value       = azurerm_sentinel_log_analytics_workspace_onboarding.sentinel.workspace_id
}

output "resource_group_name" {
  description = "Name of the resource group"
  value       = var.resource_group_name
}

output "location" {
  description = "Azure region"
  value       = var.location
}