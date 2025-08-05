variable "resource_group_name" {
  description = "Name of the resource group"
  type        = string
}

variable "workspace_id" {
  description = "Log Analytics workspace ID for Sentinel"
  type        = string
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
  default     = {}
}