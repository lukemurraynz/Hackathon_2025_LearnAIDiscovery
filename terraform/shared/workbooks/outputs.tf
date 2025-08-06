output "workbooks_deployed" {
  description = "List of deployed security workbooks"
  value = {
    security_overview = var.enable_security_overview_workbook ? "HSO Security Overview Dashboard" : null
    entra_id_detailed = var.enable_entra_id_workbook ? "HSO Entra ID Detailed Analysis" : null
    dynamics365_security = var.enable_dynamics365_workbook ? "HSO Dynamics 365 Security Analysis" : null
    compliance_dashboard = var.enable_compliance_workbook ? "HSO Compliance Dashboard" : null
  }
}

output "workbook_capabilities" {
  description = "Summary of workbook capabilities and features"
  value = {
    total_workbooks_deployed = (
      (var.enable_security_overview_workbook ? 1 : 0) +
      (var.enable_entra_id_workbook ? 1 : 0) +
      (var.enable_dynamics365_workbook ? 1 : 0) +
      (var.enable_compliance_workbook ? 1 : 0)
    )
    visualization_features = {
      real_time_dashboards = true
      interactive_filtering = true
      time_range_selection = true
      drill_down_capabilities = true
      export_functionality = true
    }
    data_sources_integrated = [
      "SecurityIncident",
      "SecurityAlert", 
      "SigninLogs",
      "AuditLogs",
      "OfficeActivity",
      "CommonSecurityLog",
      "ThreatIntelligenceIndicator"
    ]
    default_time_range_hours = var.default_time_range_hours
    apac_focus_enabled = var.apac_focus_enabled
  }
}

output "compliance_monitoring_features" {
  description = "Compliance monitoring features in workbooks"
  value = {
    frameworks_covered = [
      "SOCI (System and Organisation Controls Integration)",
      "Essential 8 (Australian Cyber Security Centre)",
      "ASD's ISM (Information Security Manual)", 
      "ISO27001 (Information Security Management)"
    ]
    compliance_metrics = [
      "Security incident response times",
      "Access control change monitoring",
      "Application control violation tracking",
      "Patch management compliance",
      "Multi-factor authentication coverage",
      "Audit trail completeness"
    ]
    automated_reporting = var.enable_compliance_controls
    real_time_compliance_scoring = true
  }
}

output "security_overview_features" {
  description = "Security overview dashboard features"
  value = {
    incident_management = [
      "Incidents by status and severity",
      "Mean time to detection (MTTD)",
      "Mean time to response (MTTR)",
      "Incident trend analysis"
    ]
    threat_detection = [
      "Security alerts by severity",
      "Risky sign-in trends",
      "Threat intelligence matches",
      "UEBA anomalies"
    ]
    user_behavior_analytics = [
      "Suspicious sign-in patterns",
      "Privilege escalation monitoring",
      "Cross-platform activity correlation",
      "Geographic access analysis"
    ]
    data_protection = [
      "Data exfiltration attempts",
      "Business logic manipulation",
      "Unauthorized data access",
      "DLP policy violations"
    ]
  }
}

output "entra_id_analysis_features" {
  description = "Entra ID detailed analysis workbook features"
  value = {
    authentication_monitoring = [
      "High-risk sign-in activities",
      "Impossible travel detection",
      "Non-regional access monitoring",
      "MFA bypass attempts"
    ]
    privilege_management = [
      "Administrative role assignments",
      "Privilege escalation tracking",
      "Emergency access usage",
      "Service principal activities"
    ]
    behavioral_analysis = [
      "User access patterns",
      "Multiple location access",
      "Application usage anomalies",
      "Token manipulation detection"
    ]
    apac_specific_monitoring = [
      "Non-Australian sign-in tracking",
      "Business hours activity analysis",
      "Regional compliance monitoring"
    ]
  }
}

output "dynamics365_security_features" {
  description = "Dynamics 365 security workbook features"
  value = {
    data_protection = [
      "Data export activity monitoring",
      "Bulk operation tracking",
      "Record access pattern analysis",
      "Entity modification monitoring"
    ]
    business_process_security = [
      "Workflow execution patterns",
      "Business rule modifications",
      "Plugin execution monitoring",
      "Integration point security"
    ]
    user_activity_analysis = [
      "Most active users tracking",
      "Administrative action monitoring", 
      "Privilege usage patterns",
      "Cross-system correlation"
    ]
    compliance_tracking = [
      "Audit trail completeness",
      "Data retention compliance",
      "Access control validation",
      "Business continuity monitoring"
    ]
  }
}

output "workbook_access_urls" {
  description = "Access URLs for deployed workbooks (generated after deployment)"
  value = {
    security_overview_url = "https://portal.azure.com/#view/Microsoft_Azure_Monitoring_Workbooks/WorkbookMenuBlade"
    entra_id_detailed_url = "https://portal.azure.com/#view/Microsoft_Azure_Monitoring_Workbooks/WorkbookMenuBlade"
    dynamics365_security_url = "https://portal.azure.com/#view/Microsoft_Azure_Monitoring_Workbooks/WorkbookMenuBlade"
    compliance_dashboard_url = "https://portal.azure.com/#view/Microsoft_Azure_Monitoring_Workbooks/WorkbookMenuBlade"
    note = "Specific workbook URLs will be available after deployment completion"
  }
}

output "customization_guidance" {
  description = "Guidance for customizing workbooks"
  value = {
    customization_options = [
      "Modify time ranges and filtering parameters",
      "Add organization-specific KQL queries",
      "Customize visualization types and layouts",
      "Add business-specific metrics and thresholds",
      "Integrate with external data sources"
    ]
    best_practices = [
      "Test modifications in development environment first",
      "Document custom changes for future reference",
      "Maintain backup copies of original workbooks",
      "Regular review and update of custom queries",
      "Align customizations with compliance requirements"
    ]
    support_resources = [
      "Azure Monitor Workbooks documentation",
      "KQL query language reference",
      "Microsoft Sentinel workbook gallery",
      "Community-contributed workbook templates"
    ]
  }
}