# Security Best Practices - Microsoft Sentinel HSO Offering

## Overview

This document outlines security best practices for implementing and maintaining Microsoft Sentinel in a Hosted Service Organization (HSO) environment. These practices align with industry standards including OWASP, NIST, ISO 27001, and the Essential Eight.

## Identity and Access Management

### 1. Principle of Least Privilege

**Implementation:**
- Grant minimum required permissions for job functions
- Use Azure AD Privileged Identity Management (PIM) for elevated access
- Implement just-in-time (JIT) access for administrative operations
- Regular access reviews and certification

**Sentinel Configuration:**
```kql
// Monitor privilege escalation
AuditLogs
| where TimeGenerated > ago(24h)
| where OperationName == "Add member to role"
| where TargetResources[1].displayName contains "Admin"
| extend User = tostring(TargetResources[0].userPrincipalName)
| extend Role = tostring(TargetResources[1].displayName)
| extend InitiatedBy = tostring(InitiatedBy.user.userPrincipalName)
| project TimeGenerated, User, Role, InitiatedBy
```

### 2. Multi-Factor Authentication (MFA)

**Requirements:**
- MFA mandatory for all privileged accounts
- MFA required for Sentinel access
- Hardware tokens for high-privilege users
- Risk-based authentication policies

**Configuration:**
```json
{
  "conditionalAccessPolicy": {
    "displayName": "Require MFA for Sentinel Access",
    "state": "enabled",
    "conditions": {
      "applications": {
        "includeApplications": ["Microsoft Sentinel"]
      }
    },
    "grantControls": {
      "operator": "AND",
      "builtInControls": ["mfa"]
    }
  }
}
```

### 3. Account Lifecycle Management

**Joiners Process:**
1. Manager approval required
2. Background check completion
3. Security training completion
4. Minimum access provisioning
5. 30-day access review

**Movers Process:**
1. Role change approval
2. Access recertification
3. Previous access removal
4. New access provisioning
5. Audit trail creation

**Leavers Process:**
1. Immediate account disabling
2. Access revocation within 15 minutes
3. Data transfer to manager
4. Equipment return verification
5. Final access certification

## Data Protection

### 1. Data Classification

**Classification Levels:**
- **Public**: No restrictions
- **Internal**: HSO employees only
- **Confidential**: Authorized personnel only
- **Restricted**: Executive approval required

**Sentinel Implementation:**
```kql
// Monitor access to classified data
OfficeActivity
| where TimeGenerated > ago(1h)
| where SourceFileName contains "Confidential" or SourceFileName contains "Restricted"
| project TimeGenerated, UserId, Operation, SourceFileName, ClientIP
```

### 2. Data Loss Prevention (DLP)

**Policies:**
- Block sharing of sensitive data externally
- Monitor bulk data downloads
- Encrypt data in transit and at rest
- Regular data access audits

**Detection Rules:**
```kql
// Unusual data export activity
OfficeActivity
| where TimeGenerated > ago(1h)
| where Operation in ("FileDownloaded", "FileCopied")
| summarize Downloads = count() by UserId, bin(TimeGenerated, 5m)
| where Downloads > 20
```

### 3. Encryption Requirements

**Standards:**
- TLS 1.2+ for data in transit
- AES-256 for data at rest
- Key management via Azure Key Vault
- Regular key rotation (90 days)

## Network Security

### 1. Network Segmentation

**Implementation:**
- Separate security monitoring network
- Network Security Groups (NSGs) with deny-by-default
- Application Security Groups for micro-segmentation
- Zero Trust network architecture

**Monitoring:**
```kql
// Unusual network traffic patterns
AzureNetworkAnalytics_CL
| where TimeGenerated > ago(1h)
| where FlowStatus_s == "A"  // Allowed flows
| summarize BytesTransferred = sum(L7BytesTotalCount_d) by SrcIP_s, DestIP_s
| where BytesTransferred > 1000000  // >1MB transfers
```

### 2. Firewall Management

**Policies:**
- Default deny all inbound traffic
- Explicit allow rules with business justification
- Regular rule review and cleanup
- Geo-blocking for high-risk countries

### 3. Intrusion Detection and Prevention

**Implementation:**
- Azure Firewall with threat intelligence
- Network intrusion detection rules
- Automated blocking of malicious IPs
- Integration with threat intelligence feeds

## Application Security

### 1. Secure Development Lifecycle (SDLC)

**OWASP Integration:**
- Static Application Security Testing (SAST)
- Dynamic Application Security Testing (DAST)
- Dependency vulnerability scanning
- Secure code review process

**DevSecOps Pipeline:**
```yaml
stages:
- stage: SecurityScan
  jobs:
  - job: SAST
    steps:
    - task: SecurityCodeAnalysis@1
      inputs:
        toolLogsNotFoundAction: 'Standard'
  - job: DependencyScan
    steps:
    - task: dependency-check@6
      inputs:
        projectName: 'SentinelHSO'
        scanPath: '$(build.sourcesDirectory)'
```

### 2. API Security

**Requirements:**
- OAuth 2.0 / OpenID Connect authentication
- Rate limiting (100 requests/minute)
- Input validation and sanitization
- API gateway with security policies

**Monitoring:**
```kql
// API abuse detection
AzureDiagnostics
| where TimeGenerated > ago(1h)
| where Category == "ApplicationGatewayAccessLog"
| summarize RequestCount = count() by clientIP_s, bin(TimeGenerated, 1m)
| where RequestCount > 100
```

### 3. Web Application Security

**OWASP Top 10 Protection:**
1. **A01 - Broken Access Control**: RBAC implementation
2. **A02 - Cryptographic Failures**: Strong encryption
3. **A03 - Injection**: Input validation and parameterized queries
4. **A04 - Insecure Design**: Threat modeling and secure architecture
5. **A05 - Security Misconfiguration**: Security baselines and hardening
6. **A06 - Vulnerable Components**: Dependency scanning and updates
7. **A07 - Authentication Failures**: MFA and strong password policies
8. **A08 - Software Integrity Failures**: Code signing and CI/CD security
9. **A09 - Logging Failures**: Comprehensive audit logging
10. **A10 - SSRF**: Input validation and network controls

## Incident Response

### 1. Incident Classification

**Severity Levels:**
- **Critical**: Business-critical systems compromised
- **High**: Significant security impact
- **Medium**: Limited security impact
- **Low**: Minimal or no security impact

### 2. Response Procedures

**Critical Incidents (15-minute response):**
1. Immediate containment
2. Executive notification
3. External communication plan
4. Forensic preservation
5. Recovery planning

**Automated Response:**
```json
{
  "playbook": "CriticalIncidentResponse",
  "triggers": ["HighSeverityAlert"],
  "actions": [
    "IsolateAffectedSystems",
    "NotifySOCManager",
    "CreateWarRoom",
    "PreserveEvidence",
    "InitiateForensics"
  ]
}
```

### 3. Business Continuity

**Requirements:**
- Recovery Time Objective (RTO): 4 hours
- Recovery Point Objective (RPO): 1 hour
- Backup and disaster recovery testing
- Alternative site activation procedures

## Compliance and Governance

### 1. Regulatory Compliance

**Frameworks:**
- ISO 27001 Information Security Management
- SOCI (System Organisation Controls and Improvement) 
- Essential Eight (Australian Government)
- GDPR Data Protection Regulation

**Compliance Monitoring:**
```kql
// ISO 27001 A.12.4.1 - Event logging compliance
union 
    SecurityEvent,
    AuditLogs,
    SigninLogs,
    AzureActivity
| where TimeGenerated > ago(24h)
| summarize EventCount = count() by Type
| extend ComplianceStatus = iff(EventCount > 0, "Compliant", "Non-Compliant")
```

### 2. Risk Management

**Risk Assessment Process:**
1. Asset identification and valuation
2. Threat and vulnerability assessment
3. Risk calculation (Impact × Likelihood)
4. Risk treatment planning
5. Regular risk review and updates

**Risk Monitoring:**
```kql
// High-risk activity monitoring
SecurityIncident
| where TimeGenerated > ago(7d)
| where Severity in ("High", "Critical")
| summarize IncidentCount = count() by Classification
| extend RiskLevel = case(
    IncidentCount > 10, "Critical",
    IncidentCount > 5, "High",
    IncidentCount > 2, "Medium",
    "Low"
)
```

### 3. Audit and Assessment

**Regular Assessments:**
- Monthly vulnerability scans
- Quarterly penetration testing
- Annual security audits
- Continuous compliance monitoring

**Audit Trail Requirements:**
- 7-year retention for compliance data
- Immutable audit logs
- Regular integrity verification
- Third-party audit support

## Training and Awareness

### 1. Security Training Program

**Training Requirements:**
- Annual security awareness training
- Role-based security training
- Incident response training
- Compliance training (GDPR, etc.)

**Training Metrics:**
```kql
// Training completion tracking
AuditLogs
| where TimeGenerated > ago(90d)
| where OperationName contains "training"
| summarize 
    TrainingCompleted = count(),
    UniqueUsers = dcount(tostring(InitiatedBy.user.userPrincipalName))
by bin(TimeGenerated, 7d)
```

### 2. Phishing Simulation

**Program Elements:**
- Monthly phishing simulations
- Targeted training for failed tests
- Reporting mechanism for suspicious emails
- Metrics tracking and improvement

### 3. Security Culture

**Culture Building:**
- Regular security communications
- Security champion program
- Recognition for security behaviors
- Integration with performance reviews

## Continuous Improvement

### 1. Security Metrics

**Key Performance Indicators:**
- Mean Time to Detect (MTTD): < 15 minutes
- Mean Time to Respond (MTTR): < 1 hour
- False Positive Rate: < 5%
- Security Training Completion: > 95%
- Vulnerability Remediation: < 30 days

### 2. Lessons Learned

**Process:**
- Post-incident reviews
- Root cause analysis
- Process improvement recommendations
- Knowledge base updates
- Training material updates

### 3. Threat Intelligence

**Integration:**
- External threat feeds
- Industry information sharing
- Government threat bulletins
- Vendor security advisories

**Implementation:**
```kql
// Threat intelligence correlation
ThreatIntelligenceIndicator
| where TimeGenerated > ago(1h)
| where Active == true
| join kind=inner (
    CommonSecurityLog
    | where TimeGenerated > ago(1h)
) on $left.NetworkIP == $right.SourceIP
```

## Implementation Checklist

### Phase 1: Foundation (Weeks 1-2)
- [ ] Identity and access management setup
- [ ] Network security controls implementation
- [ ] Basic monitoring and alerting
- [ ] Initial training delivery

### Phase 2: Enhancement (Weeks 3-4)
- [ ] Advanced analytics rules deployment
- [ ] Automated response playbooks
- [ ] Compliance framework implementation
- [ ] Threat intelligence integration

### Phase 3: Optimization (Weeks 5-6)
- [ ] Performance tuning
- [ ] False positive reduction
- [ ] Advanced use cases
- [ ] Continuous improvement processes

### Phase 4: Maturity (Ongoing)
- [ ] Regular assessments and updates
- [ ] Advanced threat hunting
- [ ] Proactive security measures
- [ ] Industry best practice adoption