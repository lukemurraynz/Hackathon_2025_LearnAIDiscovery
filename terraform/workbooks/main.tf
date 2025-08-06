# Workbooks Module for HSO Microsoft Sentinel Security Solution
# Simplified workbooks focused on D365 and Power Platform security

terraform {
  required_providers {
    azapi = {
      source  = "Azure/azapi"
      version = "~> 1.10"
    }
  }
}

# D365 Security Dashboard
resource "azapi_resource" "d365_security_workbook" {
  type      = "Microsoft.Insights/workbooks@2022-04-01"
  name      = "${var.workbook_name_prefix}D365-SecurityDashboard"
  parent_id = "/subscriptions/${split("/", var.sentinel_workspace_id)[2]}/resourceGroups/${var.resource_group_name}"

  body = jsonencode({
    location = var.location
    kind = "shared"
    properties = {
      displayName = "${var.workbook_name_prefix}D365 Security Dashboard"
      description = "Security monitoring dashboard for Dynamics 365 environments"
      category = "HSO Security"
      serializedData = jsonencode({
        version = "Notebook/1.0"
        items = [
          {
            type = 1
            content = {
              json = "# Dynamics 365 Security Dashboard\n\nMonitoring security across D365 Finance & Operations, Business Central, and Customer Engagement apps.\n\n---"
            }
            name = "header"
          },
          {
            type = 3
            content = {
              version = "KqlItem/1.0"
              query = "AuditLogs | where TimeGenerated > ago(24h) | where OperationName has_any (\"D365\", \"Dynamics\", \"Finance\", \"Business Central\") | summarize Count = count() by bin(TimeGenerated, 1h) | render timechart"
              size = 0
              title = "D365 Activity Over Time"
              timeContext = {
                durationMs = 86400000
              }
            }
            name = "d365_activity_chart"
          },
          {
            type = 3
            content = {
              version = "KqlItem/1.0"
              query = "AuditLogs | where TimeGenerated > ago(24h) | where OperationName has_any (\"D365\", \"Dynamics\") | extend UserInfo = parse_json(tostring(InitiatedBy.user)) | extend UserPrincipalName = tostring(UserInfo.userPrincipalName) | where isnotempty(UserPrincipalName) | summarize ActivityCount = count() by UserPrincipalName | top 10 by ActivityCount"
              size = 0
              title = "Top D365 Users by Activity"
              timeContext = {
                durationMs = 86400000
              }
            }
            name = "top_d365_users"
          }
        ]
      })
      sourceId = var.sentinel_workspace_id
    }
    tags = var.tags
  })
}

# Power Platform Security Dashboard  
resource "azapi_resource" "power_platform_security_workbook" {
  type      = "Microsoft.Insights/workbooks@2022-04-01"
  name      = "${var.workbook_name_prefix}PowerPlatform-SecurityDashboard"
  parent_id = "/subscriptions/${split("/", var.sentinel_workspace_id)[2]}/resourceGroups/${var.resource_group_name}"

  body = jsonencode({
    location = var.location
    kind = "shared"
    properties = {
      displayName = "${var.workbook_name_prefix}Power Platform Security Dashboard"
      description = "Security monitoring dashboard for Power Platform environments"
      category = "HSO Security"
      serializedData = jsonencode({
        version = "Notebook/1.0"
        items = [
          {
            type = 1
            content = {
              json = "# Power Platform Security Dashboard\n\nMonitoring security across Power Apps, Power BI, Power Automate, and Power Pages.\n\n---"
            }
            name = "header"
          },
          {
            type = 3
            content = {
              version = "KqlItem/1.0"
              query = "AuditLogs | where TimeGenerated > ago(24h) | where OperationName has_any (\"Power\", \"Flow\", \"Apps\", \"BI\", \"Automate\") | summarize Count = count() by bin(TimeGenerated, 1h) | render timechart"
              size = 0
              title = "Power Platform Activity Over Time"
              timeContext = {
                durationMs = 86400000
              }
            }
            name = "power_platform_activity_chart"
          },
          {
            type = 3
            content = {
              version = "KqlItem/1.0"
              query = "AuditLogs | where TimeGenerated > ago(24h) | where OperationName has_any (\"Power\", \"Flow\") | where ActivityDisplayName has_any (\"Export\", \"Download\", \"Share\") | extend UserInfo = parse_json(tostring(InitiatedBy.user)) | extend UserPrincipalName = tostring(UserInfo.userPrincipalName) | summarize DataOperations = count() by UserPrincipalName | top 10 by DataOperations"
              size = 0
              title = "Top Data Operations by User"
              timeContext = {
                durationMs = 86400000
              }
            }
            name = "top_data_operations"
          }
        ]
      })
      sourceId = var.sentinel_workspace_id
    }
    tags = var.tags
  })
}
                        durationMs = 3600000
                        display = "Last hour"
                      },
                      {
                        durationMs = 14400000
                        display = "Last 4 hours"
                      },
                      {
                        durationMs = 43200000
                        display = "Last 12 hours"
                      },
                      {
                        durationMs = 86400000
                        display = "Last 24 hours"
                      },
                      {
                        durationMs = 259200000
                        display = "Last 3 days"
                      },
                      {
                        durationMs = 604800000
                        display = "Last 7 days"
                      }
                    ]
                  }
                }
              ]
            }
            name = "parameters - timeRange"
          },
          {
            type = 3
            content = {
              version = "KqlItem/1.0"
              query = "SecurityIncident\n| where TimeGenerated {TimeRange}\n| where Status != \"Closed\"\n| summarize TotalIncidents = count() by Status\n| render piechart"
              size = 1
              title = "Security Incidents by Status"
              timeContext = {
                durationMs = 0
              }
              timeContextFromParameter = "TimeRange"
              queryType = 0
              resourceType = "microsoft.operationalinsights/workspaces"
            }
            customWidth = "33"
            name = "query - incidents by status"
          },
          {
            type = 3
            content = {
              version = "KqlItem/1.0"
              query = "SecurityAlert\n| where TimeGenerated {TimeRange}\n| summarize AlertCount = count() by Severity\n| order by case(Severity, \"High\", 1, \"Medium\", 2, \"Low\", 3, \"Informational\", 4, 5)\n| render columnchart"
              size = 1
              title = "Security Alerts by Severity"
              timeContext = {
                durationMs = 0
              }
              timeContextFromParameter = "TimeRange"
              queryType = 0
              resourceType = "microsoft.operationalinsights/workspaces"
            }
            customWidth = "33"
            name = "query - alerts by severity"
          },
          {
            type = 3
            content = {
              version = "KqlItem/1.0"
              query = "SigninLogs\n| where TimeGenerated {TimeRange}\n| where RiskLevelDuringSignIn in (\"medium\", \"high\")\n| summarize RiskySignins = count() by bin(TimeGenerated, 1h)\n| render timechart"
              size = 1
              title = "Risky Sign-ins Trend"
              timeContext = {
                durationMs = 0
              }
              timeContextFromParameter = "TimeRange"
              queryType = 0
              resourceType = "microsoft.operationalinsights/workspaces"
            }
            customWidth = "34"
            name = "query - risky signins trend"
          },
          {
            type = 1
            content = {
              json = "## Entra ID Security Metrics"
            }
            name = "text - entra id header"
          },
          {
            type = 3
            content = {
              version = "KqlItem/1.0"
              query = "AuditLogs\n| where TimeGenerated {TimeRange}\n| where OperationName in (\"Add member to role\", \"Remove member from role\")\n| extend RoleChange = case(\n    OperationName contains \"Add\", \"Added\",\n    OperationName contains \"Remove\", \"Removed\",\n    \"Other\"\n)\n| summarize Changes = count() by RoleChange, bin(TimeGenerated, 1h)\n| render areachart"
              size = 0
              title = "Role Assignment Changes"
              timeContext = {
                durationMs = 0
              }
              timeContextFromParameter = "TimeRange"
              queryType = 0
              resourceType = "microsoft.operationalinsights/workspaces"
            }
            customWidth = "50"
            name = "query - role changes"
          },
          {
            type = 3
            content = {
              version = "KqlItem/1.0"
              query = "SigninLogs\n| where TimeGenerated {TimeRange}\n| where LocationDetails.countryOrRegion != \"Australia\"\n| summarize SigninCount = count() by LocationDetails.countryOrRegion\n| top 10 by SigninCount\n| render barchart"
              size = 0
              title = "Non-Australian Sign-ins by Country"
              timeContext = {
                durationMs = 0
              }
              timeContextFromParameter = "TimeRange"
              queryType = 0
              resourceType = "microsoft.operationalinsights/workspaces"
            }
            customWidth = "50"
            name = "query - non-au signins"
          },
          {
            type = 1
            content = {
              json = "## Dynamics 365 Security Metrics"
            }
            name = "text - d365 header"
          },
          {
            type = 3
            content = {
              version = "KqlItem/1.0"
              query = "// Note: This query assumes D365 audit logs are ingested\nCommonSecurityLog\n| where TimeGenerated {TimeRange}\n| where DeviceVendor == \"Microsoft\" and DeviceProduct == \"Dynamics365\"\n| summarize OperationCount = count() by Activity\n| top 10 by OperationCount\n| render piechart"
              size = 0
              title = "Top D365 Operations"
              timeContext = {
                durationMs = 0
              }
              timeContextFromParameter = "TimeRange"
              queryType = 0
              resourceType = "microsoft.operationalinsights/workspaces"
            }
            customWidth = "50"
            name = "query - d365 operations"
          },
          {
            type = 3
            content = {
              version = "KqlItem/1.0"
              query = "CommonSecurityLog\n| where TimeGenerated {TimeRange}\n| where DeviceVendor == \"Microsoft\" and DeviceProduct == \"Dynamics365\"\n| where Activity in (\"Export\", \"BulkExport\")\n| summarize ExportCount = count() by SourceUserName\n| top 10 by ExportCount\n| render barchart"
              size = 0
              title = "Top Data Exporters"
              timeContext = {
                durationMs = 0
              }
              timeContextFromParameter = "TimeRange"
              queryType = 0
              resourceType = "microsoft.operationalinsights/workspaces"
            }
            customWidth = "50"
            name = "query - data exporters"
          },
          {
            type = 1
            content = {
              json = "## Threat Intelligence & Watchlists"
            }
            name = "text - threat intel header"
          },
          {
            type = 3
            content = {
              version = "KqlItem/1.0"
              query = "_GetWatchlist('HSO-ThreatIndicators')\n| summarize IndicatorCount = count() by Type\n| render columnchart"
              size = 0
              title = "Threat Indicators by Type"
              timeContext = {
                durationMs = 0
              }
              timeContextFromParameter = "TimeRange"
              queryType = 0
              resourceType = "microsoft.operationalinsights/workspaces"
            }
            customWidth = "50"
            name = "query - threat indicators"
          },
          {
            type = 3
            content = {
              version = "KqlItem/1.0"
              query = "ThreatIntelligenceIndicator\n| where TimeGenerated {TimeRange}\n| where Active == true\n| summarize IndicatorCount = count() by ThreatType\n| render piechart"
              size = 0
              title = "Active Threat Intelligence by Type"
              timeContext = {
                durationMs = 0
              }
              timeContextFromParameter = "TimeRange"
              queryType = 0
              resourceType = "microsoft.operationalinsights/workspaces"
            }
            customWidth = "50"
            name = "query - active threat intel"
          }
        ]
        isLocked = false
        fallbackResourceIds = [var.log_analytics_workspace_id]
      })
      sourceId = var.log_analytics_workspace_id
      version = "1.0"
    }
    tags = {
      hidden-title = "HSO Security Overview"
    }
  })
}

# Entra ID Detailed Workbook
resource "azapi_resource" "entra_id_detailed_workbook" {
  type      = "Microsoft.Insights/workbooks@2022-04-01"
  name      = "${var.workbook_name_prefix}HSO-EntraID-Detailed"
  parent_id = var.resource_group_name

  body = jsonencode({
    location = var.location
    kind = "shared"
    properties = {
      displayName = "${var.workbook_name_prefix}HSO Entra ID Detailed Analysis"
      description = "Detailed analysis dashboard for Entra ID security events and user behavior"
      category = "security"
      serializedData = jsonencode({
        version = "Notebook/1.0"
        items = [
          {
            type = 1
            content = {
              json = "# HSO Entra ID Detailed Analysis\n\nComprehensive analysis of Entra ID security events, user behavior, and privilege changes.\n\n---"
            }
            name = "text - header"
          },
          {
            type = 9
            content = {
              version = "KqlParameterItem/1.0"
              parameters = [
                {
                  id = "timeRange"
                  version = "KqlParameterItem/1.0"
                  name = "TimeRange"
                  type = 4
                  value = {
                    durationMs = 86400000
                  }
                }
              ]
            }
            name = "parameters - timeRange"
          },
          {
            type = 1
            content = {
              json = "## High-Risk Sign-in Activities"
            }
            name = "text - high risk header"
          },
          {
            type = 3
            content = {
              version = "KqlItem/1.0"
              query = "SigninLogs\n| where TimeGenerated {TimeRange}\n| where RiskLevelDuringSignIn in (\"high\", \"medium\")\n| summarize Count = count() by UserPrincipalName, RiskLevelDuringSignIn\n| order by Count desc\n| take 20"
              size = 0
              title = "Top Users with Risky Sign-ins"
              timeContext = {
                durationMs = 0
              }
              timeContextFromParameter = "TimeRange"
              queryType = 0
              resourceType = "microsoft.operationalinsights/workspaces"
            }
            name = "query - risky users"
          },
          {
            type = 3
            content = {
              version = "KqlItem/1.0"
              query = "SigninLogs\n| where TimeGenerated {TimeRange}\n| where LocationDetails.countryOrRegion != \"Australia\"\n| summarize \n    UniqueUsers = dcount(UserPrincipalName),\n    TotalSignins = count(),\n    Countries = make_set(LocationDetails.countryOrRegion)\n    by bin(TimeGenerated, 1h)\n| render timechart"
              size = 0
              title = "Non-Australian Sign-ins Timeline"
              timeContext = {
                durationMs = 0
              }
              timeContextFromParameter = "TimeRange"
              queryType = 0
              resourceType = "microsoft.operationalinsights/workspaces"
            }
            name = "query - non-au timeline"
          },
          {
            type = 1
            content = {
              json = "## Privilege Escalation Monitoring"
            }
            name = "text - privilege escalation header"
          },
          {
            type = 3
            content = {
              version = "KqlItem/1.0"
              query = "AuditLogs\n| where TimeGenerated {TimeRange}\n| where OperationName in (\"Add member to role\", \"Add eligible member to role\")\n| where Result == \"success\"\n| extend RoleName = tostring(parse_json(tostring(TargetResources[0].modifiedProperties))[0].newValue)\n| where RoleName contains \"Admin\"\n| extend InitiatedBy = iff(isnotempty(InitiatedBy.user.userPrincipalName), InitiatedBy.user.userPrincipalName, InitiatedBy.app.displayName)\n| extend TargetUser = TargetResources[0].userPrincipalName\n| project TimeGenerated, InitiatedBy, TargetUser, RoleName, OperationName\n| order by TimeGenerated desc"
              size = 0
              title = "Recent Administrative Role Assignments"
              timeContext = {
                durationMs = 0
              }
              timeContextFromParameter = "TimeRange"
              queryType = 0
              resourceType = "microsoft.operationalinsights/workspaces"
            }
            name = "query - admin role assignments"
          },
          {
            type = 1
            content = {
              json = "## User Behavior Analytics"
            }
            name = "text - behavior analytics header"
          },
          {
            type = 3
            content = {
              version = "KqlItem/1.0"
              query = "SigninLogs\n| where TimeGenerated {TimeRange}\n| summarize \n    UniqueIPs = dcount(IPAddress),\n    UniqueLocations = dcount(strcat(LocationDetails.countryOrRegion, \"-\", LocationDetails.city)),\n    SigninCount = count(),\n    Countries = make_set(LocationDetails.countryOrRegion)\n    by UserPrincipalName\n| where UniqueIPs > 3 or UniqueLocations > 2\n| order by UniqueIPs desc, UniqueLocations desc\n| take 20"
              size = 0
              title = "Users with Multiple IP/Location Access"
              timeContext = {
                durationMs = 0
              }
              timeContextFromParameter = "TimeRange"
              queryType = 0
              resourceType = "microsoft.operationalinsights/workspaces"
            }
            name = "query - multiple locations"
          }
        ]
        isLocked = false
        fallbackResourceIds = [var.log_analytics_workspace_id]
      })
      sourceId = var.log_analytics_workspace_id
      version = "1.0"
    }
    tags = {
      hidden-title = "HSO Entra ID Detailed"
    }
  })
}

# Dynamics 365 Security Workbook
resource "azapi_resource" "dynamics365_security_workbook" {
  type      = "Microsoft.Insights/workbooks@2022-04-01"
  name      = "${var.workbook_name_prefix}HSO-Dynamics365-Security"
  parent_id = var.resource_group_name

  body = jsonencode({
    location = var.location
    kind = "shared"
    properties = {
      displayName = "${var.workbook_name_prefix}HSO Dynamics 365 Security Analysis"
      description = "Security analysis dashboard for Dynamics 365 operations and data access patterns"
      category = "security"
      serializedData = jsonencode({
        version = "Notebook/1.0"
        items = [
          {
            type = 1
            content = {
              json = "# HSO Dynamics 365 Security Analysis\n\nComprehensive analysis of Dynamics 365 security events, data access patterns, and business process monitoring.\n\n---"
            }
            name = "text - header"
          },
          {
            type = 9
            content = {
              version = "KqlParameterItem/1.0"
              parameters = [
                {
                  id = "timeRange"
                  version = "KqlParameterItem/1.0"
                  name = "TimeRange"
                  type = 4
                  value = {
                    durationMs = 86400000
                  }
                }
              ]
            }
            name = "parameters - timeRange"
          },
          {
            type = 1
            content = {
              json = "## Data Access Monitoring"
            }
            name = "text - data access header"
          },
          {
            type = 3
            content = {
              version = "KqlItem/1.0"
              query = "// Note: Assumes D365 audit logs are available in CommonSecurityLog\nCommonSecurityLog\n| where TimeGenerated {TimeRange}\n| where DeviceVendor == \"Microsoft\" and DeviceProduct == \"Dynamics365\"\n| where Activity in (\"Export\", \"BulkExport\", \"DataAccess\")\n| extend RecordCount = toint(coalesce(extract(@\"records:(\\d+)\", 1, AdditionalExtensions), \"1\"))\n| summarize \n    TotalExports = count(),\n    TotalRecords = sum(RecordCount)\n    by SourceUserName, bin(TimeGenerated, 1h)\n| where TotalRecords > 100\n| render timechart"
              size = 0
              title = "Data Export Activity Timeline"
              timeContext = {
                durationMs = 0
              }
              timeContextFromParameter = "TimeRange"
              queryType = 0
              resourceType = "microsoft.operationalinsights/workspaces"
            }
            name = "query - export timeline"
          },
          {
            type = 3
            content = {
              version = "KqlItem/1.0"
              query = "CommonSecurityLog\n| where TimeGenerated {TimeRange}\n| where DeviceVendor == \"Microsoft\" and DeviceProduct == \"Dynamics365\"\n| summarize OperationCount = count() by SourceUserName, Activity\n| summarize Operations = make_list(pack(\"Activity\", Activity, \"Count\", OperationCount)) by SourceUserName\n| extend TotalOperations = array_length(Operations)\n| order by TotalOperations desc\n| take 15"
              size = 0
              title = "Most Active Users in D365"
              timeContext = {
                durationMs = 0
              }
              timeContextFromParameter = "TimeRange"
              queryType = 0
              resourceType = "microsoft.operationalinsights/workspaces"
            }
            name = "query - active users"
          },
          {
            type = 1
            content = {
              json = "## Business Process Security"
            }
            name = "text - business process header"
          },
          {
            type = 3
            content = {
              version = "KqlItem/1.0"
              query = "CommonSecurityLog\n| where TimeGenerated {TimeRange}\n| where DeviceVendor == \"Microsoft\" and DeviceProduct == \"Dynamics365\"\n| where Activity in (\"WorkflowActivation\", \"BusinessProcessExecution\", \"PluginExecution\")\n| extend EntityType = extract(@\"entity:([^,\\s]+)\", 1, AdditionalExtensions)\n| summarize ExecutionCount = count() by EntityType, Activity\n| render columnchart"
              size = 0
              title = "Business Process Execution Patterns"
              timeContext = {
                durationMs = 0
              }
              timeContextFromParameter = "TimeRange"
              queryType = 0
              resourceType = "microsoft.operationalinsights/workspaces"
            }
            name = "query - business processes"
          }
        ]
        isLocked = false
        fallbackResourceIds = [var.log_analytics_workspace_id]
      })
      sourceId = var.log_analytics_workspace_id
      version = "1.0"
    }
    tags = {
      hidden-title = "HSO Dynamics 365 Security"
    }
  })
}

# Compliance Dashboard Workbook
resource "azapi_resource" "compliance_dashboard_workbook" {
  type      = "Microsoft.Insights/workbooks@2022-04-01"
  name      = "${var.workbook_name_prefix}HSO-Compliance-Dashboard"
  parent_id = var.resource_group_name

  body = jsonencode({
    location = var.location
    kind = "shared"
    properties = {
      displayName = "${var.workbook_name_prefix}HSO Compliance Dashboard"
      description = "Compliance monitoring dashboard for SOCI, Essential 8, ISM, and ISO27001 requirements"
      category = "security"
      serializedData = jsonencode({
        version = "Notebook/1.0"
        items = [
          {
            type = 1
            content = {
              json = "# HSO Compliance Dashboard\n\nMonitoring dashboard for compliance with SOCI, Essential 8, ASD's ISM, and ISO27001 requirements.\n\n---"
            }
            name = "text - header"
          },
          {
            type = 1
            content = {
              json = "## Essential 8 Controls Monitoring"
            }
            name = "text - essential8 header"
          },
          {
            type = 3
            content = {
              version = "KqlItem/1.0"
              query = "// Essential 8 - Application Control Monitoring\nSecurityEvent\n| where TimeGenerated {TimeRange}\n| where EventID in (865, 866, 867, 868)  // Application control events\n| summarize Count = count() by EventID, bin(TimeGenerated, 1h)\n| render timechart"
              size = 0
              title = "Application Control Events (Essential 8)"
              timeContext = {
                durationMs = 0
              }
              timeContextFromParameter = "TimeRange"
              queryType = 0
              resourceType = "microsoft.operationalinsights/workspaces"
            }
            customWidth = "50"
            name = "query - app control"
          },
          {
            type = 3
            content = {
              version = "KqlItem/1.0"
              query = "// Essential 8 - Patch Management Monitoring\nUpdate\n| where TimeGenerated {TimeRange}\n| where Classification in (\"Security Updates\", \"Critical Updates\")\n| summarize PendingUpdates = count() by Classification\n| render piechart"
              size = 0
              title = "Pending Security Updates (Essential 8)"
              timeContext = {
                durationMs = 0
              }
              timeContextFromParameter = "TimeRange"
              queryType = 0
              resourceType = "microsoft.operationalinsights/workspaces"
            }
            customWidth = "50"
            name = "query - patch management"
          },
          {
            type = 1
            content = {
              json = "## SOCI Compliance Monitoring"
            }
            name = "text - soci header"
          },
          {
            type = 3
            content = {
              version = "KqlItem/1.0"
              query = "// SOCI - Access Control Monitoring\nAuditLogs\n| where TimeGenerated {TimeRange}\n| where OperationName in (\"Add member to role\", \"Remove member from role\", \"Update user\", \"Delete user\")\n| summarize AccessChanges = count() by OperationName, bin(TimeGenerated, 1h)\n| render areachart"
              size = 0
              title = "Identity Access Changes (SOCI Compliance)"
              timeContext = {
                durationMs = 0
              }
              timeContextFromParameter = "TimeRange"
              queryType = 0
              resourceType = "microsoft.operationalinsights/workspaces"
            }
            name = "query - access control"
          },
          {
            type = 1
            content = {
              json = "## ISO27001 Security Controls"
            }
            name = "text - iso27001 header"
          },
          {
            type = 3
            content = {
              version = "KqlItem/1.0"
              query = "// ISO27001 - Information Security Event Monitoring\nSecurityAlert\n| where TimeGenerated {TimeRange}\n| summarize AlertCount = count() by Severity, bin(TimeGenerated, 1h)\n| render areachart"
              size = 0
              title = "Security Alert Trends (ISO27001)"
              timeContext = {
                durationMs = 0
              }
              timeContextFromParameter = "TimeRange"
              queryType = 0
              resourceType = "microsoft.operationalinsights/workspaces"
            }
            customWidth = "50"
            name = "query - security alerts"
          },
          {
            type = 3
            content = {
              version = "KqlItem/1.0"
              query = "// ISO27001 - Incident Response Metrics\nSecurityIncident\n| where TimeGenerated {TimeRange}\n| extend ResponseTime = datetime_diff('hour', ClosedTime, CreatedTime)\n| where isnotempty(ResponseTime)\n| summarize AvgResponseTime = avg(ResponseTime) by Severity\n| render columnchart"
              size = 0
              title = "Average Incident Response Time (ISO27001)"
              timeContext = {
                durationMs = 0
              }
              timeContextFromParameter = "TimeRange"
              queryType = 0
              resourceType = "microsoft.operationalinsights/workspaces"
            }
            customWidth = "50"
            name = "query - response time"
          }
        ]
        isLocked = false
        fallbackResourceIds = [var.log_analytics_workspace_id]
      })
      sourceId = var.log_analytics_workspace_id
      version = "1.0"
    }
    tags = {
      hidden-title = "HSO Compliance Dashboard"
    }
  })
}