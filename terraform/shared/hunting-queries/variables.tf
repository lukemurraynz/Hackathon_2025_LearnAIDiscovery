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

variable "query_name_prefix" {
  description = "Prefix for hunting query names"
  type        = string
  default     = ""
}

variable "enable_advanced_hunting" {
  description = "Enable advanced hunting queries (may require more resources)"
  type        = bool
  default     = true
}

variable "hunting_time_range_days" {
  description = "Default time range for hunting queries in days"
  type        = number
  default     = 7
  validation {
    condition     = var.hunting_time_range_days >= 1 && var.hunting_time_range_days <= 90
    error_message = "Hunting time range must be between 1 and 90 days."
  }
}

variable "baseline_period_days" {
  description = "Baseline period for behavioral analysis in days"
  type        = number
  default     = 30
  validation {
    condition     = var.baseline_period_days >= 7 && var.baseline_period_days <= 365
    error_message = "Baseline period must be between 7 and 365 days."
  }
}

variable "correlation_window_hours" {
  description = "Time window for correlating related events in hours"
  type        = number
  default     = 4
  validation {
    condition     = var.correlation_window_hours >= 1 && var.correlation_window_hours <= 24
    error_message = "Correlation window must be between 1 and 24 hours."
  }
}

variable "threat_score_threshold" {
  description = "Minimum threat score threshold for hunting alerts"
  type        = number
  default     = 50
  validation {
    condition     = var.threat_score_threshold >= 0 && var.threat_score_threshold <= 100
    error_message = "Threat score threshold must be between 0 and 100."
  }
}

variable "enable_entra_id_hunting" {
  description = "Enable Entra ID hunting queries"
  type        = bool
  default     = true
}

variable "enable_dynamics365_hunting" {
  description = "Enable Dynamics 365 hunting queries"
  type        = bool
  default     = true
}

variable "enable_cross_platform_hunting" {
  description = "Enable cross-platform correlation hunting queries"
  type        = bool
  default     = true
}

variable "privileged_roles_list" {
  description = "List of privileged roles to monitor in hunting queries"
  type        = list(string)
  default = [
    "Global Administrator",
    "Privileged Role Administrator", 
    "Security Administrator",
    "Conditional Access Administrator",
    "Exchange Administrator",
    "SharePoint Administrator",
    "User Administrator",
    "Application Administrator",
    "Cloud Application Administrator",
    "Authentication Administrator",
    "Privileged Authentication Administrator"
  ]
}

variable "critical_d365_entities" {
  description = "List of critical Dynamics 365 entities to monitor"
  type        = list(string)
  default = [
    "account",
    "contact", 
    "opportunity",
    "lead",
    "systemuser",
    "team",
    "role",
    "businessunit",
    "workflow",
    "businessprocess",
    "plugin",
    "solution"
  ]
}

variable "apac_countries_focus" {
  description = "APAC countries to focus hunting queries on"
  type        = list(string)
  default = [
    "Australia",
    "New Zealand", 
    "Singapore",
    "Malaysia",
    "Philippines",
    "Thailand",
    "Indonesia",
    "Vietnam",
    "Japan",
    "South Korea"
  ]
}

variable "suspicious_ip_watchlist" {
  description = "Name of the watchlist containing suspicious IPs"
  type        = string
  default     = "HSO-SuspiciousIPs"
}

variable "threat_intelligence_indicators" {
  description = "Enable threat intelligence indicators in hunting queries"
  type        = bool
  default     = true
}

variable "behavioral_analytics_enabled" {
  description = "Enable behavioral analytics in hunting queries"
  type        = bool
  default     = true
}