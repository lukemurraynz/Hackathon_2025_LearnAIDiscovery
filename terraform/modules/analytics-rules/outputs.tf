output "entra_id_rules" {
  description = "List of Entra ID analytics rule IDs"
  value = var.enable_entra_id_rules ? [
    azurerm_sentinel_alert_rule_scheduled.suspicious_signin_location[0].id,
    azurerm_sentinel_alert_rule_scheduled.brute_force_success[0].id,
    azurerm_sentinel_alert_rule_scheduled.privileged_signin_risky_ip[0].id
  ] : []
}

output "dynamics365_rules" {
  description = "List of Dynamics 365 analytics rule IDs"
  value = var.enable_dynamics365_rules ? [
    azurerm_sentinel_alert_rule_scheduled.d365_unusual_export[0].id
  ] : []
}

output "owasp_rules" {
  description = "List of OWASP analytics rule IDs"
  value = var.enable_owasp_rules ? [
    azurerm_sentinel_alert_rule_scheduled.sql_injection_attempts[0].id,
    azurerm_sentinel_alert_rule_scheduled.auth_failures_owasp[0].id
  ] : []
}