# Microsoft Sentinel Module
# This module deploys Microsoft Sentinel on an existing or new Log Analytics workspace

variable "resource_group_name" {
  description = "Name of the resource group"
  type        = string
}

variable "location" {
  description = "Azure region for deployment"
  type        = string
  default     = "East US"
}

variable "log_analytics_workspace_name" {
  description = "Name of the Log Analytics workspace"
  type        = string
}

variable "existing_workspace_id" {
  description = "Resource ID of existing Log Analytics workspace (optional)"
  type        = string
  default     = null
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