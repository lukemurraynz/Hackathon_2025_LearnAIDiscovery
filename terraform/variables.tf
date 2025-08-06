variable "sentinel_workspace_id" {
  description = "The resource ID of the existing Microsoft Sentinel workspace"
  type        = string
}

variable "resource_group_name" {
  description = "Name of the resource group containing the Sentinel workspace"
  type        = string
}

variable "location" {
  description = "Azure region for resource deployment"
  type        = string
  default     = "Australia East"
}

variable "rule_name_prefix" {
  description = "Prefix for analytics rule names"
  type        = string
  default     = "HSO-"
}

variable "query_name_prefix" {
  description = "Prefix for hunting query names"
  type        = string
  default     = "HSO-"
}

variable "workbook_name_prefix" {
  description = "Prefix for workbook names"
  type        = string
  default     = "HSO-"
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

variable "enable_d365_rules" {
  description = "Enable Dynamics 365 analytics rules"
  type        = bool
  default     = true
}

variable "enable_power_platform_rules" {
  description = "Enable Power Platform analytics rules"
  type        = bool
  default     = true
}

variable "enable_partner_rules" {
  description = "Enable partner-specific (CSP/delegated admin) analytics rules"
  type        = bool
  default     = true
}

variable "tags" {
  description = "Tags to be applied to all resources"
  type        = map(string)
  default = {
    Solution = "HSO-Sentinel-Security"
    Purpose  = "Microsoft-Partner-Security"
  }
}