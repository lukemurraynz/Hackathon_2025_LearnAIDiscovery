# Microsoft Sentinel Compliance Framework - Essential Eight
# Australian Cyber Security Centre's Essential Eight mitigation strategies

## Overview

The Essential Eight is a prioritized list of mitigation strategies to help organizations protect themselves against cyber threats. This document maps Microsoft Sentinel's security monitoring capabilities to each of the Essential Eight controls.

## Essential Eight Strategies

### 1. Application Control

**Objective:** Prevent execution of unapproved/malicious programs

**Sentinel Implementation:**
- Monitor application execution through Windows Security Events
- Track PowerShell execution and script blocks
- Monitor executable file creation and execution

**Analytics Rules:**
```kql
// Unsigned executable execution
DeviceProcessEvents
| where TimeGenerated > ago(1h)
| where InitiatingProcessSignatureStatus != "Valid"
| where ProcessCommandLine !has "Microsoft"
| project TimeGenerated, DeviceName, ProcessCommandLine, InitiatingProcessFileName
```

**Data Sources Required:**
- Microsoft Defender for Endpoint
- Windows Security Events (4688, 4689)
- Sysmon Events

### 2. Patch Applications

**Objective:** Patch security vulnerabilities in applications

**Sentinel Implementation:**
- Monitor patch installation status
- Track vulnerable application versions
- Alert on critical security updates

**Analytics Rules:**
```kql
// Missing critical patches
Update
| where TimeGenerated > ago(7d)
| where UpdateState == "Needed"
| where Classification == "Critical Updates" or Classification == "Security Updates"
| summarize MissingPatches = count() by Computer, Product
| where MissingPatches > 0
```

**Monitoring Queries:**
```kql
// Patch installation tracking
UpdateSummary
| where TimeGenerated > ago(30d)
| summarize 
    TotalNeeded = countif(UpdateState == "Needed"),
    TotalInstalled = countif(UpdateState == "NotNeeded"),
    ComplianceRate = round(todouble(countif(UpdateState == "NotNeeded")) / todouble(count()) * 100, 2)
by Computer
```

### 3. Configure Microsoft Office Macro Settings

**Objective:** Configure Microsoft Office macro settings to block macros from the internet

**Sentinel Implementation:**
- Monitor macro execution events
- Track Office document opening with macros
- Alert on suspicious macro activity

**Analytics Rules:**
```kql
// Suspicious macro execution
OfficeActivity
| where TimeGenerated > ago(1h)
| where Operation in ("FileMalwareDetected", "FileOrgMalwareDetected")
| where OfficeWorkload in ("Exchange", "SharePoint", "OneDrive")
| extend ThreatType = extractjson("$.ThreatType", ExtendedProperties)
| where ThreatType contains "Macro"
```

**Hunting Queries:**
```kql
// Office documents with macros from external sources
DeviceFileEvents
| where TimeGenerated > ago(24h)
| where FileOriginUrl != ""
| where FileName endswith ".docm" or FileName endswith ".xlsm" or FileName endswith ".pptm"
| project TimeGenerated, DeviceName, FileName, FileOriginUrl, InitiatingProcessAccountName
```

### 4. User Application Hardening

**Objective:** Configure web browsers and Microsoft Office to block unnecessary features

**Sentinel Implementation:**
- Monitor browser security settings
- Track plugin installations
- Alert on security setting modifications

**Analytics Rules:**
```kql
// Browser security settings modification
DeviceRegistryEvents
| where TimeGenerated > ago(1h)
| where RegistryKey contains "Software\\Microsoft\\Internet Explorer\\Security"
| or RegistryKey contains "Software\\Google\\Chrome\\PreferenceMACs"
| project TimeGenerated, DeviceName, RegistryKey, RegistryValueName, PreviousRegistryValueData, RegistryValueData
```

### 5. Restrict Administrative Privileges

**Objective:** Restrict administrative privileges to operating systems and applications

**Sentinel Implementation:**
- Monitor privileged account usage
- Track administrative operations
- Alert on privilege escalation

**Analytics Rules:**
```kql
// Privileged account logon outside business hours
SigninLogs
| where TimeGenerated > ago(1h)
| extend Hour = hourofday(TimeGenerated)
| where Hour < 6 or Hour > 22
| join kind=inner (
    AuditLogs
    | where OperationName == "Add member to role"
    | where TargetResources[1].displayName contains "Admin"
    | extend UserPrincipalName = tostring(TargetResources[0].userPrincipalName)
    | distinct UserPrincipalName
) on UserPrincipalName
```

**Monitoring Queries:**
```kql
// Administrative privilege usage tracking
SecurityEvent
| where TimeGenerated > ago(24h)
| where EventID == 4672  // Special privileges assigned to new logon
| where SubjectUserName !in ("SYSTEM", "LOCAL SERVICE", "NETWORK SERVICE")
| summarize AdminActivities = count() by SubjectUserName, Computer, bin(TimeGenerated, 1h)
```

### 6. Patch Operating Systems

**Objective:** Patch security vulnerabilities in operating systems

**Sentinel Implementation:**
- Monitor OS patch status
- Track system update installations
- Alert on missing critical OS patches

**Analytics Rules:**
```kql
// Critical OS patches missing for extended period
Update
| where TimeGenerated > ago(7d)
| where UpdateState == "Needed"
| where Classification == "Critical Updates"
| where Product contains "Windows"
| join kind=inner (
    Update
    | where TimeGenerated > ago(30d)
    | where UpdateState == "Needed"
    | summarize FirstSeen = min(TimeGenerated) by Computer, Title
    | where FirstSeen < ago(14d)
) on Computer, Title
```

### 7. Multi-factor Authentication

**Objective:** Multi-factor authentication for users, particularly privileged users and remote access

**Sentinel Implementation:**
- Monitor MFA usage and bypass attempts
- Track authentication methods
- Alert on MFA failures and bypasses

**Analytics Rules:**
```kql
// MFA bypass attempts
SigninLogs
| where TimeGenerated > ago(1h)
| where MfaDetail.authMethod == "Previously satisfied"
| where RiskLevelDuringSignIn in ("medium", "high")
| project TimeGenerated, UserPrincipalName, IPAddress, RiskLevelDuringSignIn, ConditionalAccessPolicies
```

**Monitoring Queries:**
```kql
// MFA compliance rate
SigninLogs
| where TimeGenerated > ago(7d)
| where ResultType == 0
| extend MFAUsed = iff(AuthenticationRequirement == "multiFactorAuthentication", "Yes", "No")
| summarize 
    TotalLogins = count(),
    MFALogins = countif(MFAUsed == "Yes"),
    MFAComplianceRate = round(todouble(countif(MFAUsed == "Yes")) / todouble(count()) * 100, 2)
by bin(TimeGenerated, 1d)
```

### 8. Regular Backups

**Objective:** Regular backups of important data and software

**Sentinel Implementation:**
- Monitor backup job status
- Track backup failures and successes
- Alert on backup policy violations

**Analytics Rules:**
```kql
// Backup failures
AzureDiagnostics
| where TimeGenerated > ago(24h)
| where Category == "AzureBackupReport"
| where SchemaVersion_s == "V2"
| where OperationName == "Job"
| where JobStatus_s in ("Failed", "Cancelled")
| project TimeGenerated, BackupItemUniqueId_s, JobStatus_s, JobFailureCode_s
```

**Monitoring Queries:**
```kql
// Backup compliance tracking
AzureDiagnostics
| where TimeGenerated > ago(7d)
| where Category == "AzureBackupReport"
| where OperationName == "BackupItem"
| summarize 
    LastSuccessfulBackup = max(TimeGenerated),
    BackupJobs = count()
by BackupItemUniqueId_s
| extend DaysSinceLastBackup = datetime_diff('day', now(), LastSuccessfulBackup)
| where DaysSinceLastBackup > 7
```

## Essential Eight Maturity Levels

### Maturity Level 1 (ML1) - Basic Implementation

**Requirements:**
- [ ] Application control implemented on high-risk systems
- [ ] Applications patched within 2 weeks
- [ ] Office macros disabled from internet
- [ ] Web browser security settings implemented
- [ ] Privileged access limited
- [ ] OS patches applied within 1 month
- [ ] MFA for privileged users
- [ ] Daily backups with quarterly testing

### Maturity Level 2 (ML2) - Enhanced Implementation

**Requirements:**
- [ ] Application control on all workstations
- [ ] Applications patched within 48 hours
- [ ] Office macros from untrusted sources blocked
- [ ] Additional browser hardening
- [ ] Privileged access management
- [ ] OS patches within 2 weeks
- [ ] MFA for all users
- [ ] Daily backups with monthly testing

### Maturity Level 3 (ML3) - Advanced Implementation

**Requirements:**
- [ ] Application control on all systems
- [ ] Applications patched within 48 hours (extreme risk)
- [ ] Microsoft Office hardened
- [ ] Additional security controls
- [ ] Just-in-time administration
- [ ] OS patches within 48 hours (extreme risk)
- [ ] MFA with additional verification
- [ ] Continuous backup validation

## Dashboard and Reporting

### Essential Eight Compliance Dashboard
```kql
// Essential Eight compliance summary
let E8Compliance = datatable(Strategy: string, Compliance: real) [
    "Application Control", 85.5,
    "Patch Applications", 92.3,
    "Configure Office Macros", 78.9,
    "User Application Hardening", 88.7,
    "Restrict Admin Privileges", 91.2,
    "Patch Operating Systems", 89.4,
    "Multi-factor Authentication", 94.6,
    "Regular Backups", 87.8
];
E8Compliance
| extend ComplianceStatus = iff(Compliance >= 90, "Good", iff(Compliance >= 80, "Adequate", "Needs Improvement"))
| project Strategy, Compliance, ComplianceStatus
```

### Monthly Essential Eight Report
```kql
// Monthly compliance trends
union
    (Update | where TimeGenerated > ago(30d) | summarize Compliance = round(100.0 - (todouble(countif(UpdateState == "Needed")) / todouble(count()) * 100), 1) by bin(TimeGenerated, 1d) | extend Strategy = "Patching"),
    (SigninLogs | where TimeGenerated > ago(30d) and ResultType == 0 | summarize Compliance = round(todouble(countif(AuthenticationRequirement == "multiFactorAuthentication")) / todouble(count()) * 100, 1) by bin(TimeGenerated, 1d) | extend Strategy = "MFA")
| render timechart
```

## Key Performance Indicators (KPIs)

1. **Application Control:** > 95% of systems with application control enabled
2. **Patch Management:** > 95% of critical patches applied within SLA
3. **Macro Protection:** > 98% of Office documents scanned for macros
4. **User Hardening:** > 90% of browsers properly configured
5. **Privilege Management:** < 5% of users with administrative privileges
6. **OS Patching:** > 95% of systems up to date
7. **MFA Adoption:** > 99% of privileged accounts using MFA
8. **Backup Success:** > 95% backup success rate

## Implementation Checklist

- [ ] Deploy Microsoft Defender for Endpoint
- [ ] Configure Windows Update for Business
- [ ] Implement Office 365 ATP
- [ ] Deploy browser security baselines
- [ ] Implement Privileged Identity Management (PIM)
- [ ] Configure Azure AD MFA
- [ ] Set up Azure Backup monitoring
- [ ] Create Essential Eight compliance workbook