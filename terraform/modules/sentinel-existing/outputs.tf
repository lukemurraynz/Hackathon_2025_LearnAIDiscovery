output "existing_resource_group_name" {
  description = "Name of the existing resource group"
  value       = data.azurerm_resource_group.existing.name
}

output "existing_resource_group_id" {
  description = "ID of the existing resource group"
  value       = data.azurerm_resource_group.existing.id
}

output "existing_log_analytics_workspace_name" {
  description = "Name of the existing Log Analytics workspace"
  value       = data.azurerm_log_analytics_workspace.existing.name
}

output "existing_log_analytics_workspace_id" {
  description = "ID of the existing Log Analytics workspace"
  value       = data.azurerm_log_analytics_workspace.existing.id
}

output "existing_sentinel_workspace_id" {
  description = "ID of the existing Sentinel workspace"
  value       = data.azapi_resource.existing_sentinel.id
}

output "additional_storage_account_name" {
  description = "Name of the additional storage account (if created)"
  value       = var.create_additional_storage ? azurerm_storage_account.hso_sentinel[0].name : null
}

output "additional_storage_account_id" {
  description = "ID of the additional storage account (if created)"
  value       = var.create_additional_storage ? azurerm_storage_account.hso_sentinel[0].id : null
}

output "additional_key_vault_name" {
  description = "Name of the additional Key Vault (if created)"
  value       = var.create_additional_key_vault ? azurerm_key_vault.hso_sentinel[0].name : null
}

output "additional_key_vault_id" {
  description = "ID of the additional Key Vault (if created)"
  value       = var.create_additional_key_vault ? azurerm_key_vault.hso_sentinel[0].id : null
}

output "additional_managed_identity_name" {
  description = "Name of the additional managed identity (if created)"
  value       = var.create_additional_managed_identity ? azurerm_user_assigned_identity.hso_sentinel[0].name : null
}

output "additional_managed_identity_id" {
  description = "ID of the additional managed identity (if created)"
  value       = var.create_additional_managed_identity ? azurerm_user_assigned_identity.hso_sentinel[0].id : null
}

output "additional_managed_identity_principal_id" {
  description = "Principal ID of the additional managed identity (if created)"
  value       = var.create_additional_managed_identity ? azurerm_user_assigned_identity.hso_sentinel[0].principal_id : null
}

output "hso_data_connectors" {
  description = "List of HSO-configured data connectors"
  value = {
    entra_id_hso    = var.configure_entra_id_connector ? azapi_resource.entra_id_connector[0].id : null
    dynamics365_hso = var.configure_dynamics365_connector ? azapi_resource.dynamics365_connector[0].id : null
  }
}

output "hso_watchlist_id" {
  description = "ID of the HSO threat indicators watchlist"
  value       = azapi_resource.hso_watchlist.id
}

output "hso_threat_indicators_count" {
  description = "Number of HSO threat intelligence indicators created"
  value       = length(var.hso_threat_indicators)
}

output "deployment_summary" {
  description = "Summary of the HSO Sentinel extension deployment"
  value = {
    scenario                     = "Existing Instance Extension"
    existing_resource_group      = data.azurerm_resource_group.existing.name
    existing_log_analytics       = data.azurerm_log_analytics_workspace.existing.name
    existing_sentinel_workspace  = "default"
    hso_enhancements = {
      entra_id_connector         = var.configure_entra_id_connector
      dynamics365_connector      = var.configure_dynamics365_connector
      enhanced_ueba             = var.enhance_ueba
      enhanced_entity_analytics = var.enhance_entity_analytics
      additional_storage        = var.create_additional_storage
      additional_key_vault      = var.create_additional_key_vault
      additional_managed_identity = var.create_additional_managed_identity
    }
    analytics_rules_enabled = {
      entra_id    = var.enable_entra_id_rules
      dynamics365 = var.enable_dynamics365_rules
      office365   = var.enable_office365_rules
    }
    hso_specific_components = {
      threat_indicators_watchlist = true
      custom_threat_indicators   = length(var.hso_threat_indicators)
      hso_hunting_queries        = true
      hso_workbooks             = true
      hso_playbooks             = true
    }
  }
}

output "integration_guidance" {
  description = "Guidance for integrating HSO extensions with existing Sentinel"
  value = {
    data_sources_to_verify = [
      "Ensure AuditLogs table is available",
      "Verify SigninLogs table is populated",
      "Check OfficeActivity table if O365 is used",
      "Confirm SecurityEvent table for Windows logs"
    ]
    permissions_required = [
      "Microsoft Sentinel Contributor role",
      "Log Analytics Contributor role",
      "Logic App Contributor role (for playbooks)",
      "Key Vault access policy (if using additional vault)"
    ]
    post_deployment_tasks = [
      "Review and tune analytics rules for environment",
      "Configure notification endpoints for playbooks",
      "Set up regular access reviews for new identities",
      "Validate threat intelligence indicators",
      "Test hunting queries against historical data"
    ]
    monitoring_recommendations = [
      "Monitor analytics rule effectiveness",
      "Track false positive rates",
      "Review playbook execution success",
      "Validate threat intelligence accuracy",
      "Assess UEBA behavioral baselines"
    ]
  }
}