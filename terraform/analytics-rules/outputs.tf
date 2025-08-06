output "d365_rules_count" {
  description = "Number of D365 analytics rules deployed"
  value       = var.enable_d365_rules ? 2 : 0
}

output "power_platform_rules_count" {
  description = "Number of Power Platform analytics rules deployed"
  value       = var.enable_power_platform_rules ? 2 : 0
}

output "partner_rules_count" {
  description = "Number of partner-specific analytics rules deployed"
  value       = var.enable_partner_rules ? 1 : 0
}

output "total_rules_deployed" {
  description = "Total number of analytics rules deployed"
  value = (var.enable_d365_rules ? 2 : 0) + 
          (var.enable_power_platform_rules ? 2 : 0) + 
          (var.enable_partner_rules ? 1 : 0)
}

output "analytics_rules_summary" {
  description = "Summary of deployed analytics rules"
  value = {
    d365_rules = var.enable_d365_rules ? [
      "D365 Finance & Operations - Suspicious Data Access",
      "D365 Business Central - Role Permission Changes"
    ] : []
    power_platform_rules = var.enable_power_platform_rules ? [
      "Power Apps - Suspicious Data Connector Usage",
      "Power BI - Unusual Report Sharing Activity"
    ] : []
    partner_rules = var.enable_partner_rules ? [
      "CSP - Delegated Admin Access Monitoring"
    ] : []
  }
}