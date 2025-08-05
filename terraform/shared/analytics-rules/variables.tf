variable "sentinel_workspace_id" {
  description = "ID of the Microsoft Sentinel workspace"
  type        = string
}

variable "log_analytics_workspace_name" {
  description = "Name of the Log Analytics workspace"
  type        = string
}

variable "resource_group_name" {
  description = "Name of the resource group"
  type        = string
}

variable "rule_name_prefix" {
  description = "Prefix for analytics rule names"
  type        = string
  default     = ""
}

variable "enable_entra_id_rules" {
  description = "Enable Entra ID analytics rules"
  type        = bool
  default     = true
}

variable "enable_dynamics365_rules" {
  description = "Enable Dynamics 365 analytics rules"
  type        = bool
  default     = true
}

variable "enable_office365_rules" {
  description = "Enable Office 365 analytics rules"
  type        = bool
  default     = true
}

variable "custom_threshold_signin_risk" {
  description = "Custom threshold for sign-in risk level detection"
  type        = string
  default     = "medium"
  validation {
    condition     = contains(["low", "medium", "high"], var.custom_threshold_signin_risk)
    error_message = "Threshold must be one of: low, medium, high."
  }
}

variable "custom_threshold_export_count" {
  description = "Custom threshold for export count in data exfiltration detection"
  type        = number
  default     = 10
}

variable "custom_threshold_privilege_changes" {
  description = "Custom threshold for privilege changes detection"
  type        = number
  default     = 3
}

variable "custom_threshold_activity_count" {
  description = "Custom threshold for O365 activity count detection"
  type        = number
  default     = 20
}

variable "apac_countries_allowlist" {
  description = "List of APAC countries to allow (others will trigger alerts)"
  type        = list(string)
  default     = ["Australia", "New Zealand", "Singapore", "Malaysia", "Philippines", "Thailand", "Indonesia", "Vietnam"]
}

variable "enable_high_severity_rules" {
  description = "Enable high severity rules (may generate more alerts)"
  type        = bool
  default     = true
}

variable "enable_medium_severity_rules" {
  description = "Enable medium severity rules"
  type        = bool
  default     = true
}

variable "enable_low_severity_rules" {
  description = "Enable low severity rules"
  type        = bool
  default     = false
}

variable "incident_grouping_enabled" {
  description = "Enable incident grouping for analytics rules"
  type        = bool
  default     = true
}

variable "incident_grouping_lookback_duration" {
  description = "Lookback duration for incident grouping"
  type        = string
  default     = "PT5H"
}

variable "suppression_duration" {
  description = "Default suppression duration for analytics rules"
  type        = string
  default     = "PT1H"
}

variable "query_frequency" {
  description = "Default query frequency for analytics rules"
  type        = string
  default     = "PT1H"
}

variable "query_period" {
  description = "Default query period for analytics rules"
  type        = string
  default     = "PT1H"
}