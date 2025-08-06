variable "sentinel_workspace_id" {
  description = "The resource ID of the Sentinel workspace"
  type        = string
}

variable "rule_name_prefix" {
  description = "Prefix for analytics rule names"
  type        = string
  default     = "HSO-"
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