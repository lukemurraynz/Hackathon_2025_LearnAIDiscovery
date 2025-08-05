variable "environment" {
  description = "Environment name (e.g., prod, staging, dev)"
  type        = string
  default     = "prod"
}

variable "location" {
  description = "Azure region for deployment"
  type        = string
  default     = "East US"
}

variable "resource_group_name" {
  description = "Name of the resource group"
  type        = string
}

variable "log_analytics_workspace_name" {
  description = "Name of the Log Analytics workspace"
  type        = string
}

variable "workspace_sku" {
  description = "SKU of the Log Analytics workspace"
  type        = string
  default     = "PerGB2018"
}

variable "retention_in_days" {
  description = "Log retention in days"
  type        = number
  default     = 90
  
  validation {
    condition     = var.retention_in_days >= 30 && var.retention_in_days <= 730
    error_message = "Retention period must be between 30 and 730 days."
  }
}

variable "enable_data_connectors" {
  description = "Enable default data connectors"
  type        = bool
  default     = true
}

variable "enable_ueba" {
  description = "Enable User and Entity Behavior Analytics"
  type        = bool
  default     = true
}

variable "enable_entra_id_rules" {
  description = "Enable Entra ID specific analytics rules"
  type        = bool
  default     = true
}

variable "enable_dynamics365_rules" {
  description = "Enable Dynamics 365 specific analytics rules"
  type        = bool
  default     = true
}

variable "enable_owasp_rules" {
  description = "Enable OWASP Top 10 related rules"
  type        = bool
  default     = true
}

variable "sentinel_admins" {
  description = "List of users/groups to be assigned Sentinel Admin role"
  type        = list(string)
  default     = []
}

variable "sentinel_contributors" {
  description = "List of users/groups to be assigned Sentinel Contributor role"
  type        = list(string)
  default     = []
}

variable "sentinel_readers" {
  description = "List of users/groups to be assigned Sentinel Reader role"
  type        = list(string)
  default     = []
}

variable "security_operators" {
  description = "List of users/groups to be assigned Security Operator role"
  type        = list(string)
  default     = []
}

variable "tags" {
  description = "Tags to apply to resources"
  type        = map(string)
  default = {
    Environment = "Production"
    Purpose     = "Security"
    Owner       = "HSO"
  }
}