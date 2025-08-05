# JML (Joiners, Movers, Leavers) Automation Framework
# Automated workflows for managing user lifecycle in Microsoft Sentinel environment

## Overview

The JML framework ensures proper management of user access throughout their lifecycle within the organization. This includes automated processes for:
- **Joiners**: New user onboarding and access provisioning
- **Movers**: Role changes and access modifications
- **Leavers**: User offboarding and access revocation

## Architecture

```
Azure AD → Logic Apps → Sentinel Analytics → Automated Response
    ↓
Security Groups → RBAC Updates → Access Reviews → Compliance Reports
```

## Joiners Workflow

### 1. New User Detection
```kql
// New user creation monitoring
AuditLogs
| where TimeGenerated > ago(1h)
| where OperationName == "Add user"
| extend NewUser = tostring(TargetResources[0].userPrincipalName)
| extend CreatedBy = tostring(InitiatedBy.user.userPrincipalName)
| extend Department = tostring(TargetResources[0].modifiedProperties[0].newValue)
| project TimeGenerated, NewUser, CreatedBy, Department
```

### 2. Automated Security Group Assignment
**Logic App Workflow:**
1. Detect new user creation
2. Extract user attributes (department, role, location)
3. Assign to appropriate security groups
4. Add to Sentinel monitoring groups
5. Create audit trail

### 3. Initial Access Provisioning
**Security Groups for New Users:**
- `SG-Sentinel-Users-Basic`: Basic Sentinel read access
- `SG-Security-Awareness`: Security training group
- `SG-MFA-Required`: Enforce MFA requirements

### 4. Onboarding Checklist
```json
{
  "joinersChecklist": {
    "securityTraining": "required",
    "mfaSetup": "mandatory",
    "accessReview": "30days",
    "backgroundCheck": "beforeAccess",
    "dataClassification": "training"
  }
}
```

## Movers Workflow

### 1. Role Change Detection
```kql
// Role changes and moves
AuditLogs
| where TimeGenerated > ago(1h)
| where OperationName in ("Add member to role", "Remove member from role")
| extend User = tostring(TargetResources[0].userPrincipalName)
| extend Role = tostring(TargetResources[1].displayName)
| extend Action = iff(OperationName contains "Add", "Added", "Removed")
| extend ChangedBy = tostring(InitiatedBy.user.userPrincipalName)
| project TimeGenerated, User, Role, Action, ChangedBy
```

### 2. Automated Access Recertification
**Logic App Workflow:**
1. Detect role changes
2. Trigger access review for new role
3. Remove previous role permissions (if applicable)
4. Notify managers for approval
5. Update Sentinel RBAC assignments

### 3. Privilege Escalation Monitoring
```kql
// Detect privilege escalation during moves
let PrivilegedRoles = dynamic(["Global Administrator", "Security Administrator", "Privileged Role Administrator"]);
AuditLogs
| where TimeGenerated > ago(24h)
| where OperationName == "Add member to role"
| extend User = tostring(TargetResources[0].userPrincipalName)
| extend Role = tostring(TargetResources[1].displayName)
| where Role in (PrivilegedRoles)
| join kind=leftanti (
    AuditLogs
    | where TimeGenerated between (ago(30d) .. ago(24h))
    | where OperationName == "Add member to role"
    | extend User = tostring(TargetResources[0].userPrincipalName)
    | extend Role = tostring(TargetResources[1].displayName)
    | where Role in (PrivilegedRoles)
    | distinct User
) on User
| project TimeGenerated, User, Role, NewPrivilegedUser = "Yes"
```

## Leavers Workflow

### 1. Departure Detection
```kql
// User account disabling/deletion
AuditLogs
| where TimeGenerated > ago(1h)
| where OperationName in ("Disable account", "Delete user", "Update user")
| where TargetResources[0].modifiedProperties has "AccountEnabled"
| extend User = tostring(TargetResources[0].userPrincipalName)
| extend Action = iff(OperationName == "Delete user", "Deleted", "Disabled")
| extend DisabledBy = tostring(InitiatedBy.user.userPrincipalName)
| project TimeGenerated, User, Action, DisabledBy
```

### 2. Automated Access Revocation
**Logic App Workflow:**
1. Detect user departure
2. Immediately disable account
3. Remove from all security groups
4. Revoke all role assignments
5. Backup user data
6. Create audit trail

### 3. Data Retention and Transfer
```kql
// Track data access before departure
OfficeActivity
| where TimeGenerated > ago(30d)
| where UserId == "{departed_user_email}"
| where Operation in ("FileDownloaded", "FileAccessed", "Send")
| summarize 
    LastActivity = max(TimeGenerated),
    FilesAccessed = dcount(SourceFileName),
    EmailsSent = countif(Operation == "Send")
by UserId
```

### 4. Leaver Checklist
```json
{
  "leaversChecklist": {
    "accessRevocation": "immediate",
    "dataTransfer": "managerReview",
    "equipmentReturn": "mandatory",
    "exitInterview": "required",
    "complianceSign-off": "beforeFinalPay"
  }
}
```

## Automated Workflows (Logic Apps)

### Joiner Automation Logic App
```json
{
  "definition": {
    "triggers": {
      "When_new_user_created": {
        "type": "ApiConnection",
        "inputs": {
          "host": {
            "connection": {
              "name": "@parameters('$connections')['azuread']['connectionId']"
            }
          },
          "method": "get",
          "path": "/v1.0/users",
          "$filter": "createdDateTime ge @{addDays(utcNow(), -1)}"
        }
      }
    },
    "actions": {
      "Add_to_security_groups": {
        "type": "ApiConnection",
        "inputs": {
          "host": {
            "connection": {
              "name": "@parameters('$connections')['azuread']['connectionId']"
            }
          },
          "method": "post",
          "path": "/v1.0/groups/@{variables('SentinelUsersGroup')}/members/$ref",
          "body": {
            "@odata.id": "https://graph.microsoft.com/v1.0/users/@{triggerBody()?['id']}"
          }
        }
      },
      "Create_sentinel_incident": {
        "type": "ApiConnection",
        "inputs": {
          "host": {
            "connection": {
              "name": "@parameters('$connections')['azuresentinel']['connectionId']"
            }
          },
          "method": "post",
          "path": "/Incidents",
          "body": {
            "title": "New User Onboarding - @{triggerBody()?['userPrincipalName']}",
            "description": "Automated onboarding process initiated",
            "severity": "Informational"
          }
        }
      }
    }
  }
}
```

### Mover Automation Logic App
```json
{
  "definition": {
    "triggers": {
      "When_role_assignment_changes": {
        "type": "ApiConnection",
        "inputs": {
          "host": {
            "connection": {
              "name": "@parameters('$connections')['azuresentinel']['connectionId']"
            }
          },
          "method": "get",
          "path": "/AnalyticsRules/triggers",
          "ruleName": "RoleChangeDetection"
        }
      }
    },
    "actions": {
      "Trigger_access_review": {
        "type": "ApiConnection",
        "inputs": {
          "host": {
            "connection": {
              "name": "@parameters('$connections')['azuread']['connectionId']"
            }
          },
          "method": "post",
          "path": "/v1.0/identityGovernance/accessReviews/definitions",
          "body": {
            "displayName": "Role Change Access Review - @{triggerBody()?['user']}",
            "scope": {
              "principalScopes": [
                {
                  "@odata.type": "#microsoft.graph.userScope",
                  "subject": "@{triggerBody()?['user']}"
                }
              ]
            }
          }
        }
      }
    }
  }
}
```

### Leaver Automation Logic App
```json
{
  "definition": {
    "triggers": {
      "When_user_disabled": {
        "type": "ApiConnection",
        "inputs": {
          "host": {
            "connection": {
              "name": "@parameters('$connections')['azuread']['connectionId']"
            }
          },
          "method": "get",
          "path": "/v1.0/auditLogs/directoryAudits",
          "$filter": "activityDisplayName eq 'Disable account'"
        }
      }
    },
    "actions": {
      "Remove_from_all_groups": {
        "type": "ApiConnection",
        "inputs": {
          "host": {
            "connection": {
              "name": "@parameters('$connections')['azuread']['connectionId']"
            }
          },
          "method": "get",
          "path": "/v1.0/users/@{triggerBody()?['targetResources'][0]['id']}/memberOf"
        }
      },
      "Revoke_role_assignments": {
        "type": "ApiConnection",
        "inputs": {
          "host": {
            "connection": {
              "name": "@parameters('$connections')['azurerm']['connectionId']"
            }
          },
          "method": "delete",
          "path": "/subscriptions/@{parameters('subscriptionId')}/providers/Microsoft.Authorization/roleAssignments"
        }
      },
      "Create_offboarding_incident": {
        "type": "ApiConnection",
        "inputs": {
          "host": {
            "connection": {
              "name": "@parameters('$connections')['azuresentinel']['connectionId']"
            }
          },
          "method": "post",
          "path": "/Incidents",
          "body": {
            "title": "User Offboarding - @{triggerBody()?['targetResources'][0]['userPrincipalName']}",
            "description": "Automated offboarding process initiated",
            "severity": "Medium"
          }
        }
      }
    }
  }
}
```

## Monitoring and Compliance

### JML Activity Dashboard
```kql
// JML activity summary
union
    (AuditLogs | where OperationName == "Add user" | extend Activity = "Joiners", User = tostring(TargetResources[0].userPrincipalName)),
    (AuditLogs | where OperationName in ("Add member to role", "Remove member from role") | extend Activity = "Movers", User = tostring(TargetResources[0].userPrincipalName)),
    (AuditLogs | where OperationName in ("Disable account", "Delete user") | extend Activity = "Leavers", User = tostring(TargetResources[0].userPrincipalName))
| where TimeGenerated > ago(30d)
| summarize Count = count() by Activity, bin(TimeGenerated, 1d)
| render timechart
```

### Access Review Compliance
```kql
// Track access review completion
AuditLogs
| where TimeGenerated > ago(30d)
| where OperationName contains "access review"
| summarize 
    ReviewsStarted = countif(OperationName == "Create access review"),
    ReviewsCompleted = countif(OperationName == "Complete access review"),
    CompletionRate = round(todouble(countif(OperationName == "Complete access review")) / todouble(countif(OperationName == "Create access review")) * 100, 1)
by bin(TimeGenerated, 7d)
```

## Security Controls

### 1. Segregation of Duties
- No single person can complete entire JML process
- Manager approval required for privilege changes
- HR and IT must both approve high-privilege access

### 2. Audit Trail
- All JML activities logged in Sentinel
- Immutable audit logs with 1-year retention
- Regular compliance reporting

### 3. Exception Handling
```kql
// Emergency access exceptions
AuditLogs
| where TimeGenerated > ago(24h)
| where OperationName == "Add member to role"
| where TargetResources[1].displayName contains "Emergency"
| extend User = tostring(TargetResources[0].userPrincipalName)
| extend EmergencyRole = tostring(TargetResources[1].displayName)
| project TimeGenerated, User, EmergencyRole, InitiatedBy
```

## Integration Points

1. **HR Systems**: Employee status changes
2. **Active Directory**: User account management
3. **ITSM Tools**: Incident and request management
4. **Compliance Systems**: Audit and reporting
5. **Security Tools**: Access monitoring and analysis

## Key Performance Indicators (KPIs)

- **Joiner Time-to-Productivity**: < 4 hours
- **Mover Access Update**: < 2 hours
- **Leaver Access Revocation**: < 15 minutes
- **Access Review Completion**: > 95%
- **Exception Rate**: < 2%
- **Compliance Score**: > 98%