output "playbooks_deployed" {
  description = "List of deployed automated response playbooks"
  value = {
    entra_id_response = var.enable_entra_id_response ? "HSO-EntraID-SuspiciousSignin-Response" : null
    dynamics365_protection = var.enable_dynamics365_response ? "HSO-Dynamics365-DataExfiltration-Response" : null
    cross_platform_investigation = var.enable_cross_platform_investigation ? "HSO-CrossPlatform-Investigation" : null
    notification_escalation = var.enable_notification_escalation ? "HSO-Notification-Escalation" : null
  }
}

output "playbook_capabilities" {
  description = "Summary of automated response capabilities"
  value = {
    total_playbooks_deployed = (
      (var.enable_entra_id_response ? 1 : 0) +
      (var.enable_dynamics365_response ? 1 : 0) +
      (var.enable_cross_platform_investigation ? 1 : 0) +
      (var.enable_notification_escalation ? 1 : 0)
    )
    automation_features = {
      automated_user_isolation = var.automated_response_settings.enable_auto_isolation
      automated_account_disable = var.automated_response_settings.enable_auto_disable
      automated_token_revocation = var.automated_response_settings.enable_auto_revoke_tokens
      manager_approval_required = var.automated_response_settings.require_manager_approval
    }
    notification_channels = {
      slack_integration = length(var.slack_webhook_url) > 0
      teams_integration = length(var.teams_webhook_url) > 0
      email_notifications = true
      sms_notifications = false
    }
    severity_thresholds = var.incident_severity_thresholds
  }
}

output "response_workflows" {
  description = "Details of automated response workflows"
  value = {
    entra_id_suspicious_signin = {
      triggers = ["Suspicious sign-in detection", "Impossible travel", "High-risk authentication"]
      actions = [
        "Risk assessment based on severity",
        "Conditional user account disable (high severity)",
        "MFA reset enforcement (medium severity)",
        "Notification routing based on business hours",
        "Incident enrichment and assignment"
      ]
      escalation_criteria = "High severity incidents or repeated failures"
    }
    dynamics365_data_protection = {
      triggers = ["Data exfiltration detection", "Bulk export activities", "Privilege abuse"]
      actions = [
        "Immediate user permission blocking",
        "Critical alert notification",
        "Investigation task creation", 
        "Audit trail preservation",
        "Stakeholder notification"
      ]
      escalation_criteria = "Any D365 data exfiltration attempt"
    }
    cross_platform_investigation = {
      triggers = ["Cross-platform attack correlation", "Multi-stage attack detection"]
      actions = [
        "Threat score evaluation",
        "Session isolation (high threat score)",
        "Cross-platform data collection",
        "Investigation workflow initiation",
        "Leadership notification"
      ]
      escalation_criteria = "Threat score > 80 or confirmed attack chain"
    }
    notification_escalation = {
      triggers = ["Scheduled monitoring", "Unresolved critical incidents"]
      actions = [
        "Stale incident identification",
        "Escalation alert generation",
        "Leadership notification",
        "SLA compliance monitoring"
      ]
      escalation_criteria = "Critical incidents unresolved > 4 hours"
    }
  }
}

output "integration_endpoints" {
  description = "External system integration capabilities"
  value = {
    microsoft_graph_api = "Integrated for user and identity management"
    azure_resource_manager = "Integrated for resource management and monitoring"
    dynamics365_api = var.dynamics365_api_url
    log_analytics_api = "Integrated for data querying and analysis"
    external_integrations = {
      itsm_webhook = var.integration_endpoints.itsm_webhook
      threat_intel_api = var.integration_endpoints.threat_intel_api
      external_siem_api = var.integration_endpoints.external_siem_api
      compliance_tool_api = var.integration_endpoints.compliance_tool_api
    }
  }
}

output "compliance_automation" {
  description = "Compliance-related automation features"
  value = {
    soci_reporting = var.compliance_automation.enable_soci_reporting
    essential8_tracking = var.compliance_automation.enable_essential8_tracking
    ism_compliance = var.compliance_automation.enable_ism_compliance
    iso27001_auditing = var.compliance_automation.enable_iso27001_auditing
    automated_audit_trails = true
    compliance_violation_alerts = true
    regulatory_notification_workflows = true
  }
}

output "business_hours_configuration" {
  description = "Business hours and escalation configuration"
  value = {
    timezone = var.business_hours.timezone
    work_hours = "${var.business_hours.start_hour}:00 - ${var.business_hours.end_hour}:00"
    work_days = var.business_hours.work_days
    after_hours_escalation = "Automated escalation for critical incidents"
    weekend_monitoring = "Continuous monitoring with elevated thresholds"
  }
}

output "notification_configuration" {
  description = "Notification channel configuration"
  value = {
    slack_channels = var.notification_channels.slack_channels
    teams_channels = var.notification_channels.teams_channels
    email_distribution = var.notification_channels.email_distribution
    escalation_contacts = {
      security_team = var.security_team_email
      escalation_team = var.escalation_email
    }
    notification_priorities = [
      "Critical: Immediate notification to all channels",
      "High: Business hours team notification + after-hours escalation",
      "Medium: Standard team notification during business hours",
      "Low: Email notification and dashboard updates only"
    ]
  }
}

output "playbook_maintenance" {
  description = "Playbook maintenance and optimization guidance"
  value = {
    monitoring_recommendations = [
      "Track playbook execution success rates",
      "Monitor response time performance",
      "Review false positive impact",
      "Validate integration endpoint health",
      "Assess notification delivery effectiveness"
    ]
    optimization_opportunities = [
      "Tune threshold values based on organizational patterns",
      "Customize notification templates for specific audiences",
      "Add organization-specific approval workflows",
      "Integrate with existing ITSM and SOAR platforms",
      "Implement machine learning for dynamic threshold adjustment"
    ]
    testing_procedures = [
      "Monthly playbook execution testing",
      "Quarterly disaster recovery validation",
      "Annual business continuity review",
      "Regular integration endpoint validation",
      "Notification channel delivery testing"
    ]
    update_schedule = {
      security_patches = "Monthly"
      functionality_updates = "Quarterly"
      compliance_reviews = "Semi-annually"
      business_process_alignment = "Annually"
    }
  }
}

output "api_connections" {
  description = "API connections created for playbook integration"
  value = {
    azure_sentinel_connection = "azuresentinel-connection-hso"
    log_analytics_connection = "loganalytics-connection-hso"
    managed_identity_authentication = "Enabled for secure service-to-service communication"
    connection_health_monitoring = "Automated monitoring of API connection status"
  }
}