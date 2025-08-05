variable "workspace_id" {
  description = "Log Analytics workspace ID for Sentinel"
  type        = string
}

variable "resource_group_name" {
  description = "Name of the resource group"
  type        = string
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

variable "tags" {
  description = "Tags to apply to resources"
  type        = map(string)
  default = {}
}