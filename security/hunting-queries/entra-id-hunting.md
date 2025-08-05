# Entra ID Hunting Queries for Microsoft Sentinel
# These queries help proactively hunt for threats in Entra ID environments

## 1. Suspicious Sign-in Patterns

### Multiple Failed Logins from Same IP but Different Users
```kql
SigninLogs
| where TimeGenerated > ago(1d)
| where ResultType != 0
| summarize FailedUsers = dcount(UserPrincipalName), FailedAttempts = count() by IPAddress, bin(TimeGenerated, 1h)
| where FailedUsers > 5 and FailedAttempts > 20
| order by FailedAttempts desc
```

### Password Spray Attack Detection
```kql
SigninLogs
| where TimeGenerated > ago(1d)
| where ResultType == 50126 // Invalid username or password
| summarize UniqueUsers = dcount(UserPrincipalName), AttemptCount = count() by IPAddress, bin(TimeGenerated, 1h)
| where UniqueUsers > 10 and AttemptCount > 20
| project TimeGenerated, IPAddress, UniqueUsers, AttemptCount
| order by UniqueUsers desc
```

### Sign-ins from TOR Exit Nodes
```kql
let TorExitNodes = externaldata(IPAddress: string)
[@"https://check.torproject.org/api/bulk"] with (format="txt");
SigninLogs
| where TimeGenerated > ago(7d)
| where ResultType == 0
| join kind=inner TorExitNodes on $left.IPAddress == $right.IPAddress
| project TimeGenerated, UserPrincipalName, IPAddress, AppDisplayName, LocationDetails
```

## 2. Privilege Escalation Hunting

### Unusual Administrative Activity
```kql
AuditLogs
| where TimeGenerated > ago(7d)
| where Category == "RoleManagement"
| where OperationName in ("Add member to role", "Add eligible member to role")
| extend InitiatedByUser = tostring(InitiatedBy.user.userPrincipalName)
| extend TargetUser = tostring(TargetResources[0].userPrincipalName)
| extend RoleName = tostring(TargetResources[1].displayName)
| where RoleName contains "Admin"
| summarize AdminActivities = count() by InitiatedByUser, bin(TimeGenerated, 1d)
| where AdminActivities > 5
```

### Service Principal with Excessive Permissions
```kql
AuditLogs
| where TimeGenerated > ago(30d)
| where OperationName == "Add app role assignment grant to service principal"
| extend ServicePrincipal = tostring(TargetResources[0].displayName)
| extend Permission = tostring(TargetResources[1].displayName)
| summarize Permissions = make_set(Permission), PermissionCount = dcount(Permission) by ServicePrincipal
| where PermissionCount > 10
| order by PermissionCount desc
```

## 3. Data Exfiltration Hunting

### Unusual File Downloads
```kql
OfficeActivity
| where TimeGenerated > ago(7d)
| where Operation in ("FileDownloaded", "FileAccessed")
| summarize FileAccess = count(), UniqueFiles = dcount(SourceFileName) by UserId, bin(TimeGenerated, 1h)
| where FileAccess > 50 or UniqueFiles > 20
| order by FileAccess desc
```

### Bulk Email Operations
```kql
OfficeActivity
| where TimeGenerated > ago(1d)
| where Operation in ("Send", "SendAs", "SendOnBehalf")
| summarize EmailsSent = count() by UserId, bin(TimeGenerated, 1h)
| where EmailsSent > 100
| order by EmailsSent desc
```

## 4. Account Compromise Indicators

### Impossible Travel Detection
```kql
SigninLogs
| where TimeGenerated > ago(1d)
| where ResultType == 0
| extend LocationDetails = LocationDetails_dynamic
| extend Country = tostring(LocationDetails.countryOrRegion)
| extend City = tostring(LocationDetails.city)
| where isnotempty(Country) and isnotempty(City)
| project UserPrincipalName, TimeGenerated, Country, City, IPAddress
| order by UserPrincipalName, TimeGenerated asc
| extend PrevCountry = prev(Country, 1), PrevCity = prev(City, 1), PrevTime = prev(TimeGenerated, 1)
| extend TimeDiff = datetime_diff('minute', TimeGenerated, PrevTime)
| where UserPrincipalName == prev(UserPrincipalName, 1)
| where Country != PrevCountry
| where TimeDiff < 360 // Less than 6 hours between countries
| project UserPrincipalName, TimeGenerated, Country, PrevCountry, TimeDiff, IPAddress
```

### Concurrent Sessions from Different Locations
```kql
SigninLogs
| where TimeGenerated > ago(1d)
| where ResultType == 0
| extend LocationDetails = LocationDetails_dynamic
| extend Country = tostring(LocationDetails.countryOrRegion)
| project UserPrincipalName, TimeGenerated, Country, IPAddress, SessionId
| join kind=inner (
    SigninLogs
    | where TimeGenerated > ago(1d)
    | where ResultType == 0
    | extend LocationDetails = LocationDetails_dynamic
    | extend Country = tostring(LocationDetails.countryOrRegion)
    | project UserPrincipalName, TimeGenerated, Country, IPAddress, SessionId
) on UserPrincipalName
| where Country != Country1
| where abs(datetime_diff('minute', TimeGenerated, TimeGenerated1)) < 30
| project UserPrincipalName, TimeGenerated, Country, Country1, IPAddress, IPAddress1
```

## 5. Application and API Abuse

### Excessive API Calls
```kql
AADServicePrincipalSignInLogs
| where TimeGenerated > ago(1d)
| summarize RequestCount = count() by AppId, AppDisplayName, bin(TimeGenerated, 1h)
| where RequestCount > 1000
| order by RequestCount desc
```

### Unusual OAuth Application Activity
```kql
AuditLogs
| where TimeGenerated > ago(7d)
| where OperationName == "Consent to application"
| extend App = tostring(TargetResources[0].displayName)
| extend User = tostring(InitiatedBy.user.userPrincipalName)
| extend Permissions = tostring(TargetResources[0].modifiedProperties)
| where Permissions contains "high-privilege"
| project TimeGenerated, User, App, Permissions
```