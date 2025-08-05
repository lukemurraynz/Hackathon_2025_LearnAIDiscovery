variable "environment" {
  description = "Environment name (e.g., prod, staging, dev)"
  type        = string
  default     = "prod"
}

variable "existing_resource_group_name" {
  description = "Name of the existing resource group containing Sentinel"
  type        = string
}

variable "existing_workspace_name" {
  description = "Name of the existing Log Analytics workspace"
  type        = string
}

variable "enable_additional_connectors" {
  description = "Enable additional data connectors"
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

variable "create_automation_storage" {
  description = "Create additional storage account for automation"
  type        = bool
  default     = false
}

variable "create_automation_keyvault" {
  description = "Create additional Key Vault for automation secrets"
  type        = bool
  default     = false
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