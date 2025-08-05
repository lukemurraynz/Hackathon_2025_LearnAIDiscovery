output "sentinel_users_group_id" {
  description = "Object ID of the Sentinel Users Azure AD group"
  value       = azuread_group.sentinel_users.object_id
}

output "sentinel_admins_group_id" {
  description = "Object ID of the Sentinel Administrators Azure AD group"
  value       = azuread_group.sentinel_admins_group.object_id
}

output "hso_security_analyst_role_id" {
  description = "ID of the custom HSO Security Analyst role"
  value       = azurerm_role_definition.hso_security_analyst.role_definition_id
}

output "role_assignments" {
  description = "Map of role assignments created"
  value = {
    sentinel_admins      = azurerm_role_assignment.sentinel_admin[*].id
    sentinel_contributors = azurerm_role_assignment.sentinel_contributor[*].id
    sentinel_readers     = azurerm_role_assignment.sentinel_reader[*].id
    security_operators   = azurerm_role_assignment.security_operator[*].id
  }
}