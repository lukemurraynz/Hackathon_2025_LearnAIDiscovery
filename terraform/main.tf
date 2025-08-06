# Microsoft Sentinel Security Solution for HSO
# Simplified deployment for existing Sentinel workspaces

terraform {
  required_version = ">= 1.5.0"
  required_providers {
    azapi = {
      source  = "Azure/azapi"
      version = "~> 1.10"
    }
    azurerm = {
      source  = "hashicorp/azurerm"
      version = "~> 3.75"
    }
  }
}

# Analytics Rules Module
module "analytics_rules" {
  source = "./analytics-rules"
  
  sentinel_workspace_id = var.sentinel_workspace_id
  rule_name_prefix     = var.rule_name_prefix
  enable_d365_rules    = var.enable_d365_rules
  enable_power_platform_rules = var.enable_power_platform_rules
  enable_partner_rules = var.enable_partner_rules
}

# Hunting Queries Module
module "hunting_queries" {
  source = "./hunting-queries"
  
  sentinel_workspace_id = var.sentinel_workspace_id
  query_name_prefix    = var.query_name_prefix
}

# Workbooks Module
module "workbooks" {
  source = "./workbooks"
  
  sentinel_workspace_id = var.sentinel_workspace_id
  workbook_name_prefix = var.workbook_name_prefix
  resource_group_name  = var.resource_group_name
}

# Playbooks Module
module "playbooks" {
  source = "./playbooks"
  
  resource_group_name   = var.resource_group_name
  sentinel_workspace_id = var.sentinel_workspace_id
  playbook_name_prefix  = var.playbook_name_prefix
  notification_email    = var.notification_email
  location             = var.location
}