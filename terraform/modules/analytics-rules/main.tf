# Entra ID Analytics Rules

# Suspicious sign-in from unfamiliar location
resource "azurerm_sentinel_alert_rule_scheduled" "suspicious_signin_location" {
  count = var.enable_entra_id_rules ? 1 : 0

  name                       = "Suspicious Sign-in from Unfamiliar Location"
  log_analytics_workspace_id = var.workspace_id
  display_name               = "Suspicious Sign-in from Unfamiliar Location"
  description                = "Detects sign-ins from locations that are unfamiliar for the user"
  severity                   = "Medium"
  enabled                    = true
  
  query_frequency = "PT1H"
  query_period    = "P7D"
  
  trigger_operator  = "GreaterThan"
  trigger_threshold = 0
  
  query = <<EOT
SigninLogs
| where TimeGenerated > ago(1h)
| where ResultType == 0
| extend LocationDetails = LocationDetails_dynamic
| extend Country = tostring(LocationDetails.countryOrRegion)
| extend State = tostring(LocationDetails.state)
| extend City = tostring(LocationDetails.city)
| join kind=leftanti (
    SigninLogs
    | where TimeGenerated between (ago(7d) .. ago(1h))
    | where ResultType == 0
    | extend LocationDetails = LocationDetails_dynamic
    | extend Country = tostring(LocationDetails.countryOrRegion)
    | extend State = tostring(LocationDetails.state)
    | extend City = tostring(LocationDetails.city)
    | summarize by UserPrincipalName, Country, State, City
) on UserPrincipalName, Country, State, City
| where isnotempty(Country)
| project TimeGenerated, UserPrincipalName, Country, State, City, IPAddress, UserAgent, AppDisplayName
EOT

  entity_mapping {
    entity_type = "Account"
    field_mappings {
      identifier = "FullName"
      column_name = "UserPrincipalName"
    }
  }

  entity_mapping {
    entity_type = "IP"
    field_mappings {
      identifier = "Address"
      column_name = "IPAddress"
    }
  }

  tactics = ["InitialAccess", "CredentialAccess"]
}

# Multiple failed logins followed by success
resource "azurerm_sentinel_alert_rule_scheduled" "brute_force_success" {
  count = var.enable_entra_id_rules ? 1 : 0

  name                       = "Brute Force Attack Success After Multiple Failures"
  log_analytics_workspace_id = var.workspace_id
  display_name               = "Brute Force Attack Success After Multiple Failures"
  description                = "Detects successful login after multiple failed attempts"
  severity                   = "High"
  enabled                    = true
  
  query_frequency = "PT15M"
  query_period    = "PT1H"
  
  trigger_operator  = "GreaterThan"
  trigger_threshold = 0
  
  query = <<EOT
let FailureThreshold = 5;
let TimeWindow = 1h;
SigninLogs
| where TimeGenerated > ago(TimeWindow)
| where ResultType != 0
| summarize FailureCount = count() by UserPrincipalName, IPAddress, bin(TimeGenerated, 5m)
| where FailureCount >= FailureThreshold
| join kind=inner (
    SigninLogs
    | where TimeGenerated > ago(TimeWindow)
    | where ResultType == 0
    | project UserPrincipalName, IPAddress, SuccessTime = TimeGenerated
) on UserPrincipalName, IPAddress
| where SuccessTime > TimeGenerated
| project UserPrincipalName, IPAddress, FailureCount, SuccessTime
EOT

  entity_mapping {
    entity_type = "Account"
    field_mappings {
      identifier = "FullName"
      column_name = "UserPrincipalName"
    }
  }

  entity_mapping {
    entity_type = "IP"
    field_mappings {
      identifier = "Address"
      column_name = "IPAddress"
    }
  }

  tactics = ["CredentialAccess"]
}

# Privileged account sign-in from risky IP
resource "azurerm_sentinel_alert_rule_scheduled" "privileged_signin_risky_ip" {
  count = var.enable_entra_id_rules ? 1 : 0

  name                       = "Privileged Account Sign-in from Risky IP"
  log_analytics_workspace_id = var.workspace_id
  display_name               = "Privileged Account Sign-in from Risky IP"
  description                = "Detects privileged account sign-ins from known risky IP addresses"
  severity                   = "High"
  enabled                    = true
  
  query_frequency = "PT15M"
  query_period    = "PT15M"
  
  trigger_operator  = "GreaterThan"
  trigger_threshold = 0
  
  query = <<EOT
let PrivilegedRoles = dynamic(["Global Administrator", "Privileged Role Administrator", "User Administrator", "Application Administrator"]);
SigninLogs
| where TimeGenerated > ago(15m)
| where ResultType == 0
| where RiskLevelDuringSignIn in ("high", "medium")
| join kind=inner (
    AuditLogs
    | where TimeGenerated > ago(30d)
    | where OperationName == "Add member to role"
    | extend RoleName = tostring(TargetResources[0].displayName)
    | where RoleName in (PrivilegedRoles)
    | extend UserPrincipalName = tostring(TargetResources[1].userPrincipalName)
    | project UserPrincipalName, RoleName
    | distinct UserPrincipalName, RoleName
) on UserPrincipalName
| project TimeGenerated, UserPrincipalName, IPAddress, RiskLevelDuringSignIn, RoleName, AppDisplayName
EOT

  entity_mapping {
    entity_type = "Account"
    field_mappings {
      identifier = "FullName"
      column_name = "UserPrincipalName"
    }
  }

  entity_mapping {
    entity_type = "IP"
    field_mappings {
      identifier = "Address"
      column_name = "IPAddress"
    }
  }

  tactics = ["InitialAccess", "PrivilegeEscalation"]
}

# Dynamics 365 Analytics Rules

# Unusual Dynamics 365 data export
resource "azurerm_sentinel_alert_rule_scheduled" "d365_unusual_export" {
  count = var.enable_dynamics365_rules ? 1 : 0

  name                       = "Unusual Dynamics 365 Data Export"
  log_analytics_workspace_id = var.workspace_id
  display_name               = "Unusual Dynamics 365 Data Export"
  description                = "Detects unusual data export activities in Dynamics 365"
  severity                   = "Medium"
  enabled                    = true
  
  query_frequency = "PT1H"
  query_period    = "P7D"
  
  trigger_operator  = "GreaterThan"
  trigger_threshold = 0
  
  query = <<EOT
AuditLogs
| where TimeGenerated > ago(1h)
| where OperationName contains "export" or OperationName contains "download"
| where TargetResources[0].type == "Application"
| where AdditionalDetails has "Dynamics"
| extend UserPrincipalName = tostring(InitiatedBy.user.userPrincipalName)
| extend IPAddress = tostring(InitiatedBy.user.ipAddress)
| summarize ExportCount = count() by UserPrincipalName, IPAddress, bin(TimeGenerated, 1h)
| join kind=leftanti (
    AuditLogs
    | where TimeGenerated between (ago(7d) .. ago(1h))
    | where OperationName contains "export" or OperationName contains "download"
    | where TargetResources[0].type == "Application"
    | where AdditionalDetails has "Dynamics"
    | extend UserPrincipalName = tostring(InitiatedBy.user.userPrincipalName)
    | summarize AvgExports = avg(todouble(1)) by UserPrincipalName
    | where AvgExports > 5
) on UserPrincipalName
| where ExportCount > 10
EOT

  entity_mapping {
    entity_type = "Account"
    field_mappings {
      identifier = "FullName"
      column_name = "UserPrincipalName"
    }
  }

  entity_mapping {
    entity_type = "IP"
    field_mappings {
      identifier = "Address"
      column_name = "IPAddress"
    }
  }

  tactics = ["Collection", "Exfiltration"]
}

# OWASP Top 10 Rules

# SQL Injection attempts
resource "azurerm_sentinel_alert_rule_scheduled" "sql_injection_attempts" {
  count = var.enable_owasp_rules ? 1 : 0

  name                       = "SQL Injection Attempts"
  log_analytics_workspace_id = var.workspace_id
  display_name               = "SQL Injection Attempts - OWASP A03"
  description                = "Detects potential SQL injection attempts in web applications"
  severity                   = "High"
  enabled                    = true
  
  query_frequency = "PT15M"
  query_period    = "PT15M"
  
  trigger_operator  = "GreaterThan"
  trigger_threshold = 0
  
  query = <<EOT
AzureDiagnostics
| where TimeGenerated > ago(15m)
| where Category == "ApplicationGatewayFirewallLog" or Category == "FrontDoorWebApplicationFirewallLog"
| where action_s == "Blocked" or action_s == "Detected"
| where Message has_any ("SELECT", "UNION", "INSERT", "UPDATE", "DELETE", "DROP", "exec", "EXEC")
| where Message has_any ("'", "\"", "--", "/*", "*/", "xp_", "sp_")
| extend SourceIP = clientIP_s
| extend UserAgent = userAgent_s
| project TimeGenerated, SourceIP, UserAgent, Message, requestUri_s
EOT

  entity_mapping {
    entity_type = "IP"
    field_mappings {
      identifier = "Address"
      column_name = "SourceIP"
    }
  }

  tactics = ["InitialAccess", "Execution"]
}

# Excessive authentication failures
resource "azurerm_sentinel_alert_rule_scheduled" "auth_failures_owasp" {
  count = var.enable_owasp_rules ? 1 : 0

  name                       = "Excessive Authentication Failures - OWASP A07"
  log_analytics_workspace_id = var.workspace_id
  display_name               = "Excessive Authentication Failures - OWASP A07"
  description                = "Detects excessive authentication failures indicating potential brute force attacks"
  severity                   = "Medium"
  enabled                    = true
  
  query_frequency = "PT15M"
  query_period    = "PT15M"
  
  trigger_operator  = "GreaterThan"
  trigger_threshold = 0
  
  query = <<EOT
SigninLogs
| where TimeGenerated > ago(15m)
| where ResultType != 0
| summarize FailureCount = count() by UserPrincipalName, IPAddress, bin(TimeGenerated, 5m)
| where FailureCount > 10
| project TimeGenerated, UserPrincipalName, IPAddress, FailureCount
EOT

  entity_mapping {
    entity_type = "Account"
    field_mappings {
      identifier = "FullName"
      column_name = "UserPrincipalName"
    }
  }

  entity_mapping {
    entity_type = "IP"
    field_mappings {
      identifier = "Address"
      column_name = "IPAddress"
    }
  }

  tactics = ["CredentialAccess"]
}