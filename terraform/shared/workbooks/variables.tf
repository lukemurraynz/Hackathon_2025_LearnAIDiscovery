variable "sentinel_workspace_id" {
  description = "ID of the Microsoft Sentinel workspace"
  type        = string
}

variable "log_analytics_workspace_id" {
  description = "ID of the Log Analytics workspace"
  type        = string
}

variable "resource_group_name" {
  description = "Name of the resource group"
  type        = string
}

variable "location" {
  description = "Azure region for workbook resources"
  type        = string
}

variable "workbook_name_prefix" {
  description = "Prefix for workbook names"
  type        = string
  default     = ""
}

variable "enable_security_overview_workbook" {
  description = "Enable HSO Security Overview workbook"
  type        = bool
  default     = true
}

variable "enable_entra_id_workbook" {
  description = "Enable Entra ID detailed analysis workbook"
  type        = bool
  default     = true
}

variable "enable_dynamics365_workbook" {
  description = "Enable Dynamics 365 security workbook"
  type        = bool
  default     = true
}

variable "enable_compliance_workbook" {
  description = "Enable compliance dashboard workbook"
  type        = bool
  default     = true
}

variable "workbook_category" {
  description = "Category for the workbooks"
  type        = string
  default     = "security"
}

variable "default_time_range_hours" {
  description = "Default time range for workbook queries in hours"
  type        = number
  default     = 24
  validation {
    condition     = var.default_time_range_hours >= 1 && var.default_time_range_hours <= 168
    error_message = "Default time range must be between 1 and 168 hours (7 days)."
  }
}

variable "enable_advanced_visualizations" {
  description = "Enable advanced visualizations in workbooks"
  type        = bool
  default     = true
}

variable "enable_compliance_controls" {
  description = "Enable compliance-specific controls and visualizations"
  type        = bool
  default     = true
}

variable "apac_focus_enabled" {
  description = "Enable APAC-specific visualizations and filters"
  type        = bool
  default     = true
}

variable "custom_workbook_tags" {
  description = "Additional tags for workbook resources"
  type        = map(string)
  default = {
    Purpose = "HSO Security Monitoring"
    Type    = "Workbook"
  }
}