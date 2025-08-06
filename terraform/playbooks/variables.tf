variable "resource_group_name" {
  description = "Name of the resource group"
  type        = string
}

variable "location" {
  description = "Azure region for playbook resources"
  type        = string
}

variable "sentinel_workspace_id" {
  description = "The resource ID of the Sentinel workspace"
  type        = string
}

variable "playbook_name_prefix" {
  description = "Prefix for playbook names"
  type        = string
  default     = "HSO-"
}

variable "notification_email" {
  description = "Email address for security notifications"
  type        = string
}

variable "tags" {
  description = "Tags to be applied to playbook resources"
  type        = map(string)
  default = {
    Purpose = "HSO-Security-Automation"
    Type    = "Playbook"
  }
}

variable "enable_entra_id_response" {
  description = "Enable Entra ID incident response playbook"
  type        = bool
  default     = true
}

variable "enable_dynamics365_response" {
  description = "Enable Dynamics 365 data protection playbook"
  type        = bool
  default     = true
}

variable "enable_cross_platform_investigation" {
  description = "Enable cross-platform investigation playbook"
  type        = bool
  default     = true
}

variable "enable_notification_escalation" {
  description = "Enable notification and escalation playbook"
  type        = bool
  default     = true
}

variable "slack_webhook_url" {
  description = "Slack webhook URL for notifications (store in Key Vault)"
  type        = string
  default     = ""
  sensitive   = true
}

variable "teams_webhook_url" {
  description = "Microsoft Teams webhook URL for notifications (store in Key Vault)"
  type        = string
  default     = ""
  sensitive   = true
}

variable "security_team_email" {
  description = "Security team email address for notifications"
  type        = string
  default     = "security-team@yourcompany.com"
}

variable "escalation_email" {
  description = "Escalation email address for critical incidents"
  type        = string
  default     = "security-leadership@yourcompany.com"
}

variable "dynamics365_api_url" {
  description = "Dynamics 365 API URL for automated actions"
  type        = string
  default     = "https://yourorg.api.crm6.dynamics.com"
}

variable "incident_severity_thresholds" {
  description = "Thresholds for different incident response actions"
  type        = object({
    auto_disable_threshold    = number
    escalation_threshold     = number
    isolation_threshold      = number
  })
  default = {
    auto_disable_threshold   = 90
    escalation_threshold    = 80
    isolation_threshold     = 85
  }
}

variable "business_hours" {
  description = "Business hours configuration for escalation"
  type        = object({
    timezone     = string
    start_hour   = number
    end_hour     = number
    work_days    = list(string)
  })
  default = {
    timezone   = "AUS Eastern Standard Time"
    start_hour = 8
    end_hour   = 18
    work_days  = ["Monday", "Tuesday", "Wednesday", "Thursday", "Friday"]
  }
}

variable "automated_response_settings" {
  description = "Settings for automated response actions"
  type        = object({
    enable_auto_isolation    = bool
    enable_auto_disable      = bool
    enable_auto_revoke_tokens = bool
    require_manager_approval = bool
  })
  default = {
    enable_auto_isolation     = true
    enable_auto_disable       = false
    enable_auto_revoke_tokens = true
    require_manager_approval  = true
  }
}

variable "notification_channels" {
  description = "Configuration for different notification channels"
  type        = object({
    slack_channels = object({
      security_alerts    = string
      security_critical  = string
      security_monitoring = string
      security_leadership = string
    })
    teams_channels = object({
      security_operations = string
      incident_response   = string
    })
    email_distribution = object({
      security_team      = list(string)
      management_team    = list(string)
      compliance_team    = list(string)
    })
  })
  default = {
    slack_channels = {
      security_alerts     = "#security-alerts"
      security_critical   = "#security-critical"
      security_monitoring = "#security-monitoring"
      security_leadership = "#security-leadership"
    }
    teams_channels = {
      security_operations = "Security Operations"
      incident_response   = "Incident Response"
    }
    email_distribution = {
      security_team   = ["security-team@yourcompany.com"]
      management_team = ["security-manager@yourcompany.com"]
      compliance_team = ["compliance@yourcompany.com"]
    }
  }
}

variable "compliance_automation" {
  description = "Settings for compliance-related automation"
  type        = object({
    enable_soci_reporting     = bool
    enable_essential8_tracking = bool
    enable_ism_compliance     = bool
    enable_iso27001_auditing  = bool
  })
  default = {
    enable_soci_reporting      = true
    enable_essential8_tracking = true
    enable_ism_compliance      = true
    enable_iso27001_auditing   = true
  }
}

variable "integration_endpoints" {
  description = "External system integration endpoints"
  type        = object({
    itsm_webhook        = string
    threat_intel_api    = string
    external_siem_api   = string
    compliance_tool_api = string
  })
  default = {
    itsm_webhook        = ""
    threat_intel_api    = ""
    external_siem_api   = ""
    compliance_tool_api = ""
  }
}

variable "tags" {
  description = "Tags to apply to playbook resources"
  type        = map(string)
  default = {
    Purpose = "Automated Incident Response"
    Type    = "Playbook"
  }
}