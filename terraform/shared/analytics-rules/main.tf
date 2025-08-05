# Analytics Rules Module for Microsoft Sentinel HSO Offering

terraform {
  required_providers {
    azapi = {
      source  = "Azure/azapi"
      version = "~> 1.10"
    }
  }
}

# Entra ID Analytics Rules
resource "azapi_resource" "entra_id_suspicious_signin" {
  count     = var.enable_entra_id_rules ? 1 : 0
  type      = "Microsoft.SecurityInsights/alertRules@2023-02-01"
  name      = "${var.rule_name_prefix}EntraID-SuspiciousSignIn"
  parent_id = var.sentinel_workspace_id

  body = jsonencode({
    kind = "Scheduled"
    properties = {
      displayName = "${var.rule_name_prefix}Entra ID - Suspicious Sign-in Activity"
      description = "Detects suspicious sign-in activities including impossible travel, unfamiliar locations, and high-risk sign-ins"
      severity = "Medium"
      enabled = true
      query = <<-EOT
        SigninLogs
        | where TimeGenerated > ago(1h)
        | where ResultType == 0  // Successful sign-ins
        | where RiskLevelDuringSignIn in ("medium", "high") or RiskLevelAggregated in ("medium", "high")
           or LocationDetails.countryOrRegion != "Australia"  // APAC focus - flag non-Australian logins
           or IPAddress in (
               _GetWatchlist('HSO-SuspiciousIPs')
               | project SearchKey
           )
        | extend GeoInfo = strcat(LocationDetails.countryOrRegion, " - ", LocationDetails.city)
        | project TimeGenerated, UserPrincipalName, IPAddress, GeoInfo, RiskLevelDuringSignIn, RiskLevelAggregated, AppDisplayName, ClientAppUsed
        | order by TimeGenerated desc
      EOT
      queryFrequency = "PT1H"
      queryPeriod = "PT1H"
      triggerOperator = "GreaterThan"
      triggerThreshold = 0
      suppressionDuration = "PT1H"
      suppressionEnabled = false
      tactics = ["InitialAccess", "CredentialAccess"]
      techniques = ["T1078", "T1110"]
      alertRuleTemplateName = null
      incidentConfiguration = {
        createIncident = true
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