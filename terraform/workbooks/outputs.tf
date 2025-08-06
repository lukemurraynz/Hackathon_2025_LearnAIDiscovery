output "d365_workbook_id" {
  description = "Resource ID of the D365 security workbook"
  value       = azapi_resource.d365_security_workbook.id
}

output "power_platform_workbook_id" {
  description = "Resource ID of the Power Platform security workbook"
  value       = azapi_resource.power_platform_security_workbook.id
}

output "workbooks_deployed" {
  description = "List of deployed workbooks"
  value = [
    "D365 Security Dashboard",
    "Power Platform Security Dashboard"
  ]
}