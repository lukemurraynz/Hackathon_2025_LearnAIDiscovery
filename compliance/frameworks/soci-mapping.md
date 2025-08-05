# Microsoft Sentinel HSO Offering - Compliance Framework - SOCI
# System Organisation Controls and Improvement mapping for Microsoft Sentinel

## Overview

SOCI (System Organisation Controls and Improvement) is an Australian regulatory framework for managing operational risk in critical infrastructure. This document maps Microsoft Sentinel's capabilities to SOCI requirements for cybersecurity and operational resilience.

## SOCI Framework Mapping

### 1. Governance and Management

#### 1.1 Board and Senior Management Oversight

**SOCI Requirement:** Board and senior management oversight of cybersecurity risks

**Sentinel Implementation:**
- Executive dashboard with key security metrics
- Automated executive reporting
- Board-level incident notifications
- Quarterly cybersecurity assessments

**KQL Query - Executive Dashboard:**
```kql
// Executive Security Summary
let TimeRange = 30d;
let HighSeverityThreshold = 10;
union
    (SecurityIncident 
     | where TimeGenerated > ago(TimeRange)
     | summarize 
         TotalIncidents = count(),
         HighSeverityIncidents = countif(Severity == "High" or Severity == "Critical"),
         ResolvedIncidents = countif(Status == "Closed"),
         AvgResolutionTime = avg(datetime_diff('hour', ClosedTime, CreatedTime))
     | extend MetricType = "Incident Management"),
    (SigninLogs 
     | where TimeGenerated > ago(TimeRange)
     | where RiskLevelDuringSignIn in ("medium", "high")
     | summarize RiskySignins = count()
     | extend MetricType = "Authentication Risk"),
    (AuditLogs 
     | where TimeGenerated > ago(TimeRange)
     | where OperationName contains "role"
     | summarize PrivilegeChanges = count()
     | extend MetricType = "Privilege Management")
```

#### 1.2 Cybersecurity Strategy

**SOCI Requirement:** Documented cybersecurity strategy aligned with business objectives

**Sentinel Implementation:**
- Comprehensive threat detection strategy
- Risk-based security controls
- Business-aligned security metrics
- Regular strategy reviews and updates

### 2. Risk Management

#### 2.1 Risk Assessment and Treatment

**SOCI Requirement:** Regular cybersecurity risk assessments

**Sentinel Implementation:**
- Continuous risk monitoring
- Automated vulnerability assessments
- Threat landscape analysis
- Risk treatment tracking

**KQL Query - Risk Assessment:**
```kql
// Cybersecurity Risk Assessment
let RiskFactors = datatable(Category: string, Weight: double) [
    "Unpatched Systems", 0.25,
    "Failed Logins", 0.20,
    "Privilege Escalations", 0.25,
    "Data Exfiltration", 0.30
];
union
    (Update 
     | where UpdateState == "Needed" and Classification == "Critical Updates"
     | summarize UnpatchedSystems = dcount(Computer)
     | extend Category = "Unpatched Systems"),
    (SigninLogs 
     | where TimeGenerated > ago(7d) and ResultType != 0
     | summarize FailedLogins = count()
     | extend Category = "Failed Logins"),
    (AuditLogs 
     | where TimeGenerated > ago(7d)
     | where OperationName == "Add member to role"
     | where TargetResources[1].displayName contains "Admin"
     | summarize PrivilegeEscalations = count()
     | extend Category = "Privilege Escalations"),
    (OfficeActivity 
     | where TimeGenerated > ago(7d)
     | where Operation contains "Download"
     | summarize DataExfiltration = count()
     | extend Category = "Data Exfiltration")
| join kind=inner RiskFactors on Category
| extend RiskScore = todouble(Column1) * Weight
| summarize TotalRiskScore = sum(RiskScore)
```

#### 2.2 Business Continuity and Disaster Recovery

**SOCI Requirement:** Business continuity planning for cybersecurity incidents

**Sentinel Implementation:**
- Automated incident response playbooks
- Disaster recovery procedures
- Business impact assessments
- Recovery time and point objectives

**Playbook - Business Continuity:**
```json
{
  "definition": {
    "triggers": {
      "When_critical_incident_detected": {
        "type": "ApiConnectionWebhook",
        "inputs": {
          "host": {
            "connection": {
              "name": "@parameters('$connections')['azuresentinel']['connectionId']"
            }
          },
          "body": {
            "callback_url": "@{listCallbackUrl()}"
          },
          "path": "/subscribe"
        },
        "conditions": [
          {
            "expression": "@equals(triggerBody()?['Severity'], 'Critical')"
          }
        ]
      }
    },
    "actions": {
      "Activate_Business_Continuity_Plan": {
        "type": "ApiConnection",
        "inputs": {
          "host": {
            "connection": {
              "name": "@parameters('$connections')['teams']['connectionId']"
            }
          },
          "method": "post",
          "path": "/v3/conversations",
          "body": {
            "rootMessage": {
              "body": {
                "content": "CRITICAL INCIDENT: Business Continuity Plan Activated. Incident: @{triggerBody()?['Title']}"
              }
            }
          }
        }
      },
      "Notify_Executive_Team": {
        "type": "ApiConnection",
        "inputs": {
          "host": {
            "connection": {
              "name": "@parameters('$connections')['office365']['connectionId']"
            }
          },
          "method": "post",
          "path": "/v2/Mail",
          "body": {
            "To": "@parameters('ExecutiveTeamEmail')",
            "Subject": "URGENT: Critical Cybersecurity Incident",
            "Body": "A critical cybersecurity incident has been detected. Business Continuity Plan has been activated."
          }
        }
      }
    }
  }
}
```

### 3. Asset Management

#### 3.1 Asset Inventory and Classification

**SOCI Requirement:** Maintain inventory of information systems and assets

**Sentinel Implementation:**
- Automated asset discovery
- Asset classification and criticality ratings
- Configuration management database (CMDB) integration
- Regular asset audits

**KQL Query - Asset Inventory:**
```kql
// Critical Asset Inventory
Resources
| where type in (
    "microsoft.compute/virtualmachines",
    "microsoft.storage/storageaccounts",
    "microsoft.sql/servers",
    "microsoft.web/sites"
)
| extend AssetCriticality = case(
    tags.Criticality == "Critical", "Critical",
    tags.Criticality == "High", "High", 
    tags.Criticality == "Medium", "Medium",
    "Low"
)
| extend DataClassification = tostring(tags.DataClassification)
| project name, type, location, resourceGroup, AssetCriticality, DataClassification, tags
| where AssetCriticality in ("Critical", "High")
```

#### 3.2 Secure Configuration Management

**SOCI Requirement:** Secure configuration standards for information systems

**Sentinel Implementation:**
- Security baseline monitoring
- Configuration drift detection
- Automated compliance checking
- Remediation workflows

**KQL Query - Configuration Compliance:**
```kql
// Security Configuration Compliance
ConfigurationData
| where TimeGenerated > ago(1d)
| where ConfigDataType == "SecurityPolicy"
| extend ComplianceStatus = case(
    CurrentValue == ExpectedValue, "Compliant",
    "Non-Compliant"
)
| summarize 
    TotalConfigs = count(),
    CompliantConfigs = countif(ComplianceStatus == "Compliant"),
    ComplianceRate = round(todouble(countif(ComplianceStatus == "Compliant")) / todouble(count()) * 100, 2)
by Computer
| where ComplianceRate < 95
```

### 4. Access Control

#### 4.1 User Access Management

**SOCI Requirement:** Appropriate user access controls and regular reviews

**Sentinel Implementation:**
- Role-based access control (RBAC)
- Privileged identity management (PIM)
- Regular access reviews
- Just-in-time access

**KQL Query - Access Review Compliance:**
```kql
// Access Review Compliance Tracking
AuditLogs
| where TimeGenerated > ago(90d)
| where OperationName in ("Add member to role", "Remove member from role")
| extend Action = iff(OperationName contains "Add", "Grant", "Revoke")
| extend User = tostring(TargetResources[0].userPrincipalName)
| extend Role = tostring(TargetResources[1].displayName)
| extend Reviewer = tostring(InitiatedBy.user.userPrincipalName)
| where Role contains "Admin" or Role contains "Privileged"
| summarize 
    AccessChanges = count(),
    LastReview = max(TimeGenerated)
by User, Role
| extend DaysSinceReview = datetime_diff('day', now(), LastReview)
| where DaysSinceReview > 90  // Overdue for review
```

#### 4.2 Privileged Access Management

**SOCI Requirement:** Enhanced controls for privileged access

**Sentinel Implementation:**
- Multi-factor authentication for all privileged accounts
- Privileged session monitoring
- Emergency access procedures
- Regular privilege audits

**KQL Query - Privileged Access Monitoring:**
```kql
// Privileged Access Monitoring
let PrivilegedRoles = dynamic([
    "Global Administrator",
    "Security Administrator", 
    "Privileged Role Administrator",
    "User Administrator"
]);
SigninLogs
| where TimeGenerated > ago(24h)
| where ResultType == 0
| join kind=inner (
    AuditLogs
    | where OperationName == "Add member to role"
    | where TargetResources[1].displayName in (PrivilegedRoles)
    | extend UserPrincipalName = tostring(TargetResources[0].userPrincipalName)
    | extend Role = tostring(TargetResources[1].displayName)
    | distinct UserPrincipalName, Role
) on UserPrincipalName
| extend RiskFlags = pack_array(
    iff(RiskLevelDuringSignIn in ("medium", "high"), "HighRisk", ""),
    iff(hourofday(TimeGenerated) < 6 or hourofday(TimeGenerated) > 22, "OffHours", ""),
    iff(AuthenticationRequirement != "multiFactorAuthentication", "NoMFA", "")
)
| where array_length(RiskFlags) > 0
```

### 5. Threat Detection and Response

#### 5.1 Continuous Monitoring

**SOCI Requirement:** Continuous monitoring for cybersecurity threats

**Sentinel Implementation:**
- 24/7 security operations center (SOC)
- Real-time threat detection
- Automated alert correlation
- Threat intelligence integration

**KQL Query - Threat Detection Effectiveness:**
```kql
// Threat Detection Effectiveness Metrics
SecurityIncident
| where TimeGenerated > ago(30d)
| extend DetectionTime = datetime_diff('minute', FirstActivityTime, CreatedTime)
| extend ResponseTime = datetime_diff('minute', CreatedTime, LastActivityTime)
| summarize 
    TotalIncidents = count(),
    AvgDetectionTime = avg(DetectionTime),
    AvgResponseTime = avg(ResponseTime),
    FastDetection = countif(DetectionTime <= 15),  // Within 15 minutes
    FastResponse = countif(ResponseTime <= 60)     // Within 1 hour
by Severity
| extend 
    DetectionSLA = round(todouble(FastDetection) / todouble(TotalIncidents) * 100, 2),
    ResponseSLA = round(todouble(FastResponse) / todouble(TotalIncidents) * 100, 2)
```

#### 5.2 Incident Response

**SOCI Requirement:** Documented incident response procedures

**Sentinel Implementation:**
- Automated incident classification
- Predefined response playbooks
- Stakeholder notification procedures
- Post-incident analysis and improvement

**Incident Response Metrics:**
```kql
// Incident Response Performance
SecurityIncident
| where TimeGenerated > ago(30d)
| extend ResponseTime = datetime_diff('hour', ClosedTime, CreatedTime)
| extend MeetsSLA = case(
    Severity == "Critical" and ResponseTime <= 4, true,
    Severity == "High" and ResponseTime <= 8, true,
    Severity == "Medium" and ResponseTime <= 24, true,
    Severity == "Low" and ResponseTime <= 72, true,
    false
)
| summarize 
    TotalIncidents = count(),
    SLACompliant = countif(MeetsSLA),
    SLAPerformance = round(todouble(countif(MeetsSLA)) / todouble(count()) * 100, 2)
by Severity
```

### 6. Data Security

#### 6.1 Data Protection

**SOCI Requirement:** Protection of sensitive information

**Sentinel Implementation:**
- Data classification and labeling
- Encryption in transit and at rest
- Data loss prevention (DLP)
- Access monitoring and auditing

**KQL Query - Data Protection Monitoring:**
```kql
// Data Protection Violations
OfficeActivity
| where TimeGenerated > ago(24h)
| where Operation in ("FileDownloaded", "FileCopied", "FileShared")
| where SourceFileName contains "Confidential" or SourceFileName contains "Restricted"
| join kind=inner (
    datatable(Domain: string, External: bool) [
        "company.com", false,
        "partner.com", false,
        "gmail.com", true,
        "outlook.com", true
    ]
) on $left.split(UserId, "@")[1] == $right.Domain
| where External == true
| project TimeGenerated, UserId, Operation, SourceFileName, ClientIP
```

#### 6.2 Backup and Recovery

**SOCI Requirement:** Regular backups and recovery procedures

**Sentinel Implementation:**
- Automated backup monitoring
- Recovery testing procedures
- Backup integrity verification
- Disaster recovery planning

**KQL Query - Backup Compliance:**
```kql
// Backup Compliance Monitoring
AzureDiagnostics
| where TimeGenerated > ago(24h)
| where Category == "AzureBackupReport"
| where OperationName == "Job"
| summarize 
    TotalJobs = count(),
    SuccessfulJobs = countif(JobStatus_s == "Completed"),
    FailedJobs = countif(JobStatus_s == "Failed"),
    SuccessRate = round(todouble(countif(JobStatus_s == "Completed")) / todouble(count()) * 100, 2)
by BackupItemType_s
| where SuccessRate < 95  // Below acceptable threshold
```

### 7. Third-Party Risk Management

#### 7.1 Vendor Security Assessment

**SOCI Requirement:** Cybersecurity risk assessment of third-party providers

**Sentinel Implementation:**
- Vendor access monitoring
- Third-party risk scoring
- Contractual security requirements
- Regular security assessments

**KQL Query - Third-Party Access Monitoring:**
```kql
// Third-Party Access Monitoring
SigninLogs
| where TimeGenerated > ago(7d)
| where UserType == "Guest" or UserPrincipalName contains "#EXT#"
| extend ExternalDomain = split(UserPrincipalName, "#EXT#")[0]
| extend VendorDomain = split(ExternalDomain, "_")[1]
| summarize 
    AccessCount = count(),
    UniqueUsers = dcount(UserPrincipalName),
    LastAccess = max(TimeGenerated)
by VendorDomain
| where AccessCount > 10  // High activity vendors
```

### 8. Training and Awareness

#### 8.1 Cybersecurity Training

**SOCI Requirement:** Regular cybersecurity training for personnel

**Sentinel Implementation:**
- Role-based training programs
- Security awareness campaigns
- Phishing simulation exercises
- Training completion tracking

**KQL Query - Training Compliance:**
```kql
// Security Training Compliance
AuditLogs
| where TimeGenerated > ago(365d)
| where OperationName contains "training" or OperationName contains "awareness"
| extend User = tostring(TargetResources[0].userPrincipalName)
| extend TrainingType = case(
    OperationName contains "phishing", "Phishing Awareness",
    OperationName contains "security", "Security Training",
    "General Training"
)
| summarize 
    TrainingCompleted = count(),
    LastTraining = max(TimeGenerated)
by User, TrainingType
| extend DaysSinceTraining = datetime_diff('day', now(), LastTraining)
| where DaysSinceTraining > 365  // Overdue for annual training
```

## SOCI Compliance Dashboard

### Executive Summary
```kql
// SOCI Compliance Executive Summary
let TimeRange = 30d;
union
    (SecurityIncident | where TimeGenerated > ago(TimeRange) | summarize Value = count() | extend Metric = "Security Incidents"),
    (SigninLogs | where TimeGenerated > ago(TimeRange) and RiskLevelDuringSignIn == "high" | summarize Value = count() | extend Metric = "High Risk Sign-ins"),
    (AuditLogs | where TimeGenerated > ago(TimeRange) and OperationName contains "role" | summarize Value = count() | extend Metric = "Privilege Changes"),
    (Update | where UpdateState == "Needed" and Classification == "Critical Updates" | summarize Value = dcount(Computer) | extend Metric = "Unpatched Critical Systems"),
    (AzureDiagnostics | where TimeGenerated > ago(1d) and Category == "AzureBackupReport" and JobStatus_s == "Failed" | summarize Value = count() | extend Metric = "Failed Backups")
| extend ComplianceStatus = case(
    Metric == "Security Incidents" and Value > 50, "At Risk",
    Metric == "High Risk Sign-ins" and Value > 100, "At Risk", 
    Metric == "Privilege Changes" and Value > 20, "Review Required",
    Metric == "Unpatched Critical Systems" and Value > 0, "Non-Compliant",
    Metric == "Failed Backups" and Value > 0, "At Risk",
    "Compliant"
)
```

### Key Performance Indicators

1. **Incident Response Time**: < 4 hours for critical incidents
2. **Vulnerability Remediation**: < 30 days for critical vulnerabilities
3. **Access Review Completion**: > 95% within 90 days
4. **Backup Success Rate**: > 99%
5. **Training Completion**: > 95% annually
6. **Multi-Factor Authentication**: 100% for privileged accounts

### Reporting Schedule

- **Daily**: Operational metrics and alerts
- **Weekly**: Risk assessment and trend analysis
- **Monthly**: Compliance status and KPI reports
- **Quarterly**: Executive briefings and strategy reviews
- **Annually**: Comprehensive SOCI assessment and certification

### Continuous Improvement

1. **Monthly Reviews**: Performance metrics and process improvements
2. **Quarterly Assessments**: Compliance gap analysis and remediation
3. **Annual Audits**: Independent SOCI compliance verification
4. **Continuous Monitoring**: Real-time compliance status tracking