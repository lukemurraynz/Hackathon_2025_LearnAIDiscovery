variable "sentinel_workspace_id" {
  description = "The resource ID of the Sentinel workspace"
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
  default     = "HSO-"
}

variable "tags" {
  description = "Tags to be applied to workbook resources"
  type        = map(string)
  default = {
    Purpose = "HSO-Security-Monitoring"
    Type    = "Workbook"
  }
}