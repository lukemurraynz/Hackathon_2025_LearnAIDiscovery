variable "existing_resource_group_name" {
  description = "Name of the existing resource group containing Sentinel"
  type        = string
}

variable "existing_log_analytics_workspace_name" {
  description = "Name of the existing Log Analytics workspace with Sentinel"
  type        = string
}

variable "tenant_id" {
  description = "Azure Active Directory tenant ID"
  type        = string
}

variable "configure_entra_id_connector" {
  description = "Configure additional Entra ID connector for HSO"
  type        = bool
  default     = true
}

variable "configure_dynamics365_connector" {
  description = "Configure Dynamics 365 connector for HSO"
  type        = bool
  default     = true
}

variable "enhance_ueba" {
  description = "Enhance UEBA configuration"
  type        = bool
  default     = true
}

variable "enhance_entity_analytics" {
  description = "Enhance Entity Analytics configuration"
  type        = bool
  default     = true
}

variable "ueba_data_sources" {
  description = "Data sources for enhanced User and Entity Behavior Analytics"
  type        = list(string)
  default     = [
    "AuditLogs", 
    "AzureActivity", 
    "SecurityEvent", 
    "SigninLogs",
    "OfficeActivity",
    "ThreatIntelligenceIndicator"
  ]
}

variable "create_additional_storage" {
  description = "Create additional storage account for HSO-specific data"
  type        = bool
  default     = false
}

variable "storage_account_name" {
  description = "Name of the additional storage account (if created)"
  type        = string
  default     = ""
}

variable "create_additional_key_vault" {
  description = "Create additional Key Vault for HSO-specific secrets"
  type        = bool
  default     = false
}

variable "key_vault_name" {
  description = "Name of the additional Key Vault (if created)"
  type        = string
  default     = ""
}

variable "key_vault_admin_object_id" {
  description = "Object ID of the Key Vault administrator"
  type        = string
  default     = ""
}

variable "create_additional_managed_identity" {
  description = "Create additional managed identity for HSO-specific operations"
  type        = bool
  default     = false
}

variable "managed_identity_name" {
  description = "Name of the additional managed identity (if created)"
  type        = string
  default     = ""
}

variable "existing_managed_identity_id" {
  description = "ID of existing managed identity to use (if not creating new one)"
  type        = string
  default     = ""
}

variable "existing_key_vault_id" {
  description = "ID of existing Key Vault to use (if not creating new one)"
  type        = string
  default     = ""
}

variable "enable_entra_id_rules" {
  description = "Enable HSO-specific Entra ID analytics rules"
  type        = bool
  default     = true
}

variable "enable_dynamics365_rules" {
  description = "Enable HSO-specific Dynamics 365 analytics rules"
  type        = bool
  default     = true
}

variable "enable_office365_rules" {
  description = "Enable HSO-specific Office 365 analytics rules"
  type        = bool
  default     = true
}

variable "hso_threat_indicators_csv" {
  description = "CSV content for HSO threat indicators watchlist"
  type        = string
  default     = "indicator,type,description\nexample.malicious.com,domain,HSO identified malicious domain\n192.168.1.100,ip,HSO identified suspicious IP"
}

variable "hso_threat_indicators" {
  description = "List of HSO-specific threat intelligence indicators"
  type        = list(object({
    displayName = string
    description = string
    pattern     = string
    patternType = string
    malwareFamilyNames = optional(list(string))
    killChainPhases = optional(list(object({
      killChainName = string
      phaseName     = string
    })))
    confidence = optional(number)
    severity   = optional(string)
  }))
  default = [
    {
      displayName = "HSO Malicious Domain Pattern"
      description = "Domain pattern identified by HSO threat intelligence"
      pattern     = "[domain-name:value = 'malicious-domain.example.com']"
      patternType = "stix"
      confidence  = 85
      severity    = "High"
      killChainPhases = [
        {
          killChainName = "mitre-attack"
          phaseName     = "command-and-control"
        }
      ]
    }
  ]
}

variable "tags" {
  description = "Tags to apply to HSO-specific resources"
  type        = map(string)
  default = {
    Environment = "Production"
    Project     = "HSO-Sentinel-Extension"
    Owner       = "Security-Team"
    Compliance  = "SOCI-Essential8-ISM-ISO27001"
    Scenario    = "Existing-Instance"
  }
}