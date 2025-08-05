# OWASP Top 10 Security Hunting Queries
# These queries help identify threats based on the OWASP Top 10 security risks

## 1. A01:2021 – Broken Access Control

### Privilege Escalation Attempts
```kql
AuditLogs
| where TimeGenerated > ago(7d)
| where OperationName in ("Add member to role", "Add eligible member to role")
| extend InitiatedByUser = tostring(InitiatedBy.user.userPrincipalName)
| extend TargetUser = tostring(TargetResources[0].userPrincipalName)
| extend RoleName = tostring(TargetResources[1].displayName)
| where RoleName contains "Admin" or RoleName contains "Privileged"
| summarize RoleAdditions = count() by InitiatedByUser, bin(TimeGenerated, 1h)
| where RoleAdditions > 5
```

### Unauthorized Resource Access
```kql
AzureActivity
| where TimeGenerated > ago(1d)
| where ActivityStatusValue == "Failure"
| where OperationNameValue contains "write" or OperationNameValue contains "delete"
| summarize FailedOperations = count() by Caller, ResourceGroup, bin(TimeGenerated, 1h)
| where FailedOperations > 10
```

### Cross-Tenant Resource Access
```kql
AzureActivity
| where TimeGenerated > ago(7d)
| where CallerIpAddress !startswith "10." and CallerIpAddress !startswith "192.168." and CallerIpAddress !startswith "172."
| extend CallerTenant = extract(@"@([^\.]+)", 1, Caller)
| where isnotempty(CallerTenant)
| summarize UniqueResources = dcount(ResourceId) by Caller, CallerTenant, bin(TimeGenerated, 1d)
| where UniqueResources > 10
```

## 2. A02:2021 – Cryptographic Failures

### Weak Encryption Detection
```kql
AzureDiagnostics
| where TimeGenerated > ago(1d)
| where Category == "ApplicationGatewayAccessLog" or Category == "FrontDoorAccessLog"
| where tls_version_s in ("TLSv1.0", "TLSv1.1") or ssl_protocol_s in ("TLSv1.0", "TLSv1.1")
| summarize WeakTLSConnections = count() by clientIP_s, bin(TimeGenerated, 1h)
| order by WeakTLSConnections desc
```

### Unencrypted Data Transmission
```kql
AzureDiagnostics
| where TimeGenerated > ago(1d)
| where Category == "ApplicationGatewayAccessLog"
| where httpMethod_s == "POST" and ssl_enabled_s == "off"
| project TimeGenerated, clientIP_s, requestUri_s, userAgent_s
```

### Certificate Expiration Warnings
```kql
AzureDiagnostics
| where TimeGenerated > ago(1d)
| where Category == "ApplicationGatewayAccessLog"
| where errorInfo_s contains "certificate" and errorInfo_s contains "expired"
| summarize CertificateErrors = count() by requestUri_s, bin(TimeGenerated, 1h)
```

## 3. A03:2021 – Injection

### SQL Injection Attempts
```kql
AzureDiagnostics
| where TimeGenerated > ago(1d)
| where Category in ("ApplicationGatewayFirewallLog", "FrontDoorWebApplicationFirewallLog")
| where action_s in ("Blocked", "Detected")
| where Message has_any ("SELECT", "UNION", "INSERT", "UPDATE", "DELETE", "DROP")
| where Message has_any ("'", "\"", "--", "/*", "*/")
| extend SourceIP = clientIP_s
| summarize SQLInjectionAttempts = count() by SourceIP, bin(TimeGenerated, 1h)
| order by SQLInjectionAttempts desc
```

### Command Injection Detection
```kql
AzureDiagnostics
| where TimeGenerated > ago(1d)
| where Category in ("ApplicationGatewayFirewallLog", "FrontDoorWebApplicationFirewallLog")
| where Message has_any ("cmd", "powershell", "bash", "sh", "/bin/", "system(", "exec(")
| extend SourceIP = clientIP_s
| project TimeGenerated, SourceIP, Message, requestUri_s
```

### LDAP Injection Attempts
```kql
AzureDiagnostics
| where TimeGenerated > ago(1d)
| where Category in ("ApplicationGatewayFirewallLog", "FrontDoorWebApplicationFirewallLog")
| where Message has_any ("(", ")", "*", "&", "|", "=", "!", "<", ">")
| where Message contains "ldap" or requestUri_s contains "ldap"
| extend SourceIP = clientIP_s
| project TimeGenerated, SourceIP, Message, requestUri_s
```

## 4. A04:2021 – Insecure Design

### Excessive Permissions Granted
```kql
AuditLogs
| where TimeGenerated > ago(30d)
| where OperationName == "Add app role assignment grant to service principal"
| extend App = tostring(TargetResources[0].displayName)
| extend Permission = tostring(TargetResources[1].displayName)
| summarize Permissions = make_set(Permission), PermissionCount = dcount(Permission) by App
| where PermissionCount > 20
| order by PermissionCount desc
```

### Overprivileged Service Accounts
```kql
SigninLogs
| where TimeGenerated > ago(30d)
| where UserType == "ServicePrincipal"
| join kind=inner (
    AuditLogs
    | where OperationName == "Add member to role"
    | where TargetResources[1].displayName contains "Admin"
) on $left.AppId == $right.TargetResources[0].id
| summarize AdminRoles = dcount(TargetResources[1].displayName) by AppDisplayName
| where AdminRoles > 3
```

## 5. A05:2021 – Security Misconfiguration

### Public Storage Container Access
```kql
StorageBlobLogs
| where TimeGenerated > ago(1d)
| where AuthenticationType == "Anonymous"
| summarize AnonymousAccess = count() by AccountName, ContainerName, bin(TimeGenerated, 1h)
| where AnonymousAccess > 10
```

### Insecure Network Security Group Rules
```kql
AzureActivity
| where TimeGenerated > ago(7d)
| where OperationNameValue == "Microsoft.Network/networkSecurityGroups/securityRules/write"
| where ActivityStatusValue == "Succeeded"
| extend NSGRule = Properties_d.networkSecurityGroup
| where Properties_d.access == "Allow" and Properties_d.sourceAddressPrefix == "*"
| project TimeGenerated, Caller, NSGRule, Properties_d
```

### Default Credentials Usage
```kql
SigninLogs
| where TimeGenerated > ago(7d)
| where UserPrincipalName in ("admin", "administrator", "root", "sa", "test", "guest")
| where ResultType == 0
| project TimeGenerated, UserPrincipalName, IPAddress, AppDisplayName
```

## 6. A06:2021 – Vulnerable and Outdated Components

### Outdated User Agents
```kql
AzureDiagnostics
| where TimeGenerated > ago(7d)
| where Category == "ApplicationGatewayAccessLog"
| where userAgent_s contains "Internet Explorer" or userAgent_s contains "MSIE"
| summarize OutdatedBrowsers = count() by userAgent_s, clientIP_s, bin(TimeGenerated, 1d)
| order by OutdatedBrowsers desc
```

### Legacy Authentication Protocols
```kql
SigninLogs
| where TimeGenerated > ago(7d)
| where ClientAppUsed in ("Exchange ActiveSync", "IMAP4", "POP3", "SMTP", "Legacy Auth")
| summarize LegacyAuth = count() by UserPrincipalName, ClientAppUsed, bin(TimeGenerated, 1d)
| order by LegacyAuth desc
```

## 7. A07:2021 – Identification and Authentication Failures

### Brute Force Attacks
```kql
SigninLogs
| where TimeGenerated > ago(1h)
| where ResultType != 0
| summarize FailedAttempts = count() by UserPrincipalName, IPAddress, bin(TimeGenerated, 5m)
| where FailedAttempts > 10
| order by FailedAttempts desc
```

### Password Spray Detection
```kql
SigninLogs
| where TimeGenerated > ago(1h)
| where ResultType == 50126  // Invalid username or password
| summarize UniqueUsers = dcount(UserPrincipalName), AttemptCount = count() by IPAddress, bin(TimeGenerated, 10m)
| where UniqueUsers > 10 and AttemptCount > 20
```

### Account Lockout Patterns
```kql
SigninLogs
| where TimeGenerated > ago(1d)
| where ResultType == 50053  // Account locked
| summarize LockoutCount = count() by UserPrincipalName, bin(TimeGenerated, 1h)
| where LockoutCount > 3
```

## 8. A08:2021 – Software and Data Integrity Failures

### Suspicious File Uploads
```kql
OfficeActivity
| where TimeGenerated > ago(1d)
| where Operation == "FileUploaded"
| where SourceFileExtension in (".exe", ".bat", ".ps1", ".vbs", ".scr", ".com")
| project TimeGenerated, UserId, SourceFileName, SourceFileExtension, Site_Url
```

### Unauthorized Code Deployment
```kql
AzureActivity
| where TimeGenerated > ago(7d)
| where OperationNameValue contains "deployments/write"
| where ActivityStatusValue == "Succeeded"
| extend DeploymentName = Properties_d.deploymentName
| summarize Deployments = count() by Caller, ResourceGroup, bin(TimeGenerated, 1d)
| where Deployments > 5
```

## 9. A09:2021 – Security Logging and Monitoring Failures

### Log Retention Policy Changes
```kql
AuditLogs
| where TimeGenerated > ago(30d)
| where OperationName contains "retention" or OperationName contains "diagnostic"
| where Category == "ApplicationManagement"
| project TimeGenerated, OperationName, InitiatedBy, TargetResources
```

### Audit Log Forwarding Failures
```kql
AzureDiagnostics
| where TimeGenerated > ago(1d)
| where Category == "AuditLogs"
| where Level == "Error"
| summarize ErrorCount = count() by bin(TimeGenerated, 1h)
| where ErrorCount > 10
```

### Monitoring Agent Failures
```kql
Heartbeat
| where TimeGenerated > ago(1h)
| summarize LastHeartbeat = max(TimeGenerated) by Computer
| where LastHeartbeat < ago(15m)
| project Computer, LastHeartbeat
```

## 10. A10:2021 – Server-Side Request Forgery (SSRF)

### Internal Network Scanning
```kql
AzureDiagnostics
| where TimeGenerated > ago(1d)
| where Category == "ApplicationGatewayAccessLog"
| where requestUri_s contains "127.0.0.1" or requestUri_s contains "localhost" or requestUri_s contains "169.254.169.254"
| project TimeGenerated, clientIP_s, requestUri_s, userAgent_s
```

### Metadata Service Access Attempts
```kql
AzureDiagnostics
| where TimeGenerated > ago(1d)
| where Category == "ApplicationGatewayAccessLog"
| where requestUri_s contains "169.254.169.254" or requestUri_s contains "metadata"
| project TimeGenerated, clientIP_s, requestUri_s, httpStatus_d
```

### DNS Rebinding Attacks
```kql
DnsEvents
| where TimeGenerated > ago(1d)
| where QueryType == "A"
| where Name contains "localhost" or Name contains "127.0.0.1"
| where ClientIP !startswith "127." and ClientIP !startswith "10." and ClientIP !startswith "192.168."
| project TimeGenerated, ClientIP, Name, QueryType
```