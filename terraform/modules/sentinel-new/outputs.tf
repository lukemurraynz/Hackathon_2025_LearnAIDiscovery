output "resource_group_name" {
  description = "Name of the created resource group"
  value       = azurerm_resource_group.sentinel.name
}

output "resource_group_id" {
  description = "ID of the created resource group"
  value       = azurerm_resource_group.sentinel.id
}

output "log_analytics_workspace_name" {
  description = "Name of the Log Analytics workspace"
  value       = azurerm_log_analytics_workspace.sentinel.name
}

output "log_analytics_workspace_id" {
  description = "ID of the Log Analytics workspace"
  value       = azurerm_log_analytics_workspace.sentinel.id
}

output "log_analytics_workspace_customer_id" {
  description = "Customer ID (workspace ID) of the Log Analytics workspace"
  value       = azurerm_log_analytics_workspace.sentinel.workspace_id
}

output "sentinel_workspace_id" {
  description = "ID of the Sentinel workspace"
  value       = azapi_resource.sentinel.id
}

output "storage_account_name" {
  description = "Name of the storage account"
  value       = azurerm_storage_account.sentinel.name
}

output "storage_account_id" {
  description = "ID of the storage account"
  value       = azurerm_storage_account.sentinel.id
}

output "key_vault_name" {
  description = "Name of the Key Vault"
  value       = azurerm_key_vault.sentinel.name
}

output "key_vault_id" {
  description = "ID of the Key Vault"
  value       = azurerm_key_vault.sentinel.id
}

output "key_vault_uri" {
  description = "URI of the Key Vault"
  value       = azurerm_key_vault.sentinel.vault_uri
}

output "automation_account_name" {
  description = "Name of the Automation Account"
  value       = azurerm_automation_account.sentinel.name
}

output "automation_account_id" {
  description = "ID of the Automation Account"
  value       = azurerm_automation_account.sentinel.id
}

output "managed_identity_name" {
  description = "Name of the managed identity"
  value       = azurerm_user_assigned_identity.sentinel.name
}

output "managed_identity_id" {
  description = "ID of the managed identity"
  value       = azurerm_user_assigned_identity.sentinel.id
}

output "managed_identity_principal_id" {
  description = "Principal ID of the managed identity"
  value       = azurerm_user_assigned_identity.sentinel.principal_id
}

output "managed_identity_client_id" {
  description = "Client ID of the managed identity"
  value       = azurerm_user_assigned_identity.sentinel.client_id
}

output "application_insights_name" {
  description = "Name of Application Insights"
  value       = azurerm_application_insights.sentinel.name
}

output "application_insights_id" {
  description = "ID of Application Insights"
  value       = azurerm_application_insights.sentinel.id
}

output "application_insights_instrumentation_key" {
  description = "Instrumentation key for Application Insights"
  value       = azurerm_application_insights.sentinel.instrumentation_key
  sensitive   = true
}

output "application_insights_connection_string" {
  description = "Connection string for Application Insights"
  value       = azurerm_application_insights.sentinel.connection_string
  sensitive   = true
}

output "data_connectors" {
  description = "List of configured data connectors"
  value = {
    entra_id     = azapi_resource.entra_id_connector.id
    azure_activity = azapi_resource.azure_activity_connector.id
    office365    = azapi_resource.office365_connector.id
    dynamics365  = var.enable_dynamics365_connector ? azapi_resource.dynamics365_connector[0].id : null
  }
}

output "deployment_summary" {
  description = "Summary of the deployed Sentinel instance"
  value = {
    scenario                    = "New Instance"
    resource_group             = azurerm_resource_group.sentinel.name
    location                   = azurerm_resource_group.sentinel.location
    log_analytics_workspace    = azurerm_log_analytics_workspace.sentinel.name
    sentinel_workspace         = "default"
    data_connectors_enabled    = {
      entra_id                = true
      azure_activity          = true
      office365_exchange      = var.enable_office365_exchange
      office365_sharepoint    = var.enable_office365_sharepoint
      office365_teams         = var.enable_office365_teams
      dynamics365             = var.enable_dynamics365_connector
    }
    analytics_rules_enabled    = {
      entra_id    = var.enable_entra_id_rules
      dynamics365 = var.enable_dynamics365_rules
      office365   = var.enable_office365_rules
    }
    ueba_enabled              = true
    entity_analytics_enabled  = true
    threat_intelligence_enabled = true
  }
}