# Dynamics 365 Security Hunting Queries
# These queries help identify suspicious activities in Dynamics 365 environments

## 1. Data Access and Export Monitoring

### Unusual Data Export Activities
```kql
OfficeActivity
| where TimeGenerated > ago(7d)
| where Workload == "CRM"
| where Operation in ("Export", "BulkExport", "DataExport")
| summarize ExportCount = count(), UniqueEntities = dcount(ObjectId) by UserId, bin(TimeGenerated, 1h)
| where ExportCount > 10 or UniqueEntities > 5
| order by ExportCount desc
```

### Mass Record Access
```kql
OfficeActivity
| where TimeGenerated > ago(1d)
| where Workload == "CRM"
| where Operation == "Retrieve"
| summarize RecordAccess = count(), UniqueEntities = dcount(ObjectId) by UserId, bin(TimeGenerated, 1h)
| where RecordAccess > 100
| order by RecordAccess desc
```

### Privileged Operations by Non-Admin Users
```kql
OfficeActivity
| where TimeGenerated > ago(7d)
| where Workload == "CRM"
| where Operation in ("Create", "Update", "Delete", "Assign", "Share")
| where ObjectId contains "systemuser" or ObjectId contains "role" or ObjectId contains "privilege"
| extend User = UserId
| join kind=leftanti (
    // Exclude known admin users (customize this list)
    datatable(AdminUser: string) [
        "admin@company.com",
        "sysadmin@company.com"
    ]
) on $left.User == $right.AdminUser
| project TimeGenerated, UserId, Operation, ObjectId, SourceRecordId
```

## 2. Authentication and Access Anomalies

### Off-Hours Dynamics 365 Access
```kql
OfficeActivity
| where TimeGenerated > ago(7d)
| where Workload == "CRM"
| extend Hour = hourofday(TimeGenerated)
| where Hour < 6 or Hour > 22  // Outside business hours
| summarize Activities = count() by UserId, bin(TimeGenerated, 1d)
| where Activities > 5
| order by Activities desc
```

### Access from Unusual Geographic Locations
```kql
OfficeActivity
| where TimeGenerated > ago(7d)
| where Workload == "CRM"
| where isnotempty(ClientIP)
| extend Country = geo_info_from_ip_address(ClientIP).country
| summarize Countries = make_set(Country) by UserId
| where array_length(Countries) > 2
| project UserId, Countries
```

### Concurrent Sessions from Different IPs
```kql
OfficeActivity
| where TimeGenerated > ago(1d)
| where Workload == "CRM"
| project UserId, TimeGenerated, ClientIP
| join kind=inner (
    OfficeActivity
    | where TimeGenerated > ago(1d)
    | where Workload == "CRM"
    | project UserId, TimeGenerated, ClientIP
) on UserId
| where ClientIP != ClientIP1
| where abs(datetime_diff('minute', TimeGenerated, TimeGenerated1)) < 30
| project UserId, TimeGenerated, ClientIP, ClientIP1
```

## 3. Data Manipulation and Integrity

### Bulk Record Modifications
```kql
OfficeActivity
| where TimeGenerated > ago(7d)
| where Workload == "CRM"
| where Operation in ("Update", "Delete")
| summarize ModificationCount = count() by UserId, ObjectId, bin(TimeGenerated, 1h)
| where ModificationCount > 50
| order by ModificationCount desc
```

### Deletion of Critical Records
```kql
OfficeActivity
| where TimeGenerated > ago(30d)
| where Workload == "CRM"
| where Operation == "Delete"
| where ObjectId in ("account", "contact", "opportunity", "quote", "invoice")
| summarize DeletionCount = count() by UserId, ObjectId, bin(TimeGenerated, 1d)
| where DeletionCount > 10
| order by DeletionCount desc
```

### Privilege Escalation in Dynamics 365
```kql
OfficeActivity
| where TimeGenerated > ago(7d)
| where Workload == "CRM"
| where Operation in ("AddMembers", "SetParentTeam", "AddPrivileges")
| where ObjectId contains "role" or ObjectId contains "team"
| project TimeGenerated, UserId, Operation, ObjectId, SourceRecordId
```

## 4. Integration and API Abuse

### Excessive API Calls
```kql
OfficeActivity
| where TimeGenerated > ago(1d)
| where Workload == "CRM"
| where Operation == "Retrieve" or Operation == "RetrieveMultiple"
| summarize APICallCount = count() by UserId, ClientIP, bin(TimeGenerated, 1h)
| where APICallCount > 500
| order by APICallCount desc
```

### Unusual Integration Patterns
```kql
OfficeActivity
| where TimeGenerated > ago(7d)
| where Workload == "CRM"
| where UserAgent contains "Bot" or UserAgent contains "API" or UserAgent contains "Service"
| summarize IntegrationCalls = count(), UniqueOperations = dcount(Operation) by UserId, UserAgent, bin(TimeGenerated, 1d)
| where IntegrationCalls > 1000
| order by IntegrationCalls desc
```

## 5. Security Configuration Changes

### Security Role Modifications
```kql
OfficeActivity
| where TimeGenerated > ago(30d)
| where Workload == "CRM"
| where Operation in ("Create", "Update", "Delete")
| where ObjectId == "role" or ObjectId == "privilege"
| project TimeGenerated, UserId, Operation, ObjectId, SourceRecordId, ExtendedProperties
```

### Business Unit Structure Changes
```kql
OfficeActivity
| where TimeGenerated > ago(30d)
| where Workload == "CRM"
| where Operation in ("Create", "Update", "Delete")
| where ObjectId == "businessunit"
| project TimeGenerated, UserId, Operation, ObjectId, SourceRecordId
```

### System Settings Modifications
```kql
OfficeActivity
| where TimeGenerated > ago(30d)
| where Workload == "CRM"
| where Operation == "Update"
| where ObjectId == "organization" or ObjectId == "systemsettings"
| project TimeGenerated, UserId, Operation, ObjectId, ExtendedProperties
```

## 6. Financial Data Access

### Access to Financial Records
```kql
OfficeActivity
| where TimeGenerated > ago(7d)
| where Workload == "CRM"
| where ObjectId in ("invoice", "quote", "salesorder", "account", "opportunity")
| where Operation in ("Retrieve", "RetrieveMultiple")
| summarize FinancialAccess = count() by UserId, ObjectId, bin(TimeGenerated, 1d)
| where FinancialAccess > 100
| order by FinancialAccess desc
```

### Unusual Financial Transaction Patterns
```kql
OfficeActivity
| where TimeGenerated > ago(30d)
| where Workload == "CRM"
| where ObjectId in ("invoice", "payment", "receipt")
| where Operation in ("Create", "Update")
| summarize TransactionCount = count() by UserId, bin(TimeGenerated, 1d)
| where TransactionCount > 20
| order by TransactionCount desc
```

## 7. Data Loss Prevention

### Large Data Retrievals
```kql
OfficeActivity
| where TimeGenerated > ago(1d)
| where Workload == "CRM"
| where Operation == "RetrieveMultiple"
| summarize LargeRetrievals = count() by UserId, bin(TimeGenerated, 1h)
| where LargeRetrievals > 50
| order by LargeRetrievals desc
```

### Sensitive Data Access Patterns
```kql
OfficeActivity
| where TimeGenerated > ago(7d)
| where Workload == "CRM"
| where ObjectId in ("contact", "account", "lead")  // Entities likely to contain PII
| where Operation in ("Retrieve", "RetrieveMultiple")
| summarize SensitiveAccess = count(), UniqueRecords = dcount(SourceRecordId) by UserId, bin(TimeGenerated, 1d)
| where UniqueRecords > 1000
| order by UniqueRecords desc
```