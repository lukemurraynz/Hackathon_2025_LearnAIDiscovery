variable "resource_group_name" {
  description = "Name of the resource group for Sentinel resources"
  type        = string
}

variable "location" {
  description = "Azure region for resources"
  type        = string
  default     = "Australia East"
}

variable "log_analytics_workspace_name" {
  description = "Name of the Log Analytics workspace"
  type        = string
}

variable "log_analytics_sku" {
  description = "SKU for Log Analytics workspace"
  type        = string
  default     = "PerGB2018"
  validation {
    condition     = contains(["Free", "Standalone", "PerNode", "PerGB2018"], var.log_analytics_sku)
    error_message = "The log_analytics_sku must be one of: Free, Standalone, PerNode, PerGB2018."
  }
}

variable "log_retention_days" {
  description = "Log retention period in days"
  type        = number
  default     = 90
  validation {
    condition     = var.log_retention_days >= 30 && var.log_retention_days <= 730
    error_message = "Log retention must be between 30 and 730 days."
  }
}

variable "daily_quota_gb" {
  description = "Daily quota for Log Analytics workspace in GB"
  type        = number
  default     = 10
}

variable "tenant_id" {
  description = "Azure Active Directory tenant ID"
  type        = string
}

variable "subscription_id" {
  description = "Azure subscription ID"
  type        = string
}

variable "storage_account_name" {
  description = "Name of the storage account for Sentinel data"
  type        = string
}

variable "key_vault_name" {
  description = "Name of the Key Vault for secrets"
  type        = string
}

variable "key_vault_admin_object_id" {
  description = "Object ID of the Key Vault administrator"
  type        = string
}

variable "automation_account_name" {
  description = "Name of the Automation Account for playbooks"
  type        = string
}

variable "managed_identity_name" {
  description = "Name of the managed identity for Sentinel"
  type        = string
}

variable "application_insights_name" {
  description = "Name of the Application Insights instance"
  type        = string
}

variable "enable_office365_exchange" {
  description = "Enable Office 365 Exchange connector"
  type        = bool
  default     = true
}

variable "enable_office365_sharepoint" {
  description = "Enable Office 365 SharePoint connector"
  type        = bool
  default     = true
}

variable "enable_office365_teams" {
  description = "Enable Office 365 Teams connector"
  type        = bool
  default     = true
}

variable "enable_dynamics365_connector" {
  description = "Enable Dynamics 365 connector"
  type        = bool
  default     = true
}

variable "ueba_data_sources" {
  description = "Data sources for User and Entity Behavior Analytics"
  type        = list(string)
  default     = ["AuditLogs", "AzureActivity", "SecurityEvent", "SigninLogs"]
}

variable "enable_entra_id_rules" {
  description = "Enable Entra ID analytics rules"
  type        = bool
  default     = true
}

variable "enable_dynamics365_rules" {
  description = "Enable Dynamics 365 analytics rules"
  type        = bool
  default     = true
}

variable "enable_office365_rules" {
  description = "Enable Office 365 analytics rules"
  type        = bool
  default     = true
}

variable "tags" {
  description = "Tags to apply to all resources"
  type        = map(string)
  default = {
    Environment = "Production"
    Project     = "HSO-Sentinel"
    Owner       = "Security-Team"
    Compliance  = "SOCI-Essential8-ISM-ISO27001"
  }
}