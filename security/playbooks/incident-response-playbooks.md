# Security Incident Response Playbooks
# Automated response workflows for Microsoft Sentinel HSO Offering

## Overview

This collection of playbooks provides automated and semi-automated responses to common security incidents detected by Microsoft Sentinel. Each playbook follows a structured approach to incident containment, investigation, and remediation.

## Playbook Categories

1. **Identity and Access Management**
2. **Data Protection and Privacy**
3. **Malware and Threat Response**
4. **Network Security Incidents**
5. **Compliance and Governance**

## 1. Identity and Access Management Playbooks

### 1.1 Compromised Account Response

**Trigger:** High-risk sign-in detected or impossible travel alert

**Automated Actions:**
1. Immediately disable user account
2. Revoke all active sessions
3. Reset user password
4. Remove from privileged groups
5. Create incident in ITSM system
6. Notify security team and user's manager

**Logic App Workflow:**
```json
{
  "definition": {
    "triggers": {
      "When_a_response_to_an_Azure_Sentinel_alert_is_triggered": {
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
        }
      }
    },
    "actions": {
      "Disable_user_account": {
        "type": "ApiConnection",
        "inputs": {
          "host": {
            "connection": {
              "name": "@parameters('$connections')['azuread']['connectionId']"
            }
          },
          "method": "patch",
          "path": "/v1.0/users/@{triggerBody()?['Entities'][0]['Name']}",
          "body": {
            "accountEnabled": false
          }
        }
      },
      "Revoke_user_sessions": {
        "type": "ApiConnection",
        "inputs": {
          "host": {
            "connection": {
              "name": "@parameters('$connections')['azuread']['connectionId']"
            }
          },
          "method": "post",
          "path": "/v1.0/users/@{triggerBody()?['Entities'][0]['Name']}/revokeSignInSessions"
        }
      },
      "Send_notification_email": {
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
            "To": "@parameters('SecurityTeamEmail')",
            "Subject": "URGENT: Compromised Account Detected - @{triggerBody()?['Entities'][0]['Name']}",
            "Body": "A compromised account has been detected and automatically disabled. Please investigate immediately."
          }
        }
      }
    }
  }
}
```

### 1.2 Privilege Escalation Response

**Trigger:** Unexpected privilege assignment detected

**Automated Actions:**
1. Document the privilege change
2. Verify legitimacy with manager
3. Create access review
4. Alert security team
5. Monitor user activity

### 1.3 Brute Force Attack Response

**Trigger:** Multiple failed login attempts detected

**Automated Actions:**
1. Block source IP address
2. Enable additional MFA requirements
3. Notify affected users
4. Create threat intelligence indicator
5. Update firewall rules

## 2. Data Protection and Privacy Playbooks

### 2.1 Data Exfiltration Response

**Trigger:** Unusual data export or large file downloads detected

**Automated Actions:**
1. Quarantine user account
2. Block file sharing capabilities
3. Preserve audit logs
4. Notify data protection officer
5. Initiate forensic investigation

**Logic App Workflow:**
```json
{
  "definition": {
    "actions": {
      "Block_user_file_sharing": {
        "type": "ApiConnection",
        "inputs": {
          "host": {
            "connection": {
              "name": "@parameters('$connections')['sharepointonline']['connectionId']"
            }
          },
          "method": "patch",
          "path": "/v1.0/users/@{triggerBody()?['Entities'][0]['Name']}",
          "body": {
            "sharingCapability": "disabled"
          }
        }
      },
      "Create_DLP_incident": {
        "type": "ApiConnection",
        "inputs": {
          "host": {
            "connection": {
              "name": "@parameters('$connections')['microsoftsecuritycenter']['connectionId']"
            }
          },
          "method": "post",
          "path": "/api/incidents",
          "body": {
            "title": "Data Exfiltration Detected",
            "description": "Unusual data export activity detected for user @{triggerBody()?['Entities'][0]['Name']}",
            "severity": "High",
            "category": "DataLossPrevention"
          }
        }
      }
    }
  }
}
```

### 2.2 Sensitive Data Exposure Response

**Trigger:** Public sharing of sensitive documents detected

**Automated Actions:**
1. Immediately remove public access
2. Identify exposed data classification
3. Notify data owners
4. Create breach assessment
5. Generate compliance report

### 2.3 GDPR/Privacy Violation Response

**Trigger:** Unauthorized access to personal data detected

**Automated Actions:**
1. Preserve evidence
2. Assess breach scope
3. Notify data protection authorities (if required)
4. Prepare breach notification
5. Implement corrective measures

## 3. Malware and Threat Response Playbooks

### 3.1 Malware Detection Response

**Trigger:** Malware detected on endpoint

**Automated Actions:**
1. Isolate infected machine
2. Scan related systems
3. Update threat intelligence
4. Block malicious indicators
5. Initiate remediation

**Logic App Workflow:**
```json
{
  "definition": {
    "actions": {
      "Isolate_machine": {
        "type": "ApiConnection",
        "inputs": {
          "host": {
            "connection": {
              "name": "@parameters('$connections')['microsoftdefenderatp']['connectionId']"
            }
          },
          "method": "post",
          "path": "/api/machines/@{triggerBody()?['Entities'][0]['Name']}/isolate",
          "body": {
            "Comment": "Automated isolation due to malware detection",
            "IsolationType": "Full"
          }
        }
      },
      "Update_threat_intelligence": {
        "type": "ApiConnection",
        "inputs": {
          "host": {
            "connection": {
              "name": "@parameters('$connections')['azuresentinel']['connectionId']"
            }
          },
          "method": "post",
          "path": "/threatintelligence/main/indicators",
          "body": {
            "pattern": "@{triggerBody()?['Entities'][0]['FileHash']}",
            "patternType": "file",
            "threatType": "malicious-activity",
            "confidence": 90
          }
        }
      }
    }
  }
}
```

### 3.2 Phishing Attack Response

**Trigger:** Phishing email or malicious link detected

**Automated Actions:**
1. Block sender and domain
2. Remove emails from all mailboxes
3. Alert affected users
4. Update URL filtering
5. Create user awareness campaign

### 3.3 Command and Control Communication

**Trigger:** C2 communication detected

**Automated Actions:**
1. Block malicious domains/IPs
2. Isolate affected systems
3. Collect network forensics
4. Update firewall rules
5. Hunt for additional compromised systems

## 4. Network Security Incident Playbooks

### 4.1 Network Intrusion Response

**Trigger:** Suspicious network activity detected

**Automated Actions:**
1. Block source IP
2. Analyze network flows
3. Check for lateral movement
4. Update network ACLs
5. Generate threat report

### 4.2 DDoS Attack Response

**Trigger:** Unusual traffic patterns detected

**Automated Actions:**
1. Enable DDoS protection
2. Scale infrastructure
3. Implement rate limiting
4. Notify network team
5. Monitor service availability

### 4.3 DNS Hijacking Response

**Trigger:** Malicious DNS queries detected

**Automated Actions:**
1. Block malicious domains
2. Update DNS filtering
3. Check for compromised systems
4. Verify DNS configurations
5. Alert network administrators

## 5. Compliance and Governance Playbooks

### 5.1 Policy Violation Response

**Trigger:** Security policy violation detected

**Automated Actions:**
1. Document violation
2. Notify policy owner
3. Create remediation plan
4. Track compliance status
5. Generate compliance report

### 5.2 Audit Finding Response

**Trigger:** Audit exception identified

**Automated Actions:**
1. Create audit incident
2. Assign to responsible team
3. Set remediation timeline
4. Track progress
5. Verify closure

### 5.3 Regulatory Compliance Response

**Trigger:** Compliance violation detected

**Automated Actions:**
1. Assess regulatory impact
2. Notify compliance team
3. Preserve evidence
4. Create remediation plan
5. Report to authorities (if required)

## Playbook Management

### Version Control
- All playbooks stored in Git repository
- Change approval process required
- Testing in non-production environment
- Rollback procedures defined

### Testing and Validation
```powershell
# Playbook testing script
$PlaybookName = "CompromisedAccountResponse"
$TestUser = "test@company.com"

# Trigger test alert
Invoke-RestMethod -Uri $SentinelAPI -Method POST -Body @{
    "AlertType" = "CompromisedAccount"
    "User" = $TestUser
    "Severity" = "High"
} -Headers $Headers

# Verify playbook execution
Start-Sleep 60
$Incident = Get-SentinelIncident -Filter "Title eq 'Test - $PlaybookName'"
if ($Incident) {
    Write-Host "Playbook executed successfully" -ForegroundColor Green
} else {
    Write-Host "Playbook execution failed" -ForegroundColor Red
}
```

### Metrics and KPIs
- Playbook execution success rate: > 99%
- Mean time to execute: < 2 minutes
- False positive rate: < 1%
- Coverage of security scenarios: > 95%

## Custom Playbook Development

### Development Guidelines
1. Follow secure coding practices
2. Include error handling
3. Implement logging and monitoring
4. Test thoroughly before deployment
5. Document all actions and decisions

### Approval Process
1. Code review by security team
2. Testing in sandbox environment
3. Security assessment
4. Change advisory board approval
5. Staged deployment to production

### Monitoring and Maintenance
- Regular playbook performance reviews
- Update threat intelligence indicators
- Tune detection thresholds
- Annual playbook effectiveness assessment