# Microsoft Sentinel Compliance Framework - ISO 27001
# This framework maps Microsoft Sentinel capabilities to ISO 27001 controls

## Overview

ISO 27001 is an international standard for information security management systems (ISMS). This document maps Microsoft Sentinel's security monitoring and incident response capabilities to relevant ISO 27001 controls.

## Control Mapping

### A.8 - Asset Management

#### A.8.1.1 - Inventory of assets
**Sentinel Implementation:**
- Asset discovery through Azure Resource Graph
- Inventory tracking via Log Analytics
- Automated asset classification

**KQL Queries:**
```kql
// Asset inventory tracking
Resources
| where type =~ 'Microsoft.Compute/virtualMachines' or type =~ 'Microsoft.Storage/storageAccounts'
| project name, type, location, resourceGroup, subscriptionId, tags
| extend Criticality = tostring(tags.Criticality)
| extend Owner = tostring(tags.Owner)
```

#### A.8.1.2 - Ownership of assets
**Sentinel Implementation:**
- Resource tagging enforcement
- Owner identification through Azure AD integration
- Responsibility tracking

**KQL Queries:**
```kql
// Assets without owners
Resources
| where isnull(tags.Owner) or tags.Owner == ""
| project name, type, resourceGroup, location
```

### A.9 - Access Control

#### A.9.1.1 - Access control policy
**Sentinel Implementation:**
- RBAC monitoring and alerting
- Access pattern analysis
- Policy compliance tracking

**Analytics Rules:**
- Privilege escalation detection
- Unusual access patterns
- Failed access attempts

#### A.9.2.1 - User registration and de-registration
**Sentinel Implementation:**
- JML (Joiners, Movers, Leavers) process monitoring
- Account lifecycle tracking
- Automated provisioning/deprovisioning alerts

**KQL Queries:**
```kql
// New user account creation
AuditLogs
| where TimeGenerated > ago(24h)
| where OperationName == "Add user"
| extend UserPrincipalName = tostring(TargetResources[0].userPrincipalName)
| extend InitiatedBy = tostring(InitiatedBy.user.userPrincipalName)
| project TimeGenerated, UserPrincipalName, InitiatedBy
```

#### A.9.2.2 - User access provisioning
**Sentinel Implementation:**
- Access provisioning monitoring
- Role assignment tracking
- Conditional access compliance

**KQL Queries:**
```kql
// Role assignments in last 24 hours
AuditLogs
| where TimeGenerated > ago(24h)
| where OperationName == "Add member to role"
| extend User = tostring(TargetResources[0].userPrincipalName)
| extend Role = tostring(TargetResources[1].displayName)
| extend InitiatedBy = tostring(InitiatedBy.user.userPrincipalName)
| project TimeGenerated, User, Role, InitiatedBy
```

### A.10 - Cryptography

#### A.10.1.1 - Policy on the use of cryptographic controls
**Sentinel Implementation:**
- TLS/SSL version monitoring
- Encryption status tracking
- Certificate management monitoring

**KQL Queries:**
```kql
// Weak encryption protocols
AzureDiagnostics
| where TimeGenerated > ago(24h)
| where Category == "ApplicationGatewayAccessLog"
| where tls_version_s in ("TLSv1.0", "TLSv1.1")
| summarize count() by clientIP_s, tls_version_s
```

### A.12 - Operations Security

#### A.12.1.1 - Documented operating procedures
**Sentinel Implementation:**
- Incident response playbooks
- Automated remediation workflows
- Standard operating procedures for security events

#### A.12.4.1 - Event logging
**Sentinel Implementation:**
- Comprehensive log collection from all sources
- Event correlation and analysis
- Long-term log retention

**Data Sources:**
- Azure Active Directory logs
- Azure Activity logs
- Office 365 audit logs
- Security events from endpoints
- Network security group flow logs

#### A.12.6.1 - Management of technical vulnerabilities
**Sentinel Implementation:**
- Vulnerability scanning integration
- Patch management monitoring
- Security assessment tracking

**KQL Queries:**
```kql
// Missing security updates
Update
| where TimeGenerated > ago(7d)
| where UpdateState == "Needed" and Classification == "Security Updates"
| summarize count() by Computer, Title
```

### A.13 - Communications Security

#### A.13.1.1 - Network controls
**Sentinel Implementation:**
- Network traffic monitoring
- Firewall log analysis
- Intrusion detection

**KQL Queries:**
```kql
// Suspicious network connections
AzureNetworkAnalytics_CL
| where TimeGenerated > ago(1h)
| where FlowStatus_s == "D" // Denied flows
| summarize DeniedConnections = count() by SrcIP_s, DestIP_s, DestPort_d
| where DeniedConnections > 10
```

### A.14 - System Acquisition, Development and Maintenance

#### A.14.2.1 - Secure development policy
**Sentinel Implementation:**
- DevOps security monitoring
- Code repository activity tracking
- Deployment pipeline security

### A.16 - Information Security Incident Management

#### A.16.1.1 - Responsibilities and procedures
**Sentinel Implementation:**
- Incident response procedures in Sentinel playbooks
- Automated incident creation and assignment
- Escalation workflows

#### A.16.1.2 - Reporting information security events
**Sentinel Implementation:**
- Automated incident detection and alerting
- Integration with ITSM systems
- Stakeholder notification workflows

#### A.16.1.3 - Reporting information security weaknesses
**Sentinel Implementation:**
- Security recommendation tracking
- Vulnerability assessment integration
- Continuous security posture monitoring

### A.17 - Information Security Aspects of Business Continuity Management

#### A.17.1.2 - Implementing information security continuity
**Sentinel Implementation:**
- Business continuity monitoring
- Disaster recovery testing tracking
- Service availability monitoring

## Compliance Automation

### Daily Compliance Checks
```kql
// Daily ISO 27001 compliance dashboard
let ComplianceCheck = (Control: string, Query: string, Threshold: long) {
    print Control = Control, Status = iff(toscalar(Query) > Threshold, "Non-Compliant", "Compliant")
};
union
    (ComplianceCheck("A.9.2.1", "AuditLogs | where TimeGenerated > ago(1d) | where OperationName == 'Add user' | count", 5)),
    (ComplianceCheck("A.12.4.1", "AzureActivity | where TimeGenerated > ago(1h) | count", 0)),
    (ComplianceCheck("A.16.1.1", "SecurityIncident | where TimeGenerated > ago(1d) | where Status == 'New' | count", 10))
```

### Monthly Compliance Reports
```kql
// Monthly access review compliance
AuditLogs
| where TimeGenerated > ago(30d)
| where OperationName in ("Add member to role", "Remove member from role")
| summarize RoleChanges = count() by bin(TimeGenerated, 1d)
| render timechart
```

## Key Performance Indicators (KPIs)

1. **A.9 - Access Control**
   - Mean Time to Detect (MTTD) unauthorized access: < 15 minutes
   - Mean Time to Respond (MTTR) to access violations: < 1 hour

2. **A.12 - Operations Security**
   - Log coverage: > 95% of all systems
   - Event correlation accuracy: > 90%

3. **A.16 - Incident Management**
   - Incident detection rate: > 95%
   - False positive rate: < 5%

## Documentation Requirements

- [ ] Information Security Policy documented
- [ ] Access Control Procedures defined
- [ ] Incident Response Plan created
- [ ] Business Continuity Plan established
- [ ] Risk Assessment conducted
- [ ] Security Awareness Training completed

## Audit Trail

All Sentinel activities are logged and can be audited:
- Analytics rule modifications
- Incident handling activities
- User access to sensitive data
- Configuration changes
- Playbook executions

## Next Steps

1. Implement continuous monitoring queries
2. Set up automated compliance reporting
3. Define compliance thresholds and alerts
4. Integrate with GRC (Governance, Risk, Compliance) tools
5. Conduct regular compliance assessments