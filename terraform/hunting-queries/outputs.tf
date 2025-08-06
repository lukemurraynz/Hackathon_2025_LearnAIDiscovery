output "query_count" {
  description = "Number of hunting queries deployed"
  value       = 3
}

output "hunting_queries_deployed" {
  description = "List of deployed hunting queries"
  value = [
    "D365 Cross-Platform Activity Hunt",
    "Power Platform Data Flow Hunt", 
    "Partner Tenant Access Hunt"
  ]
}