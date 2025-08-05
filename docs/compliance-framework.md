# Compliance Framework

## Microsoft Sentinel HSO Security Offering

### Overview

This document provides comprehensive mapping and implementation guidance for compliance with SOCI (System and Organisation Controls Integration), Essential 8, ASD's Information Security Manual (ISM), and ISO27001 standards within the Microsoft Sentinel HSO security offering.

---

## 🏛️ SOCI (System and Organisation Controls Integration) Compliance

### Background
SOCI legislation requires operators of critical infrastructure to implement comprehensive cyber security frameworks, including proactive monitoring, incident response capabilities, and regular security assessments.

### Control Implementation Matrix

#### 1. Access Control Requirements

| SOCI Requirement | Implementation | Validation Method | Evidence Location |
|------------------|----------------|-------------------|-------------------|
| **Privileged Access Management** | Azure PIM with just-in-time access | PIM activation logs | `security/rbac/pim-config.tf` |
| **Multi-Factor Authentication** | Conditional Access with MFA enforcement | MFA compliance reports | `security/rbac/conditional-access.tf` |
| **Regular Access Reviews** | Quarterly automated access reviews | Access review completion metrics | `security/access-reviews/` |
| **Emergency Access Procedures** | Break-glass accounts with monitoring | Emergency access audit logs | `security/rbac/emergency-access.tf` |

#### 2. Cyber Security Incident Management

| SOCI Requirement | Implementation | Validation Method | Evidence Location |
|------------------|----------------|-------------------|-------------------|
| **24/7 Monitoring** | Microsoft Sentinel continuous monitoring | SOC operational metrics | `terraform/shared/analytics-rules/` |
| **Incident Response Procedures** | Automated playbooks and manual procedures | Incident response time metrics | `terraform/shared/playbooks/` |
| **Threat Intelligence Integration** | Microsoft Threat Intelligence + custom feeds | Threat detection accuracy | `security/threat-models/` |
| **Vulnerability Management** | Integrated scanning and remediation | Patch compliance metrics | `compliance/soci/vulnerability-mgmt.tf` |

#### 3. Business Continuity and Disaster Recovery

| SOCI Requirement | Implementation | Validation Method | Evidence Location |
|------------------|----------------|-------------------|-------------------|
| **Data Backup and Recovery** | Azure Backup with cross-region replication | Backup success rate and RTO metrics | `terraform/modules/*/outputs.tf` |
| **Service Continuity Planning** | Multi-region deployment capability | Failover testing results | `docs/disaster-recovery.md` |
| **Supply Chain Security** | Vendor risk assessment and monitoring | Third-party security assessments | `compliance/soci/supply-chain.md` |

### SOCI Compliance Monitoring

```kql
// SOCI Compliance Dashboard Query
SecurityEvent
| where TimeGenerated > ago(24h)
| where EventID in (4624, 4625, 4648, 4672, 4673, 4688, 4689, 4697, 4698, 4699, 4700, 4701, 4702)
| extend ComplianceCategory = case(
    EventID in (4624, 4625), "Access Control",
    EventID in (4648, 4672, 4673), "Privilege Management", 
    EventID in (4688, 4689), "Process Monitoring",
    EventID in (4697, 4698, 4699, 4700, 4701, 4702), "Service Management",
    "Other"
)
| summarize EventCount = count() by ComplianceCategory, bin(TimeGenerated, 1h)
| render timechart
```

---

## 🛡️ Essential 8 Framework Compliance

### Background
The Essential 8 is the Australian Cyber Security Centre's (ACSC) prioritized cyber security mitigation strategies to prevent cyber security incidents.

### Strategy Implementation

#### Strategy 1: Application Control

| Control Level | Implementation | Monitoring | Validation |
|---------------|----------------|------------|------------|
| **Maturity Level 1** | Whitelist approved applications | Application execution monitoring | Security Event ID 865-868 monitoring |
| **Maturity Level 2** | Block unapproved applications | Real-time blocking alerts | Application control violation reports |
| **Maturity Level 3** | Advanced threat protection | Behavioral analysis | Machine learning anomaly detection |

```terraform
# Essential 8 - Application Control Monitoring
resource "azapi_resource" "essential8_app_control" {
  type      = "Microsoft.SecurityInsights/alertRules@2023-02-01"
  name      = "Essential8-ApplicationControl"
  parent_id = var.sentinel_workspace_id

  body = jsonencode({
    kind = "Scheduled"
    properties = {
      displayName = "Essential 8 - Application Control Violations"
      description = "Detects violations of application control policies per Essential 8 requirements"
      severity = "Medium"
      enabled = true
      query = <<-EOT
        SecurityEvent
        | where TimeGenerated > ago(1h)
        | where EventID in (865, 866, 867, 868)
        | where Computer has_any (_GetWatchlist('CriticalAssets') | project SearchKey)
        | extend Essential8Control = "Application Control"
        | extend MaturityLevel = case(
            EventID == 865, "Level 1 - Basic Detection",
            EventID == 866, "Level 2 - Enhanced Detection", 
            EventID in (867, 868), "Level 3 - Advanced Detection",
            "Unknown"
        )
        | project TimeGenerated, Computer, Account, ProcessName, Essential8Control, MaturityLevel
      EOT
      queryFrequency = "PT1H"
      queryPeriod = "PT1H"
      triggerOperator = "GreaterThan"
      triggerThreshold = 0
    }
  })
}
```

#### Strategy 2: Patch Applications

| Control Level | Implementation | Monitoring | Validation |
|---------------|----------------|------------|------------|
| **Maturity Level 1** | Patch within 2 weeks of release | Update compliance monitoring | Monthly patch compliance reports |
| **Maturity Level 2** | Patch within 48 hours for critical vulnerabilities | Real-time vulnerability tracking | Automated patch deployment logs |
| **Maturity Level 3** | Automated patching with rollback capabilities | Patch success/failure monitoring | Zero-day response metrics |

#### Strategy 3: Configure Microsoft Office Macro Settings

| Control Level | Implementation | Monitoring | Validation |
|---------------|----------------|------------|------------|
| **Maturity Level 1** | Block macros from internet sources | Macro execution logging | Office security policy compliance |
| **Maturity Level 2** | Only allow trusted macro sources | Macro source validation | Digital signature verification logs |
| **Maturity Level 3** | Sandboxed macro execution | Advanced threat protection | Behavioral macro analysis |

#### Strategy 4: User Application Hardening

| Control Level | Implementation | Monitoring | Validation |
|---------------|----------------|------------|------------|
| **Maturity Level 1** | Disable unnecessary features | Feature usage monitoring | Hardening compliance checks |
| **Maturity Level 2** | Application security baselines | Configuration drift detection | Security baseline validation |
| **Maturity Level 3** | Zero-trust application architecture | Continuous compliance monitoring | Risk-based application access |

#### Strategy 5: Restrict Administrative Privileges

| Control Level | Implementation | Monitoring | Validation |
|---------------|----------------|------------|------------|
| **Maturity Level 1** | Separate admin and user accounts | Privilege usage monitoring | Admin account activity logs |
| **Maturity Level 2** | Just-in-time admin access | PIM activation tracking | Privileged operation auditing |
| **Maturity Level 3** | Zero standing privileges | Continuous privilege validation | Privilege escalation detection |

#### Strategy 6: Patch Operating Systems

| Control Level | Implementation | Monitoring | Validation |
|---------------|----------------|------------|------------|
| **Maturity Level 1** | Monthly OS patching | Patch compliance tracking | OS vulnerability assessments |
| **Maturity Level 2** | Critical patches within 2 weeks | Automated patch deployment | Patch success rate monitoring |
| **Maturity Level 3** | Automated patching with testing | Pre-production validation | Rollback success metrics |

#### Strategy 7: Multi-factor Authentication

| Control Level | Implementation | Monitoring | Validation |
|---------------|----------------|------------|------------|
| **Maturity Level 1** | MFA for privileged accounts | MFA usage statistics | Conditional access compliance |
| **Maturity Level 2** | MFA for all users | MFA bypass detection | Authentication method reporting |
| **Maturity Level 3** | Phishing-resistant MFA | Advanced authentication monitoring | FIDO2/Certificate-based auth metrics |

#### Strategy 8: Regular Backups

| Control Level | Implementation | Monitoring | Validation |
|---------------|----------------|------------|------------|
| **Maturity Level 1** | Daily automated backups | Backup success monitoring | Recovery point objective validation |
| **Maturity Level 2** | Immutable backup storage | Backup integrity verification | Recovery time objective testing |
| **Maturity Level 3** | Air-gapped backup copies | Ransomware resilience testing | Backup restoration validation |

---

## 📋 ASD's Information Security Manual (ISM) Compliance

### Background
The ISM provides cyber security guidance for Australian Government entities and organizations handling government information.

### Control Family Implementation

#### 1. Information Security Governance

| ISM Control | Control ID | Implementation | Validation |
|-------------|------------|----------------|------------|
| **Chief Information Security Officer** | ISM-1459 | Designated CISO role with defined responsibilities | Organizational chart and role definition |
| **Information Security Policy** | ISM-0039 | Comprehensive security policy framework | Policy review and approval documentation |
| **Risk Management Framework** | ISM-0026 | Integrated risk assessment and treatment | Risk register and treatment plans |

#### 2. Information Classification and Handling

| ISM Control | Control ID | Implementation | Validation |
|-------------|------------|----------------|------------|
| **Information Classification** | ISM-0843 | Microsoft Purview classification labels | Classification compliance reports |
| **Marking and Labeling** | ISM-0844 | Automated labeling based on content | Label application and compliance metrics |
| **Handling Requirements** | ISM-0845 | DLP policies enforcing handling rules | Policy violation and enforcement logs |

#### 3. Personnel Security

| ISM Control | Control ID | Implementation | Validation |
|-------------|------------|----------------|------------|
| **Security Clearances** | ISM-0443 | Clearance verification and tracking | Personnel security database |
| **Ongoing Suitability** | ISM-0446 | Regular security assessments | Assessment completion records |
| **Access Termination** | ISM-0467 | Automated access revocation | Termination process audit logs |

#### 4. Physical Security

| ISM Control | Control ID | Implementation | Validation |
|-------------|------------|----------------|------------|
| **Zones and Areas** | ISM-0281 | Logical security zones in cloud | Network segmentation validation |
| **Access Control** | ISM-0291 | Multi-factor authentication | Access control system logs |
| **Monitoring Systems** | ISM-0297 | Continuous monitoring and alerting | Monitoring system effectiveness |

### ISM Compliance Automation

```terraform
# ISM Compliance Monitoring
resource "azapi_resource" "ism_compliance_monitoring" {
  type      = "Microsoft.SecurityInsights/alertRules@2023-02-01"
  name      = "ISM-ComplianceMonitoring"
  parent_id = var.sentinel_workspace_id

  body = jsonencode({
    kind = "Scheduled"
    properties = {
      displayName = "ISM Compliance Monitoring"
      description = "Monitors compliance with ASD's Information Security Manual controls"
      severity = "Medium"
      enabled = true
      query = <<-EOT
        // Monitor ISM control compliance
        union 
        (AuditLogs | where Category == "UserManagement" | extend ISMControl = "ISM-0467"),
        (SigninLogs | where RiskState != "none" | extend ISMControl = "ISM-1173"),
        (SecurityEvent | where EventID in (4624, 4625) | extend ISMControl = "ISM-1401"),
        (SecurityIncident | where Severity in ("High", "Critical") | extend ISMControl = "ISM-0123")
        | where TimeGenerated > ago(1h)
        | extend ComplianceStatus = case(
            ISMControl == "ISM-0467" and OperationName contains "Delete", "Personnel Security - Access Termination",
            ISMControl == "ISM-1173" and RiskState == "atRisk", "Authentication - Risk Management",
            ISMControl == "ISM-1401", "Access Control - Authentication",
            ISMControl == "ISM-0123", "Incident Response - Critical Events",
            "Other"
        )
        | summarize ComplianceEvents = count() by ComplianceStatus, bin(TimeGenerated, 15m)
        | render timechart
      EOT
      queryFrequency = "PT1H"
      queryPeriod = "PT1H"
    }
  })
}
```

---

## 🔒 ISO27001 Information Security Management System

### Background
ISO27001 is the international standard for information security management systems (ISMS), providing a systematic approach to managing sensitive company information.

### Control Objective Implementation

#### A.5 Information Security Policies

| Control | Implementation | Evidence | Validation |
|---------|----------------|----------|------------|
| **A.5.1.1 Policies for information security** | Comprehensive security policy framework | Policy documents and approval records | Annual policy review and update |
| **A.5.1.2 Review of policies** | Scheduled annual reviews with version control | Policy change management system | Review completion and stakeholder approval |

#### A.6 Organization of Information Security

| Control | Implementation | Evidence | Validation |
|---------|----------------|----------|------------|
| **A.6.1.1 Information security roles** | RACI matrix for security responsibilities | Organizational charts and job descriptions | Role assignment and training records |
| **A.6.1.2 Segregation of duties** | Segregated administrative and operational roles | Access control matrices | Regular access review and validation |

#### A.8 Asset Management

| Control | Implementation | Evidence | Validation |
|---------|----------------|----------|------------|
| **A.8.1.1 Inventory of assets** | Azure Resource Manager asset tracking | Automated asset inventory reports | Monthly asset reconciliation |
| **A.8.1.2 Ownership of assets** | Resource tagging with ownership information | Asset ownership database | Quarterly ownership verification |

#### A.9 Access Control

| Control | Implementation | Evidence | Validation |
|---------|----------------|----------|------------|
| **A.9.1.1 Access control policy** | Azure RBAC with least privilege principle | Access control policy documentation | Regular policy compliance audits |
| **A.9.2.1 User registration** | Automated user provisioning workflows | User lifecycle management logs | New user onboarding audit trail |
| **A.9.2.6 Removal of access rights** | Automated access revocation on termination | Access removal audit logs | Termination process effectiveness |

#### A.12 Operations Security

| Control | Implementation | Evidence | Validation |
|---------|----------------|----------|------------|
| **A.12.1.1 Operating procedures** | Documented operational runbooks | Standard operating procedures | Procedure compliance monitoring |
| **A.12.6.1 Management of vulnerabilities** | Automated vulnerability scanning and remediation | Vulnerability management reports | Patch management effectiveness |

#### A.13 Communications Security

| Control | Implementation | Evidence | Validation |
|---------|----------------|----------|------------|
| **A.13.1.1 Network controls** | Network security groups and firewalls | Network architecture documentation | Network security effectiveness testing |
| **A.13.2.1 Information transfer policies** | Data transfer encryption and monitoring | Encryption compliance reports | Data transfer audit logs |

#### A.16 Information Security Incident Management

| Control | Implementation | Evidence | Validation |
|---------|----------------|----------|------------|
| **A.16.1.1 Responsibilities and procedures** | Defined incident response procedures | Incident response plan documentation | Incident response testing and validation |
| **A.16.1.3 Reporting information security events** | Automated alert and notification systems | Incident reporting metrics | Alert effectiveness and timeliness |

### ISO27001 Statement of Applicability

```yaml
StatementOfApplicability:
  Version: "1.0"
  LastReviewed: "2024-01-01"
  NextReview: "2024-12-31"
  
  ControlObjectives:
    A.5_Information_Security_Policies:
      Status: "Implemented"
      Implementation: "Azure Policy and governance framework"
      Evidence: "docs/security-policies/"
      
    A.6_Organization_of_Information_Security:
      Status: "Implemented" 
      Implementation: "RBAC and organizational security structure"
      Evidence: "security/rbac/"
      
    A.8_Asset_Management:
      Status: "Implemented"
      Implementation: "Azure Resource Manager and tagging"
      Evidence: "terraform/modules/"
      
    A.9_Access_Control:
      Status: "Implemented"
      Implementation: "Azure AD and PIM"
      Evidence: "security/rbac/"
      
    A.12_Operations_Security:
      Status: "Implemented"
      Implementation: "Microsoft Sentinel and monitoring"
      Evidence: "terraform/shared/"
      
    A.13_Communications_Security:
      Status: "Implemented"
      Implementation: "Network security and encryption"
      Evidence: "terraform/shared/networking/"
      
    A.16_Information_Security_Incident_Management:
      Status: "Implemented"
      Implementation: "Incident response playbooks"
      Evidence: "terraform/shared/playbooks/"
```

---

## 📊 Compliance Monitoring and Reporting

### Automated Compliance Dashboards

```kql
// Unified Compliance Dashboard
let ComplianceTimeRange = 30d;

// SOCI Compliance Metrics
let SOCIMetrics = SecurityIncident
| where TimeGenerated > ago(ComplianceTimeRange)
| summarize 
    TotalIncidents = count(),
    HighSeverityIncidents = countif(Severity == "High"),
    MeanTimeToResponse = avg(datetime_diff('hour', ClosedTime, CreatedTime))
| extend ComplianceFramework = "SOCI"
| extend ComplianceScore = case(
    MeanTimeToResponse <= 4 and HighSeverityIncidents == 0, 100,
    MeanTimeToResponse <= 8 and HighSeverityIncidents <= 2, 85,
    MeanTimeToResponse <= 24, 70,
    50
);

// Essential 8 Compliance Metrics  
let Essential8Metrics = SecurityEvent
| where TimeGenerated > ago(ComplianceTimeRange)
| where EventID in (865, 866, 867, 868, 4624, 4625, 4648)
| summarize 
    ApplicationControlEvents = countif(EventID in (865, 866, 867, 868)),
    AuthenticationEvents = countif(EventID in (4624, 4625)),
    PrivilegeEvents = countif(EventID == 4648)
| extend ComplianceFramework = "Essential 8"
| extend ComplianceScore = case(
    ApplicationControlEvents < 10 and PrivilegeEvents < 5, 95,
    ApplicationControlEvents < 50 and PrivilegeEvents < 20, 80,
    ApplicationControlEvents < 100, 65,
    50
);

// ISO27001 Compliance Metrics
let ISO27001Metrics = AuditLogs
| where TimeGenerated > ago(ComplianceTimeRange)
| where OperationName in ("Add member to role", "Remove member from role", "Update user")
| summarize 
    AccessControlChanges = count(),
    RoleAssignments = countif(OperationName contains "Add member"),
    AccessRemovals = countif(OperationName contains "Remove member")
| extend ComplianceFramework = "ISO27001"
| extend ComplianceScore = case(
    AccessControlChanges > 0 and AccessRemovals > 0, 90,
    AccessControlChanges > 0, 75,
    60
);

// Combine all frameworks
union SOCIMetrics, Essential8Metrics, ISO27001Metrics
| project ComplianceFramework, ComplianceScore
| render columnchart
```

### Compliance Reporting Automation

```terraform
# Automated Compliance Reporting
resource "azurerm_logic_app_workflow" "compliance_reporting" {
  name                = "hso-compliance-reporting"
  location            = var.location
  resource_group_name = var.resource_group_name

  workflow_schema     = "https://schema.management.azure.com/providers/Microsoft.Logic/schemas/2016-06-01/workflowdefinition.json#"
  workflow_version    = "1.0.0.0"
  
  workflow_parameters = {
    "$connections" = {
      defaultValue = {}
      type         = "Object"
    }
  }

  definition = jsonencode({
    definition = {
      "$schema" = "https://schema.management.azure.com/providers/Microsoft.Logic/schemas/2016-06-01/workflowdefinition.json#"
      actions = {
        "Generate_SOCI_Report" = {
          type = "Http"
          inputs = {
            method = "POST"
            uri = "https://api.loganalytics.io/v1/workspaces/${var.log_analytics_workspace_id}/query"
            headers = {
              "Content-Type" = "application/json"
            }
            body = {
              query = "SecurityIncident | where TimeGenerated > ago(30d) | summarize count() by Severity"
            }
          }
        }
        "Generate_Essential8_Report" = {
          type = "Http"
          inputs = {
            method = "POST"
            uri = "https://api.loganalytics.io/v1/workspaces/${var.log_analytics_workspace_id}/query"
            headers = {
              "Content-Type" = "application/json"
            }
            body = {
              query = "SecurityEvent | where EventID in (865, 866, 867, 868) | summarize count() by Computer"
            }
          }
        }
      }
      triggers = {
        "Recurrence" = {
          type = "Recurrence"
          recurrence = {
            frequency = "Month"
            interval = 1
          }
        }
      }
    }
  })
}
```

This comprehensive compliance framework ensures that the Microsoft Sentinel HSO offering meets all required regulatory and industry standards while providing automated monitoring and reporting capabilities.