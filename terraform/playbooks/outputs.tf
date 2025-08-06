output "playbook_count" {
  description = "Number of playbooks deployed"
  value       = 3
}

output "playbooks_deployed" {
  description = "List of deployed playbooks"
  value = [
    "D365 Incident Response",
    "Power Platform Data Protection",
    "Partner Access Alert"
  ]
}

output "managed_identity_id" {
  description = "Resource ID of the playbook managed identity"
  value       = azurerm_user_assigned_identity.playbook_identity.id
}