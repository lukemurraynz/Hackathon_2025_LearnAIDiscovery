# Analytics Rules Module for HSO Microsoft Sentinel Security Solution
# Focused on core D365, Power Platform, and partner-specific security scenarios

terraform {
  required_providers {
    azapi = {
      source  = "Azure/azapi"
      version = "~> 1.10"
    }
  }
}

# Dynamics 365 Analytics Rules

# D365 Finance & Operations - Suspicious Data Access
resource "azapi_resource" "d365_fo_suspicious_data_access" {
  count     = var.enable_d365_rules ? 1 : 0
  type      = "Microsoft.SecurityInsights/alertRules@2023-02-01"
  name      = "${var.rule_name_prefix}D365-FO-SuspiciousDataAccess"
  parent_id = var.sentinel_workspace_id

  body = jsonencode({
    kind = "Scheduled"
    properties = {
      displayName = "${var.rule_name_prefix}D365 Finance & Operations - Suspicious Data Access"
      description = "Detects unusual data access patterns in D365 Finance & Operations that may indicate data exfiltration or unauthorized access"
      severity = "Medium"
      enabled = true
      query = <<-EOT
        AuditLogs
        | where TimeGenerated > ago(1h)
        | where OperationName has_any ("D365", "FinanceAndOperations", "Dynamics")
        | where ActivityDisplayName has_any ("Data Export", "Report Generation", "Table Access")
        | extend UserInfo = parse_json(tostring(InitiatedBy.user))
        | extend UserPrincipalName = tostring(UserInfo.userPrincipalName)
        | where isnotempty(UserPrincipalName)
        | summarize AccessCount = count(), DistinctOperations = dcount(OperationName), 
                   FirstAccess = min(TimeGenerated), LastAccess = max(TimeGenerated) by UserPrincipalName
        | where AccessCount > 50 or DistinctOperations > 10  // Unusual volume or breadth
        | project UserPrincipalName, AccessCount, DistinctOperations, FirstAccess, LastAccess
      EOT
      queryFrequency = "PT1H"
      queryPeriod = "PT1H"
      triggerOperator = "GreaterThan"
      triggerThreshold = 0
      suppressionDuration = "PT1H"
      suppressionEnabled = false
      tactics = ["Collection", "Exfiltration"]
      techniques = ["T1005", "T1041"]
      incidentConfiguration = {
        createIncident = true
        groupingConfiguration = {
          enabled = true
          lookbackDuration = "PT6H"
          matchingMethod = "Selected"
          groupByEntities = ["Account"]
          reopenClosedIncident = false
        }
      }
    }
  })
}

# D365 Business Central - Role Permission Changes
resource "azapi_resource" "d365_bc_role_changes" {
  count     = var.enable_d365_rules ? 1 : 0
  type      = "Microsoft.SecurityInsights/alertRules@2023-02-01"
  name      = "${var.rule_name_prefix}D365-BC-RoleChanges"
  parent_id = var.sentinel_workspace_id

  body = jsonencode({
    kind = "Scheduled"
    properties = {
      displayName = "${var.rule_name_prefix}D365 Business Central - Role Permission Changes"
      description = "Detects unauthorized changes to user roles and permissions in D365 Business Central"
      severity = "High"
      enabled = true
      query = <<-EOT
        AuditLogs
        | where TimeGenerated > ago(1h)
        | where OperationName has_any ("Business Central", "BC")
        | where ActivityDisplayName has_any ("User Role", "Permission", "Security")
        | extend UserInfo = parse_json(tostring(InitiatedBy.user))
        | extend UserPrincipalName = tostring(UserInfo.userPrincipalName)
        | extend TargetInfo = parse_json(tostring(TargetResources[0]))
        | extend TargetUser = tostring(TargetInfo.userPrincipalName)
        | where isnotempty(UserPrincipalName) and isnotempty(TargetUser)
        | project TimeGenerated, UserPrincipalName, TargetUser, OperationName, ActivityDisplayName, ResultType
      EOT
      queryFrequency = "PT1H"
      queryPeriod = "PT1H"
      triggerOperator = "GreaterThan"
      triggerThreshold = 0
      suppressionDuration = "PT1H"
      suppressionEnabled = false
      tactics = ["PrivilegeEscalation", "Persistence"]
      techniques = ["T1078", "T1136"]
      incidentConfiguration = {
        createIncident = true
        groupingConfiguration = {
          enabled = true
          lookbackDuration = "PT12H"
          matchingMethod = "Selected"
          groupByEntities = ["Account"]
          reopenClosedIncident = false
        }
      }
    }
  })
}

# Power Platform Analytics Rules

# Power Apps - Unusual Data Connector Usage
resource "azapi_resource" "power_apps_connector_abuse" {
  count     = var.enable_power_platform_rules ? 1 : 0
  type      = "Microsoft.SecurityInsights/alertRules@2023-02-01"
  name      = "${var.rule_name_prefix}PowerApps-ConnectorAbuse"
  parent_id = var.sentinel_workspace_id

  body = jsonencode({
    kind = "Scheduled"
    properties = {
      displayName = "${var.rule_name_prefix}Power Apps - Suspicious Data Connector Usage"
      description = "Detects unusual or potentially malicious usage of Power Apps data connectors"
      severity = "Medium"
      enabled = true
      query = <<-EOT
        AuditLogs
        | where TimeGenerated > ago(1h)
        | where OperationName has_any ("PowerApps", "Power Apps")
        | where ActivityDisplayName has_any ("Connector", "Data Source", "Connection")
        | extend UserInfo = parse_json(tostring(InitiatedBy.user))
        | extend UserPrincipalName = tostring(UserInfo.userPrincipalName)
        | where isnotempty(UserPrincipalName)
        | summarize ConnectorCount = dcount(OperationName), ActivityCount = count() by UserPrincipalName, bin(TimeGenerated, 1h)
        | where ConnectorCount > 5 or ActivityCount > 20  // Unusual volume
        | project TimeGenerated, UserPrincipalName, ConnectorCount, ActivityCount
      EOT
      queryFrequency = "PT1H"
      queryPeriod = "PT1H"
      triggerOperator = "GreaterThan"
      triggerThreshold = 0
      suppressionDuration = "PT2H"
      suppressionEnabled = false
      tactics = ["Collection", "Exfiltration"]
      techniques = ["T1005", "T1213"]
      incidentConfiguration = {
        createIncident = true
        groupingConfiguration = {
          enabled = true
          lookbackDuration = "PT6H"
          matchingMethod = "Selected"
          groupByEntities = ["Account"]
          reopenClosedIncident = false
        }
      }
    }
  })
}

# Power BI - Unusual Report Sharing
resource "azapi_resource" "power_bi_sharing_anomaly" {
  count     = var.enable_power_platform_rules ? 1 : 0
  type      = "Microsoft.SecurityInsights/alertRules@2023-02-01"
  name      = "${var.rule_name_prefix}PowerBI-SharingAnomaly"
  parent_id = var.sentinel_workspace_id

  body = jsonencode({
    kind = "Scheduled"
    properties = {
      displayName = "${var.rule_name_prefix}Power BI - Unusual Report Sharing Activity"
      description = "Detects unusual Power BI report sharing patterns that may indicate data exfiltration"
      severity = "Medium"
      enabled = true
      query = <<-EOT
        AuditLogs
        | where TimeGenerated > ago(1h)
        | where OperationName has_any ("PowerBI", "Power BI")
        | where ActivityDisplayName has_any ("Share", "Export", "Download")
        | extend UserInfo = parse_json(tostring(InitiatedBy.user))
        | extend UserPrincipalName = tostring(UserInfo.userPrincipalName)
        | where isnotempty(UserPrincipalName)
        | summarize ShareCount = count(), DistinctTargets = dcount(tostring(TargetResources[0].id)) by UserPrincipalName, bin(TimeGenerated, 1h)
        | where ShareCount > 10 or DistinctTargets > 5  // Unusual sharing volume
        | project TimeGenerated, UserPrincipalName, ShareCount, DistinctTargets
      EOT
      queryFrequency = "PT1H"
      queryPeriod = "PT1H"
      triggerOperator = "GreaterThan"
      triggerThreshold = 0
      suppressionDuration = "PT2H"
      suppressionEnabled = false
      tactics = ["Exfiltration"]
      techniques = ["T1041", "T1537"]
      incidentConfiguration = {
        createIncident = true
        groupingConfiguration = {
          enabled = true
          lookbackDuration = "PT6H"
          matchingMethod = "Selected"
          groupByEntities = ["Account"]
          reopenClosedIncident = false
        }
      }
    }
  })
}

# Partner-Specific Analytics Rules

# CSP - Delegated Admin Access Monitoring
resource "azapi_resource" "csp_delegated_admin_access" {
  count     = var.enable_partner_rules ? 1 : 0
  type      = "Microsoft.SecurityInsights/alertRules@2023-02-01"
  name      = "${var.rule_name_prefix}CSP-DelegatedAdminAccess"
  parent_id = var.sentinel_workspace_id

  body = jsonencode({
    kind = "Scheduled"
    properties = {
      displayName = "${var.rule_name_prefix}CSP - Delegated Admin Access Monitoring"
      description = "Monitors CSP delegated admin access patterns for unusual or unauthorized activities"
      severity = "High"
      enabled = true
      query = <<-EOT
        AuditLogs
        | where TimeGenerated > ago(1h)
        | where OperationName has_any ("Delegated", "CSP", "Partner")
        | extend UserInfo = parse_json(tostring(InitiatedBy.user))
        | extend UserPrincipalName = tostring(UserInfo.userPrincipalName)
        | where UserPrincipalName has "@hso.com" or UserPrincipalName has "partner"
        | extend CustomerTenant = tostring(TargetResources[0].id)
        | where isnotempty(CustomerTenant)
        | summarize ActivityCount = count(), DistinctTenants = dcount(CustomerTenant), 
                   DistinctOperations = dcount(OperationName) by UserPrincipalName, bin(TimeGenerated, 1h)
        | where ActivityCount > 20 or DistinctTenants > 5  // Unusual access patterns
        | project TimeGenerated, UserPrincipalName, ActivityCount, DistinctTenants, DistinctOperations
      EOT
      queryFrequency = "PT1H"
      queryPeriod = "PT1H"
      triggerOperator = "GreaterThan"
      triggerThreshold = 0
      suppressionDuration = "PT1H"
      suppressionEnabled = false
      tactics = ["InitialAccess", "PrivilegeEscalation"]
      techniques = ["T1078", "T1098"]
      incidentConfiguration = {
        createIncident = true
        groupingConfiguration = {
          enabled = true
          lookbackDuration = "PT12H"
          matchingMethod = "Selected"
          groupByEntities = ["Account"]
          reopenClosedIncident = false
        }
      }
    }
  })
}
        groupingConfiguration = {
          enabled = true
          reopenClosedIncident = false
          lookbackDuration = "PT5H"
          matchingMethod = "AllEntities"
          groupByEntities = ["Account", "IP"]
          groupByAlertDetails = []
          groupByCustomDetails = []
        }
      }
      eventGroupingSettings = {
        aggregationKind = "SingleAlert"
      }
      alertDetailsOverride = {
        alertDisplayNameFormat = "Suspicious Entra ID Sign-in: {{UserPrincipalName}} from {{GeoInfo}}"
        alertDescriptionFormat = "User {{UserPrincipalName}} signed in from suspicious location {{GeoInfo}} with risk level {{RiskLevelDuringSignIn}}"
        alertSeverityColumnName = "RiskLevelDuringSignIn"
      }
      customDetails = {
        UserPrincipalName = "UserPrincipalName"
        SourceIP = "IPAddress"
        Location = "GeoInfo"
        RiskLevel = "RiskLevelDuringSignIn"
        Application = "AppDisplayName"
      }
      entityMappings = [
        {
          entityType = "Account"
          fieldMappings = [
            {
              identifier = "Name"
              columnName = "UserPrincipalName"
            }
          ]
        },
        {
          entityType = "IP"
          fieldMappings = [
            {
              identifier = "Address"
              columnName = "IPAddress"
            }
          ]
        }
      ]
    }
  })
}

resource "azapi_resource" "entra_id_privilege_escalation" {
  count     = var.enable_entra_id_rules ? 1 : 0
  type      = "Microsoft.SecurityInsights/alertRules@2023-02-01"
  name      = "${var.rule_name_prefix}EntraID-PrivilegeEscalation"
  parent_id = var.sentinel_workspace_id

  body = jsonencode({
    kind = "Scheduled"
    properties = {
      displayName = "${var.rule_name_prefix}Entra ID - Privilege Escalation Detection"
      description = "Detects potential privilege escalation activities including role assignments and privileged group membership changes"
      severity = "High"
      enabled = true
      query = <<-EOT
        AuditLogs
        | where TimeGenerated > ago(1h)
        | where OperationName in (
            "Add member to role",
            "Add member to group",
            "Update role",
            "Add app role assignment to service principal",
            "Add delegated permission grant",
            "Add application",
            "Update application",
            "Update service principal"
        )
        | where Result == "success"
        | extend InitiatedBy = iff(isnotempty(InitiatedBy.user.userPrincipalName), InitiatedBy.user.userPrincipalName, InitiatedBy.app.displayName)
        | extend TargetUser = iff(isnotempty(TargetResources[0].userPrincipalName), TargetResources[0].userPrincipalName, TargetResources[0].displayName)
        | extend RoleName = iff(isnotempty(TargetResources[0].modifiedProperties), 
                                tostring(parse_json(tostring(TargetResources[0].modifiedProperties))[0].newValue), 
                                "Unknown")
        | where RoleName contains "Admin" or RoleName contains "Global" or RoleName contains "Directory"
        | project TimeGenerated, OperationName, InitiatedBy, TargetUser, RoleName, Result, CorrelationId
        | order by TimeGenerated desc
      EOT
      queryFrequency = "PT1H"
      queryPeriod = "PT1H"
      triggerOperator = "GreaterThan"
      triggerThreshold = 0
      suppressionDuration = "PT1H"
      suppressionEnabled = false
      tactics = ["PrivilegeEscalation", "Persistence"]
      techniques = ["T1078.004", "T1098"]
      incidentConfiguration = {
        createIncident = true
        groupingConfiguration = {
          enabled = true
          reopenClosedIncident = false
          lookbackDuration = "PT5H"
          matchingMethod = "AllEntities"
          groupByEntities = ["Account"]
          groupByAlertDetails = []
          groupByCustomDetails = []
        }
      }
      eventGroupingSettings = {
        aggregationKind = "SingleAlert"
      }
      alertDetailsOverride = {
        alertDisplayNameFormat = "Privilege Escalation: {{InitiatedBy}} granted {{RoleName}} to {{TargetUser}}"
        alertDescriptionFormat = "{{InitiatedBy}} performed {{OperationName}} granting {{RoleName}} privileges to {{TargetUser}}"
      }
      entityMappings = [
        {
          entityType = "Account"
          fieldMappings = [
            {
              identifier = "Name"
              columnName = "InitiatedBy"
            }
          ]
        },
        {
          entityType = "Account"
          fieldMappings = [
            {
              identifier = "Name"
              columnName = "TargetUser"
            }
          ]
        }
      ]
    }
  })
}

# Dynamics 365 Analytics Rules
resource "azapi_resource" "dynamics365_data_exfiltration" {
  count     = var.enable_dynamics365_rules ? 1 : 0
  type      = "Microsoft.SecurityInsights/alertRules@2023-02-01"
  name      = "${var.rule_name_prefix}Dynamics365-DataExfiltration"
  parent_id = var.sentinel_workspace_id

  body = jsonencode({
    kind = "Scheduled"
    properties = {
      displayName = "${var.rule_name_prefix}Dynamics 365 - Potential Data Exfiltration"
      description = "Detects potential data exfiltration from Dynamics 365 including large exports and unusual data access patterns"
      severity = "High"
      enabled = true
      query = <<-EOT
        // This query assumes custom log ingestion for D365 audit logs
        // Customers need to configure D365 audit log forwarding to Sentinel
        CommonSecurityLog
        | where TimeGenerated > ago(1h)
        | where DeviceVendor == "Microsoft" and DeviceProduct == "Dynamics365"
        | where Activity in ("Export", "BulkExport", "DataAccess", "ReportGeneration")
        | summarize 
            TotalExports = count(),
            UniqueRecords = dcount(DestinationUserName),
            DataVolume = sum(toint(AdditionalExtensions))
            by SourceUserName, SourceIP, bin(TimeGenerated, 10m)
        | where TotalExports > 10 or DataVolume > 10000  // Threshold for suspicious activity
        | extend SuspicionLevel = case(
            TotalExports > 50 or DataVolume > 50000, "High",
            TotalExports > 25 or DataVolume > 25000, "Medium",
            "Low"
        )
        | where SuspicionLevel in ("High", "Medium")
        | project TimeGenerated, SourceUserName, SourceIP, TotalExports, DataVolume, SuspicionLevel
        | order by DataVolume desc
      EOT
      queryFrequency = "PT1H"
      queryPeriod = "PT1H"
      triggerOperator = "GreaterThan"
      triggerThreshold = 0
      suppressionDuration = "PT1H"
      suppressionEnabled = false
      tactics = ["Exfiltration", "Collection"]
      techniques = ["T1041", "T1005"]
      incidentConfiguration = {
        createIncident = true
        groupingConfiguration = {
          enabled = true
          reopenClosedIncident = false
          lookbackDuration = "PT2H"
          matchingMethod = "AllEntities"
          groupByEntities = ["Account", "IP"]
          groupByAlertDetails = []
          groupByCustomDetails = []
        }
      }
      eventGroupingSettings = {
        aggregationKind = "SingleAlert"
      }
      alertDetailsOverride = {
        alertDisplayNameFormat = "D365 Data Exfiltration: {{SourceUserName}} exported {{DataVolume}} records"
        alertDescriptionFormat = "User {{SourceUserName}} from {{SourceIP}} performed {{TotalExports}} exports totaling {{DataVolume}} records with {{SuspicionLevel}} suspicion level"
      }
      entityMappings = [
        {
          entityType = "Account"
          fieldMappings = [
            {
              identifier = "Name"
              columnName = "SourceUserName"
            }
          ]
        },
        {
          entityType = "IP"
          fieldMappings = [
            {
              identifier = "Address"
              columnName = "SourceIP"
            }
          ]
        }
      ]
    }
  })
}

resource "azapi_resource" "dynamics365_privilege_abuse" {
  count     = var.enable_dynamics365_rules ? 1 : 0
  type      = "Microsoft.SecurityInsights/alertRules@2023-02-01"
  name      = "${var.rule_name_prefix}Dynamics365-PrivilegeAbuse"
  parent_id = var.sentinel_workspace_id

  body = jsonencode({
    kind = "Scheduled"
    properties = {
      displayName = "${var.rule_name_prefix}Dynamics 365 - Privilege Abuse Detection"
      description = "Detects privilege abuse in Dynamics 365 including unauthorized administrative actions and role escalations"
      severity = "Medium"
      enabled = true
      query = <<-EOT
        CommonSecurityLog
        | where TimeGenerated > ago(1h)
        | where DeviceVendor == "Microsoft" and DeviceProduct == "Dynamics365"
        | where Activity in ("RoleAssignment", "UserRoleChange", "SecurityRoleModification", "PermissionChange")
        | extend TargetUser = coalesce(DestinationUserName, extract(@"user:([^,]+)", 1, Message))
        | extend ChangedRole = extract(@"role:([^,]+)", 1, Message)
        | where ChangedRole contains "Admin" or ChangedRole contains "System" or ChangedRole contains "Global"
        | summarize 
            PrivilegeChanges = count(),
            AffectedUsers = dcount(TargetUser),
            UniqueRoles = make_set(ChangedRole)
            by SourceUserName, SourceIP, bin(TimeGenerated, 30m)
        | where PrivilegeChanges > 3 or AffectedUsers > 2
        | extend ThreatLevel = case(
            PrivilegeChanges > 10 or AffectedUsers > 5, "High",
            PrivilegeChanges > 5 or AffectedUsers > 3, "Medium",
            "Low"
        )
        | project TimeGenerated, SourceUserName, SourceIP, PrivilegeChanges, AffectedUsers, UniqueRoles, ThreatLevel
        | order by PrivilegeChanges desc
      EOT
      queryFrequency = "PT1H"
      queryPeriod = "PT1H"
      triggerOperator = "GreaterThan"
      triggerThreshold = 0
      suppressionDuration = "PT1H"
      suppressionEnabled = false
      tactics = ["PrivilegeEscalation", "Persistence"]
      techniques = ["T1078", "T1098"]
      incidentConfiguration = {
        createIncident = true
        groupingConfiguration = {
          enabled = true
          reopenClosedIncident = false
          lookbackDuration = "PT2H"
          matchingMethod = "AllEntities"
          groupByEntities = ["Account", "IP"]
          groupByAlertDetails = []
          groupByCustomDetails = []
        }
      }
      eventGroupingSettings = {
        aggregationKind = "SingleAlert"
      }
      entityMappings = [
        {
          entityType = "Account"
          fieldMappings = [
            {
              identifier = "Name"
              columnName = "SourceUserName"
            }
          ]
        },
        {
          entityType = "IP"
          fieldMappings = [
            {
              identifier = "Address"
              columnName = "SourceIP"
            }
          ]
        }
      ]
    }
  })
}

# Office 365 Analytics Rules
resource "azapi_resource" "office365_suspicious_activity" {
  count     = var.enable_office365_rules ? 1 : 0
  type      = "Microsoft.SecurityInsights/alertRules@2023-02-01"
  name      = "${var.rule_name_prefix}Office365-SuspiciousActivity"
  parent_id = var.sentinel_workspace_id

  body = jsonencode({
    kind = "Scheduled"
    properties = {
      displayName = "${var.rule_name_prefix}Office 365 - Suspicious Activity Detection"
      description = "Detects suspicious Office 365 activities including unusual file access, sharing, and administrative actions"
      severity = "Medium"
      enabled = true
      query = <<-EOT
        OfficeActivity
        | where TimeGenerated > ago(1h)
        | where Operation in (
            "FileDownloaded", "FileAccessed", "FileSyncDownloadedFull",
            "SharingSet", "SharingRevoked", "SharingInvitationCreated",
            "UserAdded", "UserRemoved", "RoleAdded", "RoleRemoved",
            "MailboxLogin", "MailItemsAccessed"
        )
        | extend GeoInfo = strcat(ClientIP, " - ", Country)
        | where Country != "Australia"  // APAC focus - flag non-Australian activity
           or ClientIP in (
               _GetWatchlist('HSO-SuspiciousIPs')
               | project SearchKey
           )
        | summarize 
            ActivityCount = count(),
            UniqueOperations = dcount(Operation),
            Operations = make_set(Operation),
            Countries = make_set(Country)
            by UserId, ClientIP, bin(TimeGenerated, 30m)
        | where ActivityCount > 20 or UniqueOperations > 5
        | extend RiskScore = case(
            ActivityCount > 100, "High",
            ActivityCount > 50, "Medium",
            "Low"
        )
        | project TimeGenerated, UserId, ClientIP, ActivityCount, UniqueOperations, Operations, Countries, RiskScore
        | order by ActivityCount desc
      EOT
      queryFrequency = "PT1H"
      queryPeriod = "PT1H"
      triggerOperator = "GreaterThan"
      triggerThreshold = 0
      suppressionDuration = "PT1H"
      suppressionEnabled = false
      tactics = ["Collection", "Exfiltration"]
      techniques = ["T1114", "T1020"]
      incidentConfiguration = {
        createIncident = true
        groupingConfiguration = {
          enabled = true
          reopenClosedIncident = false
          lookbackDuration = "PT2H"
          matchingMethod = "AllEntities"
          groupByEntities = ["Account", "IP"]
          groupByAlertDetails = []
          groupByCustomDetails = []
        }
      }
      eventGroupingSettings = {
        aggregationKind = "SingleAlert"
      }
      entityMappings = [
        {
          entityType = "Account"
          fieldMappings = [
            {
              identifier = "Name"
              columnName = "UserId"
            }
          ]
        },
        {
          entityType = "IP"
          fieldMappings = [
            {
              identifier = "Address"
              columnName = "ClientIP"
            }
          ]
        }
      ]
    }
  })
}