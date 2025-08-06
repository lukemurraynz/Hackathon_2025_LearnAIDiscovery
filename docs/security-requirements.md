# Security Requirements Documentation

## HSO Microsoft Sentinel Security Solution

### Overview

This document outlines the security requirements for the HSO Microsoft Sentinel security solution, designed specifically for HSO as a Microsoft partner specializing in Dynamics 365 and Power Platform implementations. The solution provides focused security monitoring tailored to HSO's business model and client environment scenarios.

## 🔒 Core Security Requirements

### 1. Dynamics 365 Security

#### 1.1 Finance & Operations Protection
- **Data Access Monitoring**: Detection of unusual data access patterns and bulk export activities
- **Privilege Escalation Detection**: Monitoring of role assignments and permission changes
- **Financial Data Protection**: Specialized monitoring for financial transactions and reporting data
- **Integration Security**: Monitoring of external system integrations and API access

#### 1.2 Business Central Security  
- **Role Management**: Detection of unauthorized role and permission modifications
- **Database Access**: Monitoring of direct database access and query patterns
- **Workflow Security**: Protection against business process manipulation
- **Multi-company Access**: Monitoring cross-company data access patterns

#### 1.3 Customer Engagement Apps
- **Data Exfiltration Prevention**: Detection of suspicious customer data export activities
- **Lead/Opportunity Protection**: Monitoring access to sales and marketing data
- **Plugin Security**: Detection of unauthorized custom code execution
- **Integration Monitoring**: Security oversight of third-party integrations

### 2. Power Platform Security

#### 2.1 Power Apps Security
- **Data Connector Monitoring**: Detection of unusual or unauthorized data source connections
- **App Sharing Violations**: Monitoring of inappropriate app sharing outside organization boundaries
- **Environment Access**: Detection of unauthorized environment access or privilege escalation
- **Canvas App Security**: Monitoring of custom connector usage and data flow patterns

#### 2.2 Power BI Security
- **Report Sharing Anomalies**: Detection of unusual report sharing patterns indicating possible data exfiltration
- **Data Source Access**: Monitoring of unauthorized data source connections and queries
- **Workspace Privilege Escalation**: Detection of unauthorized workspace permission changes
- **External Sharing**: Monitoring of reports shared with external users or organizations

#### 2.3 Power Automate Security
- **Flow Modification Monitoring**: Detection of unauthorized flow changes that could compromise data
- **Connector Abuse**: Monitoring of flows using sensitive connectors inappropriately
- **Data Routing Anomalies**: Detection of flows routing data to unexpected destinations
- **Approval Workflow Security**: Monitoring of approval process bypasses or manipulation

#### 2.4 Power Pages Security
- **External Access Monitoring**: Detection of unauthorized external user access patterns
- **Data Exposure**: Monitoring for inadvertent data exposure through portal configurations
- **Authentication Bypasses**: Detection of attempts to bypass portal authentication mechanisms

### 3. Partner-Specific Security Requirements

#### 3.1 CSP (Cloud Solution Provider) Security
- **Delegated Admin Monitoring**: Detection of unusual delegated admin access patterns across multiple customer tenants
- **Multi-Tenant Access Tracking**: Monitoring of admin activities across different customer environments
- **Partner Privilege Monitoring**: Detection of excessive or inappropriate use of partner administrative privileges
- **Customer Data Isolation**: Ensuring proper data isolation between different customer environments

#### 3.2 Multi-Client Environment Security
- **Tenant Boundary Monitoring**: Detection of unauthorized cross-tenant data access or configuration changes
- **Client Environment Segregation**: Monitoring to ensure proper segregation between different client environments
- **Partner User Activity**: Tracking HSO staff activities across multiple client environments
- **Compliance Boundary Enforcement**: Ensuring compliance requirements are met for each client environment

#### 3.3 Implementation Project Security
- **Development Environment Monitoring**: Security monitoring of development and testing environments used for client implementations
- **Data Migration Security**: Monitoring of data migration activities during D365 implementations
- **Configuration Change Tracking**: Monitoring significant configuration changes during implementation projects
- **Go-Live Security**: Enhanced monitoring during client go-live periods

### 4. Integration Security Requirements

#### 4.1 Third-Party Integration Monitoring
- **API Access Patterns**: Monitoring of third-party application API access to D365 and Power Platform
- **Data Synchronization Security**: Monitoring of data sync processes between D365 and external systems
- **Connector Security**: Detection of unauthorized or insecure connector configurations
- **Integration Point Vulnerabilities**: Monitoring for exploitation attempts at integration points

#### 4.2 Azure Integration Security
- **Azure-D365 Integration**: Monitoring of Azure services integration with D365 environments
- **Logic Apps Security**: Monitoring of Logic Apps used for business process automation
- **Azure Function Security**: Detection of unauthorized Azure Function executions affecting business processes
- **API Management Security**: Monitoring of API Management services used in D365 integrations

## 🛡️ Detection and Response Requirements

### 1. Analytics Rules (5 Essential Rules)

#### 1.1 D365 Finance & Operations - Suspicious Data Access
- **Purpose**: Detect unusual data access patterns in F&O that may indicate data exfiltration
- **Triggers**: High volume data access, unusual time patterns, access to financial tables
- **Response**: Immediate investigation workflow, user access review

#### 1.2 D365 Business Central - Role Permission Changes  
- **Purpose**: Monitor unauthorized changes to user roles and permissions in Business Central
- **Triggers**: Role assignments, permission modifications, security role changes
- **Response**: Approval workflow validation, rollback capabilities

#### 1.3 Power Apps - Data Connector Abuse
- **Purpose**: Detect suspicious usage of Power Apps data connectors
- **Triggers**: Unusual connector usage patterns, high-volume data access through connectors
- **Response**: Connector access review, potential blocking of suspicious connectors

#### 1.4 Power BI - Report Sharing Anomalies
- **Purpose**: Identify unusual Power BI report sharing that may indicate data exfiltration
- **Triggers**: High-volume sharing, external sharing, sharing sensitive reports
- **Response**: Access review, potential sharing restrictions

#### 1.5 CSP - Delegated Admin Access Monitoring
- **Purpose**: Monitor delegated admin access patterns for unusual or unauthorized activities
- **Triggers**: Multi-tenant access, high-volume admin activities, unusual time patterns
- **Response**: Partner access review, client notification if required

### 2. Hunting Queries (3 Essential Queries)

#### 2.1 D365 Cross-Platform Activity Hunt
- **Purpose**: Hunt for suspicious activities across multiple D365 applications by the same user
- **Focus**: Cross-platform data correlation, behavioral analysis
- **Frequency**: Daily execution recommended

#### 2.2 Power Platform Data Flow Hunt
- **Purpose**: Hunt for unusual data flow patterns across Power Platform applications
- **Focus**: Data movement tracking, connector usage analysis
- **Frequency**: Weekly execution recommended

#### 2.3 Partner Tenant Access Hunt
- **Purpose**: Hunt for unusual partner access patterns across multiple customer tenants
- **Focus**: Multi-tenant activity analysis, partner behavior monitoring
- **Frequency**: Daily execution for high-priority partners

### 3. Response Playbooks (3 Essential Playbooks)

#### 3.1 D365 Incident Response
- **Triggers**: High-priority D365 security incidents
- **Actions**: User containment, investigation workflow, stakeholder notification
- **Escalation**: Automatic escalation for data exfiltration attempts

#### 3.2 Power Platform Data Protection
- **Triggers**: Power Platform data exfiltration detection
- **Actions**: Access blocking, investigation initiation, compliance notification
- **Escalation**: Immediate escalation for external data sharing violations

#### 3.3 Partner Access Alert
- **Triggers**: Unusual partner access patterns
- **Actions**: Access review initiation, client notification (if required), audit trail preservation
- **Escalation**: Escalation for cross-tenant boundary violations
```yaml
Control-AC-01:
  Description: "Implement role-based access control for all system components"
  Implementation: "Azure RBAC with custom roles for HSO operations"
  Validation: "Regular access review and privilege verification"

Control-AC-02:
  Description: "Enforce multi-factor authentication for privileged accounts"
  Implementation: "Conditional Access policies with MFA requirements"
  Validation: "Monthly MFA compliance reporting"

Control-AC-03:
  Description: "Implement just-in-time access for administrative functions"
  Implementation: "Privileged Identity Management (PIM) activation"
  Validation: "PIM activation logs and approval workflows"
```

#### 1.2 Data Protection Controls
```yaml
Control-DP-01:
  Description: "Encrypt all data at rest using industry-standard encryption"
  Implementation: "AES-256 encryption with Azure Key Vault"
  Validation: "Encryption status monitoring and key rotation logs"

Control-DP-02:
  Description: "Implement data classification and labeling"
  Implementation: "Microsoft Purview Information Protection"
  Validation: "Data classification compliance reports"

Control-DP-03:
  Description: "Deploy data loss prevention (DLP) policies"
  Implementation: "Microsoft Purview DLP with custom policies"
  Validation: "DLP incident reports and policy effectiveness"
```

### 2. Detective Controls

#### 2.1 Security Monitoring
```yaml
Control-SM-01:
  Description: "Implement continuous security monitoring"
  Implementation: "Microsoft Sentinel with custom analytics rules"
  Validation: "24/7 SOC monitoring and incident response metrics"

Control-SM-02:
  Description: "Deploy user and entity behavior analytics (UEBA)"
  Implementation: "Microsoft Sentinel UEBA with ML-based detection"
  Validation: "Behavioral anomaly detection accuracy and tuning"

Control-SM-03:
  Description: "Implement threat intelligence integration"
  Implementation: "Microsoft Threat Intelligence and third-party feeds"
  Validation: "Threat intelligence indicator effectiveness metrics"
```

#### 2.2 Audit and Logging
```yaml
Control-AL-01:
  Description: "Maintain comprehensive audit logs for all security events"
  Implementation: "Azure Monitor and Log Analytics centralized logging"
  Validation: "Log completeness verification and retention compliance"

Control-AL-02:
  Description: "Implement log integrity protection"
  Implementation: "Azure Monitor log encryption and immutable storage"
  Validation: "Log tampering detection and integrity verification"

Control-AL-03:
  Description: "Deploy real-time log analysis and alerting"
  Implementation: "Azure Sentinel analytics rules and automated response"
  Validation: "Alert accuracy and response time metrics"
```

### 3. Responsive Controls

#### 3.1 Incident Response
```yaml
Control-IR-01:
  Description: "Establish automated incident response procedures"
  Implementation: "Azure Logic Apps playbooks for incident automation"
  Validation: "Incident response time and effectiveness metrics"

Control-IR-02:
  Description: "Implement threat containment and isolation"
  Implementation: "Automated user isolation and device quarantine"
  Validation: "Containment effectiveness and false positive rates"

Control-IR-03:
  Description: "Deploy forensic investigation capabilities"
  Implementation: "Azure Sentinel investigation tools and notebooks"
  Validation: "Investigation completeness and evidence preservation"
```

## 🔍 Threat Coverage Matrix

### 1. Entra ID Threats

| Threat Category | Threat Description | Detection Method | Response Action |
|----------------|-------------------|------------------|-----------------|
| **Credential Compromise** | Password spray, brute force attacks | Failed login analytics, impossible travel | Account lockout, conditional access |
| **Privilege Escalation** | Unauthorized role assignments | Role change monitoring | Automated role revocation |
| **Token Manipulation** | Token replay, manipulation attacks | Token anomaly detection | Token invalidation, session termination |
| **Insider Threats** | Malicious insider activities | Behavioral analytics | Investigation workflow, access review |

### 2. Dynamics 365 Threats

| Threat Category | Threat Description | Detection Method | Response Action |
|----------------|-------------------|------------------|-----------------|
| **Data Exfiltration** | Unauthorized data export | Export volume analytics | Export blocking, user investigation |
| **Business Logic Abuse** | Workflow manipulation | Process change detection | Workflow rollback, approval requirements |
| **Privilege Abuse** | Unauthorized administrative actions | Administrative activity monitoring | Privilege suspension, audit investigation |
| **Integration Attacks** | API abuse, integration exploitation | API usage analytics | Rate limiting, endpoint protection |

### 3. Cross-Platform Threats

| Threat Category | Threat Description | Detection Method | Response Action |
|----------------|-------------------|------------------|-----------------|
| **Lateral Movement** | Cross-system privilege escalation | Cross-platform correlation | Multi-system isolation |
| **Advanced Persistent Threats** | Long-term unauthorized access | Behavioral baselines | Comprehensive investigation |
| **Supply Chain Attacks** | Third-party integration compromise | Integration monitoring | Vendor isolation, security review |

## 📊 Security Metrics and KPIs

### 1. Preventive Control Metrics

| Metric | Target | Measurement Method |
|--------|--------|--------------------|
| **MFA Coverage** | 100% for privileged accounts | Active Directory reporting |
| **Patch Compliance** | 95% within 30 days | Update management reporting |
| **Access Review Completion** | 100% quarterly | PIM reporting |
| **Encryption Coverage** | 100% of sensitive data | Key Vault monitoring |

### 2. Detective Control Metrics

| Metric | Target | Measurement Method |
|--------|--------|--------------------|
| **Mean Time to Detection (MTTD)** | < 15 minutes | Sentinel analytics |
| **False Positive Rate** | < 5% | Alert accuracy analysis |
| **Threat Intelligence Coverage** | 95% of known threats | TI indicator matching |
| **Log Coverage** | 100% of security events | Log Analytics monitoring |

### 3. Responsive Control Metrics

| Metric | Target | Measurement Method |
|--------|--------|--------------------|
| **Mean Time to Response (MTTR)** | < 30 minutes | Incident response tracking |
| **Containment Success Rate** | 95% | Incident outcome analysis |
| **Recovery Time Objective (RTO)** | < 4 hours | Business continuity metrics |
| **Forensic Investigation Time** | < 24 hours | Investigation tracking |

## 🚨 Incident Classification and Response

### 1. Incident Severity Levels

#### Critical (P1)
- **Definition**: Immediate threat to business operations or data
- **Examples**: Active data breach, ransomware attack, complete system compromise
- **Response Time**: 15 minutes
- **Escalation**: Immediate C-level notification

#### High (P2)
- **Definition**: Significant security event requiring urgent attention
- **Examples**: Privilege escalation, suspected insider threat, failed containment
- **Response Time**: 1 hour
- **Escalation**: Security management notification

#### Medium (P3)
- **Definition**: Security event requiring investigation and response
- **Examples**: Policy violations, suspicious activities, security control failures
- **Response Time**: 4 hours
- **Escalation**: Team lead notification

#### Low (P4)
- **Definition**: Minor security events for monitoring and analysis
- **Examples**: Failed login attempts, minor policy violations, informational alerts
- **Response Time**: 24 hours
- **Escalation**: Standard team notification

### 2. Response Procedures

#### Immediate Response (0-15 minutes)
1. Automated containment actions
2. Initial impact assessment
3. Stakeholder notification
4. Evidence preservation

#### Short-term Response (15 minutes - 4 hours)
1. Detailed investigation
2. Threat hunting activities
3. Additional containment measures
4. Communication with affected parties

#### Long-term Response (4+ hours)
1. Root cause analysis
2. Remediation planning
3. System restoration
4. Lessons learned documentation

## 🔧 Security Tool Integration

### 1. Microsoft Security Stack Integration

```mermaid
graph TB
    A[Microsoft Sentinel] --> B[Entra ID Protection]
    A --> C[Microsoft Defender for Cloud]
    A --> D[Microsoft Defender for Office 365]
    A --> E[Microsoft Defender for Identity]
    
    B --> F[Conditional Access]
    B --> G[Identity Protection]
    
    C --> H[Cloud Security Posture]
    C --> I[Workload Protection]
    
    D --> J[Email Security]
    D --> K[Collaboration Protection]
    
    E --> L[On-premises AD Protection]
    E --> M[Hybrid Identity Security]
```

### 2. Third-party Tool Integration

- **SIEM Integration**: Splunk, QRadar connectors
- **Threat Intelligence**: MISP, ThreatConnect integration
- **Vulnerability Management**: Qualys, Nessus integration
- **Network Security**: Palo Alto, Fortinet integration

## 📋 Compliance Alignment

### 1. SOCI (System and Organisation Controls Integration)
- **Control Objective**: Ensure security, availability, and confidentiality
- **Key Requirements**: Access controls, change management, monitoring
- **Implementation**: Azure Policy compliance monitoring

### 2. Essential 8
- **Control Objective**: Mitigate cyber security incidents
- **Key Requirements**: Application control, patching, privileged access
- **Implementation**: Microsoft Defender and Sentinel integration

### 3. ASD's ISM (Information Security Manual)
- **Control Objective**: Protect Australian Government information
- **Key Requirements**: Classification, encryption, access control
- **Implementation**: Government compliance templates

### 4. ISO27001
- **Control Objective**: Information security management system
- **Key Requirements**: Risk management, continuous improvement
- **Implementation**: Automated compliance reporting

This security requirements framework provides the foundation for implementing a robust, compliant, and effective security monitoring solution using Microsoft Sentinel for HSO environments.