output "analytics_rules" {
  description = "Analytics rules deployed"
  value = {
    d365_rules_count = module.analytics_rules.d365_rules_count
    power_platform_rules_count = module.analytics_rules.power_platform_rules_count
    partner_rules_count = module.analytics_rules.partner_rules_count
  }
}

output "hunting_queries" {
  description = "Hunting queries deployed"
  value = {
    query_count = module.hunting_queries.query_count
  }
}

output "workbooks" {
  description = "Security workbooks deployed"
  value = {
    d365_workbook_id = module.workbooks.d365_workbook_id
    power_platform_workbook_id = module.workbooks.power_platform_workbook_id
  }
}

output "playbooks" {
  description = "Response playbooks deployed"
  value = {
    playbook_count = module.playbooks.playbook_count
  }
}