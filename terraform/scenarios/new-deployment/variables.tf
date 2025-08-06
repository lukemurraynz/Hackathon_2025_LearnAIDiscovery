# New Deployment Variables

# Required Variables
variable "resource_group_name" {
  description = "Name of the resource group for Sentinel resources"
  type        = string
}

variable "location" {
  description = "Azure region for resources"
  type        = string
  default     = "Australia East"
}

variable "tenant_id" {
  description = "Azure Active Directory tenant ID"
  type        = string
}

variable "subscription_id" {
  description = "Azure subscription ID"
  type        = string
}

# Log Analytics Configuration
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

# Storage and Security
variable "storage_account_name" {
  description = "Name of the storage account for Sentinel data"
  type        = string
  validation {
    condition     = can(regex("^[a-z0-9]{3,24}$", var.storage_account_name))
    error_message = "Storage account name must be 3-24 characters long and contain only lowercase letters and numbers."
  }
}

variable "key_vault_name" {
  description = "Name of the Key Vault for secrets"
  type        = string
  validation {
    condition     = can(regex("^[a-zA-Z0-9-]{3,24}$", var.key_vault_name))
    error_message = "Key Vault name must be 3-24 characters long and contain only alphanumeric characters and hyphens."
  }
}

variable "key_vault_admin_object_id" {
  description = "Object ID of the Key Vault administrator"
  type        = string
}

# Automation and Monitoring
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

# Data Connector Configuration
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
  default     = false
}

# Analytics Rules Configuration
variable "enable_entra_id_rules" {
  description = "Enable Entra ID analytics rules"
  type        = bool
  default     = true
}

variable "enable_dynamics365_rules" {
  description = "Enable Dynamics 365 analytics rules"
  type        = bool
  default     = false
}

variable "enable_office365_rules" {
  description = "Enable Office 365 analytics rules"
  type        = bool
  default     = true
}

# UEBA Configuration
variable "ueba_data_sources" {
  description = "Data sources for User and Entity Behavior Analytics"
  type        = list(string)
  default     = ["AuditLogs", "AzureActivity", "SecurityEvent", "SigninLogs"]
}

# Cost Management
variable "monthly_budget_amount" {
  description = "Monthly budget amount for cost monitoring"
  type        = number
  default     = 1000
}

variable "budget_notification_emails" {
  description = "Email addresses for budget notifications"
  type        = list(string)
  default     = []
}

# Tagging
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

# Advanced Configuration
variable "enable_advanced_threat_protection" {
  description = "Enable advanced threat protection features"
  type        = bool
  default     = true
}

variable "enable_compliance_monitoring" {
  description = "Enable compliance monitoring and reporting"
  type        = bool
  default     = true
}

variable "enable_automated_response" {
  description = "Enable automated response playbooks"
  type        = bool
  default     = true
}

variable "apac_compliance_mode" {
  description = "Enable APAC-specific compliance and monitoring features"
  type        = bool
  default     = true
}

variable "data_residency_region" {
  description = "Data residency region for compliance (au, nz, sg)"
  type        = string
  default     = "au"
  validation {
    condition     = contains(["au", "nz", "sg", "apac"], var.data_residency_region)
    error_message = "Data residency region must be one of: au, nz, sg, apac."
  }
}

# Environment-specific Configuration
variable "environment" {
  description = "Environment name (dev, test, prod)"
  type        = string
  default     = "prod"
  validation {
    condition     = contains(["dev", "test", "staging", "prod"], var.environment)
    error_message = "Environment must be one of: dev, test, staging, prod."
  }
}

variable "business_hours_timezone" {
  description = "Business hours timezone for alert routing"
  type        = string
  default     = "AUS Eastern Standard Time"
}

variable "incident_severity_mapping" {
  description = "Custom incident severity mapping"
  type        = map(string)
  default = {
    "Critical" = "P1"
    "High"     = "P2"
    "Medium"   = "P3"
    "Low"      = "P4"
  }
}