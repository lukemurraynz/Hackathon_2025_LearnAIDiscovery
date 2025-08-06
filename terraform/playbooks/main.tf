# Automated Playbooks Module for HSO Microsoft Sentinel Security Solution
# Simplified playbooks for essential incident response scenarios

terraform {
  required_providers {
    azurerm = {
      source  = "hashicorp/azurerm"
      version = "~> 3.80"
    }
  }
}

# Data source for current client configuration
data "azurerm_client_config" "current" {}

# Managed Identity for Playbooks
resource "azurerm_user_assigned_identity" "playbook_identity" {
  name                = "${var.playbook_name_prefix}PlaybookIdentity"
  location            = var.location
  resource_group_name = var.resource_group_name

  tags = var.tags
}

# D365 High-Priority Incident Response Playbook
resource "azurerm_logic_app_workflow" "d365_incident_response" {
  name                = "${var.playbook_name_prefix}D365-IncidentResponse"
  location            = var.location
  resource_group_name = var.resource_group_name

  identity {
    type = "UserAssigned"
    identity_ids = [azurerm_user_assigned_identity.playbook_identity.id]
  }

  tags = var.tags
}

# Power Platform Data Protection Playbook
resource "azurerm_logic_app_workflow" "power_platform_data_protection" {
  name                = "${var.playbook_name_prefix}PowerPlatform-DataProtection"
  location            = var.location
  resource_group_name = var.resource_group_name

  identity {
    type = "UserAssigned"
    identity_ids = [azurerm_user_assigned_identity.playbook_identity.id]
  }

  tags = var.tags
}

# Partner Access Alert Playbook
resource "azurerm_logic_app_workflow" "partner_access_alert" {
  name                = "${var.playbook_name_prefix}Partner-AccessAlert"
  location            = var.location
  resource_group_name = var.resource_group_name

  identity {
    type = "UserAssigned"
    identity_ids = [azurerm_user_assigned_identity.playbook_identity.id]
  }

  tags = var.tags
}
            connection = {
              name = "@parameters('$connections')['azuresentinel']['connectionId']"
            }
          }
          path = "/incident-creation"
        }
      }
    }
    actions = {
      "Initialize_Incident_Variables" = {
        runAfter = {}
        type = "InitializeVariable"
        inputs = {
          variables = [
            {
              name = "IncidentId"
              type = "string"
              value = "@triggerBody()?['object']?['id']"
            },
            {
              name = "IncidentTitle" 
              type = "string"
              value = "@triggerBody()?['object']?['properties']?['title']"
            },
            {
              name = "UserPrincipalName"
              type = "string"
              value = "@triggerBody()?['object']?['properties']?['relatedAnalyticRuleIds']"
            }
          ]
        }
      }
      "Check_Incident_Severity" = {
        runAfter = {
          "Initialize_Incident_Variables" = ["Succeeded"]
        }
        type = "Switch"
        expression = "@triggerBody()?['object']?['properties']?['severity']"
        cases = {
          "High_Severity" = {
            case = "High"
            actions = {
              "Disable_User_Account" = {
                type = "Http"
                inputs = {
                  method = "PATCH"
                  uri = "https://graph.microsoft.com/v1.0/users/@{variables('UserPrincipalName')}"
                  headers = {
                    "Content-Type" = "application/json"
                  }
                  body = {
                    accountEnabled = false
                  }
                  authentication = {
                    type = "ManagedServiceIdentity"
                    audience = "https://graph.microsoft.com"
                  }
                }
              }
              "Send_High_Priority_Notification" = {
                runAfter = {
                  "Disable_User_Account" = ["Succeeded"]
                }
                type = "Http"
                inputs = {
                  method = "POST"
                  uri = "https://hooks.slack.com/services/YOUR/SLACK/WEBHOOK"
                  headers = {
                    "Content-Type" = "application/json"
                  }
                  body = {
                    text = "🚨 HIGH SEVERITY: Suspicious Entra ID sign-in detected and user @{variables('UserPrincipalName')} has been disabled. Incident: @{variables('IncidentTitle')}"
                    channel = "#security-alerts"
                  }
                }
              }
            }
          }
          "Medium_Severity" = {
            case = "Medium"
            actions = {
              "Force_MFA_Registration" = {
                type = "Http"
                inputs = {
                  method = "POST"
                  uri = "https://graph.microsoft.com/v1.0/users/@{variables('UserPrincipalName')}/authentication/methods"
                  headers = {
                    "Content-Type" = "application/json"
                  }
                  body = {
                    "@odata.type" = "#microsoft.graph.passwordAuthenticationMethod"
                    password = "@{guid()}"
                  }
                  authentication = {
                    type = "ManagedServiceIdentity"
                    audience = "https://graph.microsoft.com"
                  }
                }
              }
              "Send_Medium_Priority_Notification" = {
                runAfter = {
                  "Force_MFA_Registration" = ["Succeeded"]
                }
                type = "Http"
                inputs = {
                  method = "POST"
                  uri = "https://hooks.slack.com/services/YOUR/SLACK/WEBHOOK"
                  headers = {
                    "Content-Type" = "application/json"
                  }
                  body = {
                    text = "⚠️ MEDIUM SEVERITY: Suspicious sign-in for @{variables('UserPrincipalName')}. MFA reset required. Incident: @{variables('IncidentTitle')}"
                    channel = "#security-alerts"
                  }
                }
              }
            }
          }
        }
        default = {
          actions = {
            "Send_Low_Priority_Notification" = {
              type = "Http"
              inputs = {
                method = "POST"
                uri = "https://hooks.slack.com/services/YOUR/SLACK/WEBHOOK"
                headers = {
                  "Content-Type" = "application/json"
                }
                body = {
                  text = "ℹ️ Suspicious sign-in detected for @{variables('UserPrincipalName')}. Manual review required. Incident: @{variables('IncidentTitle')}"
                  channel = "#security-monitoring"
                }
              }
            }
          }
        }
      }
      "Update_Incident_With_Actions" = {
        runAfter = {
          "Check_Incident_Severity" = ["Succeeded"]
        }
        type = "Http"
        inputs = {
          method = "PUT"
          uri = "https://management.azure.com/subscriptions/@{triggerBody()?['workspaceInfo']?['SubscriptionId']}/resourceGroups/@{triggerBody()?['workspaceInfo']?['ResourceGroupName']}/providers/Microsoft.OperationalInsights/workspaces/@{triggerBody()?['workspaceInfo']?['WorkspaceName']}/providers/Microsoft.SecurityInsights/incidents/@{variables('IncidentId')}"
          headers = {
            "Content-Type" = "application/json"
          }
          body = {
            properties = {
              status = "Active"
              severity = "@triggerBody()?['object']?['properties']?['severity']"
              owner = {
                email = "security-team@yourcompany.com"
                assignedTo = "HSO Automated Response"
                userPrincipalName = "hso-security@yourcompany.com"
              }
              labels = [
                {
                  labelName = "AutomatedResponse"
                  labelType = "User"
                },
                {
                  labelName = "EntraID"
                  labelType = "System"
                }
              ]
            }
          }
          authentication = {
            type = "ManagedServiceIdentity"
            audience = "https://management.azure.com"
          }
        }
      }
    }
    outputs = {}
  })

  tags = merge(var.tags, {
    Purpose = "Automated Incident Response"
    Type    = "Playbook"
    Scenario = "Entra ID Suspicious Sign-in"
  })
}

# Dynamics 365 Data Exfiltration Response Playbook
resource "azurerm_logic_app_workflow" "dynamics365_data_protection" {
  name                = "${var.playbook_name_prefix}Dynamics365-DataExfiltration-Response"
  location            = var.location
  resource_group_name = var.resource_group_name

  workflow_schema     = "https://schema.management.azure.com/providers/Microsoft.Logic/schemas/2016-06-01/workflowdefinition.json#"
  workflow_version    = "1.0.0.0"
  
  identity {
    type = "UserAssigned"
    identity_ids = [var.managed_identity_id]
  }

  definition = jsonencode({
    "$schema" = "https://schema.management.azure.com/providers/Microsoft.Logic/schemas/2016-06-01/workflowdefinition.json#"
    contentVersion = "1.0.0.0"
    parameters = {
      "$connections" = {
        defaultValue = {}
        type = "Object"
      }
    }
    triggers = {
      "Microsoft_Sentinel_incident" = {
        type = "ApiConnectionWebhook"
        inputs = {
          body = {
            callback_url = "@{listCallbackUrl()}"
          }
          host = {
            connection = {
              name = "@parameters('$connections')['azuresentinel']['connectionId']"
            }
          }
          path = "/incident-creation"
        }
      }
    }
    actions = {
      "Parse_Incident_Details" = {
        runAfter = {}
        type = "ParseJson"
        inputs = {
          content = "@triggerBody()"
          schema = {
            type = "object"
            properties = {
              object = {
                type = "object"
                properties = {
                  id = { type = "string" }
                  properties = {
                    type = "object"
                    properties = {
                      title = { type = "string" }
                      severity = { type = "string" }
                      entities = { type = "array" }
                    }
                  }
                }
              }
            }
          }
        }
      }
      "Extract_User_Entity" = {
        runAfter = {
          "Parse_Incident_Details" = ["Succeeded"]
        }
        type = "Compose"
        inputs = "@first(where(body('Parse_Incident_Details')?['object']?['properties']?['entities'], item => item['kind'] == 'Account'))"
      }
      "Block_User_Export_Permissions" = {
        runAfter = {
          "Extract_User_Entity" = ["Succeeded"]
        }
        type = "Http"
        inputs = {
          method = "POST"
          uri = "https://yourorg.api.crm6.dynamics.com/api/data/v9.0/systemusers(@{outputs('Extract_User_Entity')?['name']})/Microsoft.Dynamics.CRM.SetState"
          headers = {
            "Content-Type" = "application/json"
            "OData-MaxVersion" = "4.0"
            "OData-Version" = "4.0"
          }
          body = {
            state = 1,
            status = 2
          }
          authentication = {
            type = "ManagedServiceIdentity"
            audience = "https://yourorg.api.crm6.dynamics.com"
          }
        }
      }
      "Send_Critical_Alert" = {
        runAfter = {
          "Block_User_Export_Permissions" = ["Succeeded"]
        }
        type = "Http"
        inputs = {
          method = "POST"
          uri = "https://hooks.slack.com/services/YOUR/SLACK/WEBHOOK"
          headers = {
            "Content-Type" = "application/json"
          }
          body = {
            text = "🚨 CRITICAL: D365 Data Exfiltration detected! User @{outputs('Extract_User_Entity')?['name']} has been blocked. Immediate investigation required!"
            channel = "#security-critical"
          }
        }
      }
      "Create_Investigation_Task" = {
        runAfter = {
          "Send_Critical_Alert" = ["Succeeded"]
        }
        type = "Http"
        inputs = {
          method = "POST"
          uri = "https://graph.microsoft.com/v1.0/planner/tasks"
          headers = {
            "Content-Type" = "application/json"
          }
          body = {
            planId = "YOUR_SECURITY_PLAN_ID"
            title = "Investigate D365 Data Exfiltration - @{outputs('Extract_User_Entity')?['name']}"
            details = {
              description = "High priority investigation required for potential data exfiltration from Dynamics 365. User has been temporarily blocked."
            }
            priority = 1
            dueDateTime = "@{addDays(utcNow(), 1)}"
          }
          authentication = {
            type = "ManagedServiceIdentity"
            audience = "https://graph.microsoft.com"
          }
        }
      }
    }
  })

  tags = merge(var.tags, {
    Purpose = "Data Protection Response"
    Type    = "Playbook"
    Scenario = "Dynamics 365 Data Exfiltration"
  })
}

# Cross-Platform Correlation Response Playbook
resource "azurerm_logic_app_workflow" "cross_platform_investigation" {
  name                = "${var.playbook_name_prefix}CrossPlatform-Investigation"
  location            = var.location
  resource_group_name = var.resource_group_name

  workflow_schema     = "https://schema.management.azure.com/providers/Microsoft.Logic/schemas/2016-06-01/workflowdefinition.json#"
  workflow_version    = "1.0.0.0"
  
  identity {
    type = "UserAssigned"
    identity_ids = [var.managed_identity_id]
  }

  definition = jsonencode({
    "$schema" = "https://schema.management.azure.com/providers/Microsoft.Logic/schemas/2016-06-01/workflowdefinition.json#"
    contentVersion = "1.0.0.0"
    parameters = {
      "$connections" = {
        defaultValue = {}
        type = "Object"
      }
    }
    triggers = {
      "Microsoft_Sentinel_incident" = {
        type = "ApiConnectionWebhook"
        inputs = {
          body = {
            callback_url = "@{listCallbackUrl()}"
          }
          host = {
            connection = {
              name = "@parameters('$connections')['azuresentinel']['connectionId']"
            }
          }
          path = "/incident-creation"
        }
      }
    }
    actions = {
      "Check_Threat_Score" = {
        runAfter = {}
        type = "Condition"
        expression = {
          and = [
            {
              greater = [
                "@triggerBody()?['object']?['properties']?['customDetails']?['ThreatScore']",
                80
              ]
            }
          ]
        }
        actions = {
          "Isolate_User_Sessions" = {
            type = "Http"
            inputs = {
              method = "POST"
              uri = "https://graph.microsoft.com/v1.0/users/@{triggerBody()?['object']?['properties']?['customDetails']?['UserPrincipalName']}/revokeSignInSessions"
              authentication = {
                type = "ManagedServiceIdentity"
                audience = "https://graph.microsoft.com"
              }
            }
          }
          "Create_Security_Incident" = {
            runAfter = {
              "Isolate_User_Sessions" = ["Succeeded"]
            }
            type = "Http"
            inputs = {
              method = "POST"
              uri = "https://graph.microsoft.com/v1.0/security/incidents"
              headers = {
                "Content-Type" = "application/json"
              }
              body = {
                displayName = "Cross-Platform Attack Chain Detected"
                description = "High-confidence cross-platform attack detected involving Entra ID privilege escalation and D365 data access"
                severity = "high"
                status = "active"
                assignedTo = "security-team@yourcompany.com"
                tags = ["CrossPlatform", "HSO", "AutoDetected"]
              }
              authentication = {
                type = "ManagedServiceIdentity"
                audience = "https://graph.microsoft.com"
              }
            }
          }
        }
        else = {
          actions = {
            "Create_Investigation_Note" = {
              type = "Http"
              inputs = {
                method = "POST"
                uri = "https://management.azure.com/subscriptions/@{triggerBody()?['workspaceInfo']?['SubscriptionId']}/resourceGroups/@{triggerBody()?['workspaceInfo']?['ResourceGroupName']}/providers/Microsoft.OperationalInsights/workspaces/@{triggerBody()?['workspaceInfo']?['WorkspaceName']}/providers/Microsoft.SecurityInsights/incidents/@{triggerBody()?['object']?['id']}/comments"
                headers = {
                  "Content-Type" = "application/json"
                }
                body = {
                  properties = {
                    message = "Cross-platform correlation detected with medium confidence. Manual review recommended."
                  }
                }
                authentication = {
                  type = "ManagedServiceIdentity"
                  audience = "https://management.azure.com"
                }
              }
            }
          }
        }
      }
    }
  })

  tags = merge(var.tags, {
    Purpose = "Cross-Platform Investigation"
    Type    = "Playbook"
    Scenario = "Multi-Platform Attack Chain"
  })
}

# Notification and Escalation Playbook
resource "azurerm_logic_app_workflow" "notification_escalation" {
  name                = "${var.playbook_name_prefix}Notification-Escalation"
  location            = var.location
  resource_group_name = var.resource_group_name

  workflow_schema     = "https://schema.management.azure.com/providers/Microsoft.Logic/schemas/2016-06-01/workflowdefinition.json#"
  workflow_version    = "1.0.0.0"
  
  identity {
    type = "UserAssigned"
    identity_ids = [var.managed_identity_id]
  }

  definition = jsonencode({
    "$schema" = "https://schema.management.azure.com/providers/Microsoft.Logic/schemas/2016-06-01/workflowdefinition.json#"
    contentVersion = "1.0.0.0"
    parameters = {
      "$connections" = {
        defaultValue = {}
        type = "Object"
      }
    }
    triggers = {
      "Recurrence" = {
        type = "Recurrence"
        recurrence = {
          frequency = "Hour"
          interval = 1
        }
      }
    }
    actions = {
      "Query_Unresolved_Critical_Incidents" = {
        runAfter = {}
        type = "Http"
        inputs = {
          method = "POST"
          uri = "https://api.loganalytics.io/v1/workspaces/@{parameters('LogAnalyticsWorkspaceId')}/query"
          headers = {
            "Content-Type" = "application/json"
          }
          body = {
            query = "SecurityIncident | where Severity == 'High' and Status != 'Closed' and TimeGenerated > ago(4h) | project IncidentNumber, Title, CreatedTime, LastModifiedTime"
          }
          authentication = {
            type = "ManagedServiceIdentity"
            audience = "https://api.loganalytics.io"
          }
        }
      }
      "Check_For_Stale_Incidents" = {
        runAfter = {
          "Query_Unresolved_Critical_Incidents" = ["Succeeded"]
        }
        type = "Condition"
        expression = {
          and = [
            {
              greater = [
                "@length(body('Query_Unresolved_Critical_Incidents')?['tables']?[0]?['rows'])",
                0
              ]
            }
          ]
        }
        actions = {
          "Send_Escalation_Alert" = {
            type = "Http"
            inputs = {
              method = "POST"
              uri = "https://hooks.slack.com/services/YOUR/SLACK/WEBHOOK"
              headers = {
                "Content-Type" = "application/json"
              }
              body = {
                text = "🚨 ESCALATION: @{length(body('Query_Unresolved_Critical_Incidents')?['tables']?[0]?['rows'])} critical security incidents require immediate attention!"
                channel = "#security-leadership"
              }
            }
          }
        }
      }
    }
  })

  tags = merge(var.tags, {
    Purpose = "Notification and Escalation"
    Type    = "Playbook"
    Scenario = "Incident Management"
  })
}

# API Connections for Logic Apps
resource "azurerm_api_connection" "azuresentinel" {
  name                = "azuresentinel-connection-hso"
  resource_group_name = var.resource_group_name
  managed_api_id      = "/subscriptions/${data.azurerm_client_config.current.subscription_id}/providers/Microsoft.Web/locations/${var.location}/managedApis/azuresentinel"

  parameter_values = {
    "token:TenantId" = data.azurerm_client_config.current.tenant_id
  }

  tags = var.tags
}

resource "azurerm_api_connection" "loganalytics" {
  name                = "loganalytics-connection-hso"
  resource_group_name = var.resource_group_name
  managed_api_id      = "/subscriptions/${data.azurerm_client_config.current.subscription_id}/providers/Microsoft.Web/locations/${var.location}/managedApis/azuremonitorlogs"

  parameter_values = {
    "token:TenantId" = data.azurerm_client_config.current.tenant_id
  }

  tags = var.tags
}