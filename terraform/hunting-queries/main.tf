# Hunting Queries Module for HSO Microsoft Sentinel Security Solution
# Focused hunting queries for D365, Power Platform, and partner scenarios

terraform {
  required_providers {
    azapi = {
      source  = "Azure/azapi"
      version = "~> 1.10"
    }
  }
}

# D365 Cross-Platform Activity Hunt
resource "azapi_resource" "d365_cross_platform_hunt" {
  type      = "Microsoft.SecurityInsights/savedSearches@2023-02-01"
  name      = "${var.query_name_prefix}D365-CrossPlatformActivityHunt"
  parent_id = var.sentinel_workspace_id

  body = jsonencode({
    properties = {
      displayName = "${var.query_name_prefix}D365 Cross-Platform Activity Hunt"
      description = "Hunt for suspicious activities across multiple D365 applications by the same user"
      category = "Hunting Queries"
      query = <<-EOT
        // Hunt for users with unusual cross-platform D365 activity
        let timeRange = 24h;
        let d365Activities = AuditLogs
        | where TimeGenerated > ago(timeRange)
        | where OperationName has_any ("D365", "Dynamics", "Finance", "Business Central", "Sales", "Marketing")
        | extend UserInfo = parse_json(tostring(InitiatedBy.user))
        | extend UserPrincipalName = tostring(UserInfo.userPrincipalName)
        | where isnotempty(UserPrincipalName)
        | extend D365App = case(
            OperationName has "Finance" or OperationName has "F&O", "Finance & Operations",
            OperationName has "Business Central" or OperationName has "BC", "Business Central", 
            OperationName has "Sales", "Sales",
            OperationName has "Marketing", "Marketing",
            OperationName has "Service", "Customer Service",
            "Other D365"
        )
        | summarize 
            AppCount = dcount(D365App),
            ActivityCount = count(),
            Apps = make_set(D365App),
            FirstActivity = min(TimeGenerated),
            LastActivity = max(TimeGenerated)
        by UserPrincipalName
        | where AppCount >= 3 and ActivityCount > 20  // Multiple apps with high activity
        | order by ActivityCount desc;
        
        d365Activities
      EOT
      tags = ["D365", "Cross-Platform", "User Behavior"]
    }
  })
}

# Power Platform Data Flow Hunt
resource "azapi_resource" "power_platform_data_flow_hunt" {
  type      = "Microsoft.SecurityInsights/savedSearches@2023-02-01"
  name      = "${var.query_name_prefix}PowerPlatform-DataFlowHunt"
  parent_id = var.sentinel_workspace_id

  body = jsonencode({
    properties = {
      displayName = "${var.query_name_prefix}Power Platform Data Flow Hunt"
      description = "Hunt for unusual data flow patterns across Power Platform applications"
      category = "Hunting Queries"
      query = <<-EOT
        // Hunt for suspicious Power Platform data flows
        let timeRange = 24h;
        let powerPlatformActivities = AuditLogs
        | where TimeGenerated > ago(timeRange)
        | where OperationName has_any ("Power", "Flow", "Apps", "BI", "Automate")
        | where ActivityDisplayName has_any ("Export", "Download", "Share", "Connect", "Copy")
        | extend UserInfo = parse_json(tostring(InitiatedBy.user))
        | extend UserPrincipalName = tostring(UserInfo.userPrincipalName)
        | where isnotempty(UserPrincipalName)
        | extend PowerApp = case(
            OperationName has "Power Apps", "Power Apps",
            OperationName has "Power BI", "Power BI",
            OperationName has "Power Automate" or OperationName has "Flow", "Power Automate",
            OperationName has "Power Pages", "Power Pages",
            "Other Power Platform"
        )
        | summarize 
            DataOperations = count(),
            Apps = make_set(PowerApp),
            Operations = make_set(ActivityDisplayName),
            TimeSpan = max(TimeGenerated) - min(TimeGenerated)
        by UserPrincipalName
        | where DataOperations > 10 and array_length(Apps) > 1  // High volume across multiple apps
        | extend TimeSpanHours = TimeSpan / 1h
        | where TimeSpanHours < 2  // Compressed time frame suggests automation or malicious activity
        | order by DataOperations desc;
        
        powerPlatformActivities
      EOT
      tags = ["Power Platform", "Data Flow", "Exfiltration"]
    }
  })
}

# Partner Tenant Access Hunt
resource "azapi_resource" "partner_tenant_access_hunt" {
  type      = "Microsoft.SecurityInsights/savedSearches@2023-02-01"
  name      = "${var.query_name_prefix}Partner-TenantAccessHunt"
  parent_id = var.sentinel_workspace_id

  body = jsonencode({
    properties = {
      displayName = "${var.query_name_prefix}Partner Tenant Access Hunt"
      description = "Hunt for unusual partner access patterns across multiple customer tenants"
      category = "Hunting Queries"
      query = <<-EOT
        // Hunt for suspicious partner tenant access patterns
        let timeRange = 7d;
        let partnerActivities = AuditLogs
        | where TimeGenerated > ago(timeRange)
        | extend UserInfo = parse_json(tostring(InitiatedBy.user))
        | extend UserPrincipalName = tostring(UserInfo.userPrincipalName)
        | where UserPrincipalName has "@hso.com" or UserPrincipalName has "partner"
        | extend CustomerTenant = tostring(TargetResources[0].id)
        | where isnotempty(CustomerTenant)
        | extend AccessType = case(
            OperationName has "Delegated", "Delegated Admin",
            OperationName has "CSP", "CSP Access",
            OperationName has "Partner", "Partner Access",
            "Other"
        )
        | summarize 
            TenantCount = dcount(CustomerTenant),
            ActivityCount = count(),
            AccessTypes = make_set(AccessType),
            Tenants = make_set(CustomerTenant),
            FirstAccess = min(TimeGenerated),
            LastAccess = max(TimeGenerated)
        by UserPrincipalName
        | where TenantCount > 3 or (TenantCount > 1 and ActivityCount > 50)  // Multiple tenants or high activity
        | extend AccessPattern = case(
            TenantCount > 10, "High Volume Multi-Tenant",
            TenantCount > 5, "Medium Volume Multi-Tenant", 
            ActivityCount > 100, "High Activity Single/Few Tenants",
            "Normal"
        )
        | where AccessPattern != "Normal"
        | order by TenantCount desc, ActivityCount desc;
        
        partnerActivities
      EOT
      tags = ["Partner Access", "Multi-Tenant", "CSP"]
    }
  })
}
        
        // Stage 3: Combine and analyze patterns
        roleAssignments
        | join kind=leftouter (suspiciousSignins) on $left.TargetUser == $right.UserPrincipalName
        | where SigninTime between ((TimeGenerated - 2h) .. (TimeGenerated + 2h))
        | project-away UserPrincipalName
        | extend SuspicionScore = case(
            RiskLevelDuringSignIn == "high", 100,
            RiskLevelDuringSignIn == "medium", 75,
            isnotempty(RiskLevelDuringSignIn), 50,
            25
        )
        | extend GeoLocation = strcat(LocationDetails.countryOrRegion, " - ", LocationDetails.city)
        | extend HuntingInsights = pack(
            "RoleAssignmentTime", TimeGenerated,
            "SuspiciousSigninTime", SigninTime,
            "TimeDifference", SigninTime - TimeGenerated,
            "SuspicionScore", SuspicionScore,
            "Investigation_Priority", case(
                SuspicionScore >= 75, "High",
                SuspicionScore >= 50, "Medium",
                "Low"
            )
        )
        | order by SuspicionScore desc, TimeGenerated desc
        | project TimeGenerated, InitiatedBy, TargetUser, RoleName, IPAddress, GeoLocation, 
                  SuspicionScore, HuntingInsights
      EOT
      tags = [
        {
          name = "description"
          value = "Advanced multi-stage privilege escalation hunting"
        },
        {
          name = "techniques"
          value = "T1078.004,T1098"
        },
        {
          name = "severity"
          value = "High"
        }
      ]
    }
  })
}

resource "azapi_resource" "entra_id_token_manipulation_hunt" {
  type      = "Microsoft.SecurityInsights/savedSearches@2023-02-01"
  name      = "${var.query_name_prefix}EntraID-TokenManipulationHunt"
  parent_id = var.sentinel_workspace_id

  body = jsonencode({
    properties = {
      displayName = "${var.query_name_prefix}Entra ID - Token Manipulation and Replay Hunt"
      description = "Hunt for token-based attacks including token replay, manipulation, and suspicious token usage patterns"
      category = "Hunting Queries"
      query = <<-EOT
        // Token Manipulation Hunt - Advanced Analysis
        let timeRange = 24h;
        let suspiciousPatterns = dynamic([
            "TokenReplay", "TokenManipulation", "UnusualTokenLifetime", 
            "CrossTenantToken", "SuspiciousRefreshPattern"
        ]);
        
        // Analyze sign-in patterns for token anomalies
        SigninLogs
        | where TimeGenerated > ago(timeRange)
        | where isnotempty(UniqueTokenIdentifier)
        | extend TokenLifetime = datetime_diff('minute', TokenIssuerType, CreatedDateTime)
        | extend RefreshTokenAge = datetime_diff('hour', TimeGenerated, CreatedDateTime)
        
        // Identify potential token replay attacks
        | summarize 
            SigninCount = count(),
            UniqueIPs = dcount(IPAddress),
            UniqueLocations = dcount(strcat(LocationDetails.countryOrRegion, LocationDetails.city)),
            IPAddresses = make_set(IPAddress),
            Countries = make_set(LocationDetails.countryOrRegion),
            Applications = make_set(AppDisplayName),
            FirstSeen = min(TimeGenerated),
            LastSeen = max(TimeGenerated),
            AvgTokenLifetime = avg(TokenLifetime)
            by UserPrincipalName, UniqueTokenIdentifier
        
        // Flag suspicious patterns
        | extend SuspiciousPatterns = dynamic([])
        | extend SuspiciousPatterns = iff(UniqueIPs > 3, array_concat(SuspiciousPatterns, dynamic(["MultipleIPs"])), SuspiciousPatterns)
        | extend SuspiciousPatterns = iff(UniqueLocations > 2, array_concat(SuspiciousPatterns, dynamic(["MultipleLocations"])), SuspiciousPatterns)
        | extend SuspiciousPatterns = iff(SigninCount > 50, array_concat(SuspiciousPatterns, dynamic(["ExcessiveUsage"])), SuspiciousPatterns)
        | extend SuspiciousPatterns = iff(AvgTokenLifetime > 480, array_concat(SuspiciousPatterns, dynamic(["LongLivedToken"])), SuspiciousPatterns)
        | extend SuspiciousPatterns = iff(array_length(Countries) > 1, array_concat(SuspiciousPatterns, dynamic(["CrossBorder"])), SuspiciousPatterns)
        
        // Calculate risk score
        | extend RiskScore = case(
            array_length(SuspiciousPatterns) >= 3, 90,
            array_length(SuspiciousPatterns) == 2, 70,
            array_length(SuspiciousPatterns) == 1, 40,
            10
        )
        
        // Filter for suspicious tokens only
        | where array_length(SuspiciousPatterns) > 0
        
        // Enrich with additional context
        | extend TimeSpan = LastSeen - FirstSeen
        | extend TokenAnalysis = pack(
            "TokenLifetimeMinutes", AvgTokenLifetime,
            "UsageSpanHours", datetime_diff('hour', LastSeen, FirstSeen),
            "UsageFrequency", SigninCount / max(1, datetime_diff('hour', LastSeen, FirstSeen)),
            "GeographicSpread", UniqueLocations,
            "NetworkSpread", UniqueIPs,
            "SuspiciousIndicators", SuspiciousPatterns
        )
        
        | order by RiskScore desc, SigninCount desc
        | project UserPrincipalName, UniqueTokenIdentifier, RiskScore, SigninCount, 
                  UniqueIPs, UniqueLocations, Countries, TokenAnalysis, FirstSeen, LastSeen
      EOT
      tags = [
        {
          name = "description"
          value = "Token manipulation and replay attack detection"
        },
        {
          name = "techniques"
          value = "T1550.001,T1552.001"
        },
        {
          name = "severity"
          value = "High"
        }
      ]
    }
  })
}

# Dynamics 365 Hunting Queries
resource "azapi_resource" "dynamics365_business_logic_hunt" {
  type      = "Microsoft.SecurityInsights/savedSearches@2023-02-01"
  name      = "${var.query_name_prefix}Dynamics365-BusinessLogicHunt"
  parent_id = var.sentinel_workspace_id

  body = jsonencode({
    properties = {
      displayName = "${var.query_name_prefix}Dynamics 365 - Business Logic Manipulation Hunt"
      description = "Hunt for business logic manipulation in Dynamics 365 including workflow tampering and unauthorized process modifications"
      category = "Hunting Queries"
      query = <<-EOT
        // Business Logic Manipulation Hunt - D365 Workflows and Processes
        let timeRange = 7d;
        let criticalEntities = dynamic([
            "workflow", "businessprocess", "businessrule", "plugin", 
            "customcontrol", "solution", "systemform", "savedquery"
        ]);
        
        // Analyze audit logs for D365 business logic changes
        // Note: This assumes D365 audit logs are ingested into CommonSecurityLog or custom table
        CommonSecurityLog
        | where TimeGenerated > ago(timeRange)
        | where DeviceVendor == "Microsoft" and DeviceProduct == "Dynamics365"
        | where Activity in ("Create", "Update", "Delete", "Import", "Export", "Publish")
        
        // Extract and classify entity types
        | extend EntityType = tolower(extract(@"entitytype:([^,\s]+)", 1, AdditionalExtensions))
        | extend EntityName = extract(@"entityname:([^,\s]+)", 1, AdditionalExtensions)
        | extend Operation = Activity
        | extend ModificationDetails = extract(@"details:([^,]+)", 1, AdditionalExtensions)
        
        // Focus on critical business logic entities
        | where EntityType has_any (criticalEntities)
        
        // Analyze modification patterns
        | summarize 
            ModificationCount = count(),
            UniqueEntities = dcount(EntityName),
            Operations = make_set(Operation),
            ModifiedEntities = make_set(EntityName),
            FirstModification = min(TimeGenerated),
            LastModification = max(TimeGenerated),
            SourceIPs = make_set(SourceIP),
            Details = make_set(ModificationDetails)
            by SourceUserName, EntityType, bin(TimeGenerated, 1h)
        
        // Identify suspicious patterns
        | extend SuspiciousIndicators = dynamic([])
        | extend SuspiciousIndicators = iff(ModificationCount > 10, 
                                          array_concat(SuspiciousIndicators, dynamic(["HighVolume"])), 
                                          SuspiciousIndicators)
        | extend SuspiciousIndicators = iff(UniqueEntities > 5, 
                                          array_concat(SuspiciousIndicators, dynamic(["MultipleEntities"])), 
                                          SuspiciousIndicators)
        | extend SuspiciousIndicators = iff(array_length(Operations) > 3, 
                                          array_concat(SuspiciousIndicators, dynamic(["MultipleOperations"])), 
                                          SuspiciousIndicators)
        | extend SuspiciousIndicators = iff(array_length(SourceIPs) > 1, 
                                          array_concat(SuspiciousIndicators, dynamic(["MultipleIPs"])), 
                                          SuspiciousIndicators)
        
        // Calculate threat score
        | extend ThreatScore = case(
            EntityType in ("workflow", "businessprocess") and ModificationCount > 5, 95,
            EntityType == "plugin" and ModificationCount > 3, 85,
            EntityType == "businessrule" and ModificationCount > 7, 80,
            array_length(SuspiciousIndicators) >= 2, 70,
            array_length(SuspiciousIndicators) == 1, 50,
            25
        )
        
        // Filter for potentially malicious activity
        | where ThreatScore > 50 or array_length(SuspiciousIndicators) > 0
        
        // Enrich with business impact assessment
        | extend BusinessImpact = case(
            EntityType in ("workflow", "businessprocess"), "Critical",
            EntityType in ("plugin", "businessrule"), "High",
            EntityType in ("systemform", "savedquery"), "Medium",
            "Low"
        )
        
        | extend HuntingFindings = pack(
            "ThreatScore", ThreatScore,
            "BusinessImpact", BusinessImpact,
            "SuspiciousIndicators", SuspiciousIndicators,
            "ModificationWindow", LastModification - FirstModification,
            "EntitiesAffected", UniqueEntities,
            "OperationTypes", Operations
        )
        
        | order by ThreatScore desc, ModificationCount desc
        | project TimeGenerated, SourceUserName, EntityType, ModificationCount, 
                  UniqueEntities, ThreatScore, BusinessImpact, HuntingFindings, SourceIPs
      EOT
      tags = [
        {
          name = "description"
          value = "Business logic manipulation detection in D365"
        },
        {
          name = "techniques"
          value = "T1562,T1070"
        },
        {
          name = "severity"
          value = "High"
        }
      ]
    }
  })
}

resource "azapi_resource" "dynamics365_data_pattern_hunt" {
  type      = "Microsoft.SecurityInsights/savedSearches@2023-02-01"
  name      = "${var.query_name_prefix}Dynamics365-DataPatternHunt"
  parent_id = var.sentinel_workspace_id

  body = jsonencode({
    properties = {
      displayName = "${var.query_name_prefix}Dynamics 365 - Unusual Data Access Pattern Hunt"
      description = "Hunt for unusual data access patterns in Dynamics 365 that might indicate data mining or reconnaissance activities"
      category = "Hunting Queries"
      query = <<-EOT
        // Data Access Pattern Hunt - D365 Reconnaissance Detection
        let timeRange = 7d;
        let baselineWindow = 30d;
        
        // Establish baseline user behavior
        let userBaseline = CommonSecurityLog
        | where TimeGenerated between (ago(baselineWindow) .. ago(timeRange))
        | where DeviceVendor == "Microsoft" and DeviceProduct == "Dynamics365"
        | where Activity in ("Read", "RetrieveMultiple", "Retrieve", "Query")
        | summarize 
            BaselineReads = count(),
            BaselineEntities = dcount(extract(@"entity:([^,\s]+)", 1, AdditionalExtensions)),
            BaselineRecords = sum(toint(coalesce(extract(@"records:(\d+)", 1, AdditionalExtensions), "1")))
            by SourceUserName
        | extend BaselineAvgReads = BaselineReads / 30.0,
                 BaselineAvgEntities = BaselineEntities / 30.0,
                 BaselineAvgRecords = BaselineRecords / 30.0;
        
        // Analyze recent activity
        let recentActivity = CommonSecurityLog
        | where TimeGenerated > ago(timeRange)
        | where DeviceVendor == "Microsoft" and DeviceProduct == "Dynamics365"
        | where Activity in ("Read", "RetrieveMultiple", "Retrieve", "Query")
        | extend EntityType = extract(@"entity:([^,\s]+)", 1, AdditionalExtensions)
        | extend RecordCount = toint(coalesce(extract(@"records:(\d+)", 1, AdditionalExtensions), "1"))
        | summarize 
            RecentReads = count(),
            RecentEntities = dcount(EntityType),
            RecentRecords = sum(RecordCount),
            UniqueEntities = make_set(EntityType),
            TimeSpan = max(TimeGenerated) - min(TimeGenerated),
            SourceIPs = make_set(SourceIP),
            FirstAccess = min(TimeGenerated),
            LastAccess = max(TimeGenerated)
            by SourceUserName;
        
        // Compare with baseline and identify anomalies
        recentActivity
        | join kind=leftouter (userBaseline) on SourceUserName
        | extend DaysInPeriod = datetime_diff('day', LastAccess, FirstAccess) + 1
        | extend DailyAvgReads = RecentReads / toreal(DaysInPeriod)
        | extend DailyAvgEntities = RecentEntities / toreal(DaysInPeriod)
        | extend DailyAvgRecords = RecentRecords / toreal(DaysInPeriod)
        
        // Calculate deviation from baseline
        | extend ReadDeviation = case(
            BaselineAvgReads > 0, (DailyAvgReads - BaselineAvgReads) / BaselineAvgReads * 100,
            DailyAvgReads > 0, 100,
            0
        )
        | extend EntityDeviation = case(
            BaselineAvgEntities > 0, (DailyAvgEntities - BaselineAvgEntities) / BaselineAvgEntities * 100,
            DailyAvgEntities > 0, 100,
            0
        )
        | extend RecordDeviation = case(
            BaselineAvgRecords > 0, (DailyAvgRecords - BaselineAvgRecords) / BaselineAvgRecords * 100,
            DailyAvgRecords > 0, 100,
            0
        )
        
        // Identify anomalous patterns
        | extend AnomalyFlags = dynamic([])
        | extend AnomalyFlags = iff(ReadDeviation > 200, array_concat(AnomalyFlags, dynamic(["ExcessiveReads"])), AnomalyFlags)
        | extend AnomalyFlags = iff(EntityDeviation > 300, array_concat(AnomalyFlags, dynamic(["EntitySpreading"])), AnomalyFlags)
        | extend AnomalyFlags = iff(RecordDeviation > 500, array_concat(AnomalyFlags, dynamic(["MassiveRetrieval"])), AnomalyFlags)
        | extend AnomalyFlags = iff(RecentEntities > 20, array_concat(AnomalyFlags, dynamic(["BroadReconnaissance"])), AnomalyFlags)
        | extend AnomalyFlags = iff(array_length(SourceIPs) > 2, array_concat(AnomalyFlags, dynamic(["MultipleIPs"])), AnomalyFlags)
        
        // Calculate anomaly score
        | extend AnomalyScore = case(
            array_length(AnomalyFlags) >= 3, 90,
            array_length(AnomalyFlags) == 2, 75,
            array_length(AnomalyFlags) == 1, 60,
            ReadDeviation > 100 or EntityDeviation > 150, 45,
            30
        )
        
        // Filter for significant anomalies
        | where AnomalyScore > 45 or array_length(AnomalyFlags) > 0
        
        // Enrich with context
        | extend PatternAnalysis = pack(
            "AnomalyScore", AnomalyScore,
            "ReadDeviationPercent", round(ReadDeviation, 2),
            "EntityDeviationPercent", round(EntityDeviation, 2),
            "RecordDeviationPercent", round(RecordDeviation, 2),
            "RecentActivity", pack(
                "TotalReads", RecentReads,
                "UniqueEntities", RecentEntities,
                "TotalRecords", RecentRecords,
                "ActiveDays", DaysInPeriod
            ),
            "BaselineComparison", pack(
                "BaselineAvgReads", round(BaselineAvgReads, 2),
                "BaselineAvgEntities", round(BaselineAvgEntities, 2),
                "BaselineAvgRecords", round(BaselineAvgRecords, 2)
            ),
            "AnomalyIndicators", AnomalyFlags
        )
        
        | order by AnomalyScore desc, RecentReads desc
        | project SourceUserName, AnomalyScore, RecentReads, RecentEntities, 
                  UniqueEntities, PatternAnalysis, SourceIPs, FirstAccess, LastAccess
      EOT
      tags = [
        {
          name = "description"
          value = "Unusual data access pattern detection in D365"
        },
        {
          name = "techniques"
          value = "T1083,T1087"
        },
        {
          name = "severity"
          value = "Medium"
        }
      ]
    }
  })
}

# Cross-Platform Integration Hunt
resource "azapi_resource" "cross_platform_correlation_hunt" {
  type      = "Microsoft.SecurityInsights/savedSearches@2023-02-01"
  name      = "${var.query_name_prefix}CrossPlatform-IntegrationHunt"
  parent_id = var.sentinel_workspace_id

  body = jsonencode({
    properties = {
      displayName = "${var.query_name_prefix}Cross-Platform - Entra ID & D365 Integration Attack Hunt"
      description = "Hunt for coordinated attacks across Entra ID and Dynamics 365 platforms, focusing on privilege escalation followed by data access"
      category = "Hunting Queries"
      query = <<-EOT
        // Cross-Platform Attack Hunt - Entra ID to D365 Attack Chain
        let timeRange = 24h;
        let correlationWindow = 4h;
        
        // Stage 1: Identify Entra ID privilege escalations
        let entraPrivEsc = AuditLogs
        | where TimeGenerated > ago(timeRange)
        | where OperationName in ("Add member to role", "Add eligible member to role")
        | where Result == "success"
        | extend RoleName = tostring(parse_json(tostring(TargetResources[0].modifiedProperties))[0].newValue)
        | where RoleName contains "Admin" or RoleName contains "Directory"
        | extend InitiatedBy = iff(isnotempty(InitiatedBy.user.userPrincipalName), 
                                  InitiatedBy.user.userPrincipalName, 
                                  InitiatedBy.app.displayName)
        | extend TargetUser = TargetResources[0].userPrincipalName
        | project EscalationTime = TimeGenerated, InitiatedBy, TargetUser, RoleName, EscalationId = CorrelationId;
        
        // Stage 2: Identify suspicious D365 activity
        let d365Activity = CommonSecurityLog
        | where TimeGenerated > ago(timeRange)
        | where DeviceVendor == "Microsoft" and DeviceProduct == "Dynamics365"
        | where Activity in ("Export", "BulkExport", "DataAccess", "Read", "RetrieveMultiple")
        | extend EntityType = extract(@"entity:([^,\s]+)", 1, AdditionalExtensions)
        | extend RecordCount = toint(coalesce(extract(@"records:(\d+)", 1, AdditionalExtensions), "1"))
        | summarize 
            D365Operations = count(),
            TotalRecords = sum(RecordCount),
            UniqueEntities = dcount(EntityType),
            D365Entities = make_set(EntityType),
            FirstD365Activity = min(TimeGenerated),
            LastD365Activity = max(TimeGenerated),
            D365SourceIPs = make_set(SourceIP)
            by SourceUserName, bin(TimeGenerated, 30m)
        | where D365Operations > 5 or TotalRecords > 1000;
        
        // Stage 3: Correlate Entra ID escalations with D365 activity
        entraPrivEsc
        | join kind=inner (d365Activity) on $left.TargetUser == $right.SourceUserName
        | where FirstD365Activity between (EscalationTime .. (EscalationTime + correlationWindow))
        
        // Calculate attack progression timeline
        | extend TimeBetweenActivities = FirstD365Activity - EscalationTime
        | extend AttackVelocity = case(
            TimeBetweenActivities <= 30m, "Immediate",
            TimeBetweenActivities <= 2h, "Fast",
            TimeBetweenActivities <= 4h, "Moderate",
            "Slow"
        )
        
        // Calculate threat score based on multiple factors
        | extend ThreatScore = case(
            AttackVelocity == "Immediate" and TotalRecords > 5000, 95,
            AttackVelocity == "Fast" and TotalRecords > 2000, 85,
            AttackVelocity in ("Immediate", "Fast") and UniqueEntities > 5, 80,
            TotalRecords > 10000, 75,
            UniqueEntities > 10, 70,
            AttackVelocity == "Moderate" and D365Operations > 20, 65,
            50
        )
        
        // Enrich with attack pattern analysis
        | extend AttackPatternAnalysis = pack(
            "ThreatScore", ThreatScore,
            "AttackVelocity", AttackVelocity,
            "PrivilegeEscalation", pack(
                "EscalationTime", EscalationTime,
                "InitiatedBy", InitiatedBy,
                "TargetUser", TargetUser,
                "RoleGranted", RoleName
            ),
            "DataAccessActivity", pack(
                "FirstActivity", FirstD365Activity,
                "LastActivity", LastD365Activity,
                "Duration", LastD365Activity - FirstD365Activity,
                "OperationCount", D365Operations,
                "RecordsAccessed", TotalRecords,
                "EntitiesAccessed", UniqueEntities,
                "EntityTypes", D365Entities
            ),
            "Timeline", pack(
                "EscalationToAccessDelay", TimeBetweenActivities,
                "TotalAttackDuration", LastD365Activity - EscalationTime,
                "AttackProgressionSpeed", AttackVelocity
            ),
            "NetworkIndicators", pack(
                "D365SourceIPs", D365SourceIPs,
                "UniqueIPCount", array_length(D365SourceIPs)
            )
        )
        
        // Add investigation recommendations
        | extend InvestigationRecommendations = case(
            ThreatScore >= 90, "IMMEDIATE: Critical attack pattern detected. Isolate user, review all accessed data, check for data exfiltration.",
            ThreatScore >= 80, "HIGH: Suspicious privilege escalation to data access pattern. Verify legitimacy and review data access logs.",
            ThreatScore >= 70, "MEDIUM: Potential coordinated attack. Review user activity and validate business justification.",
            "LOW: Monitor for continued suspicious activity patterns."
        )
        
        | order by ThreatScore desc, EscalationTime desc
        | project EscalationTime, TargetUser, InitiatedBy, RoleName, ThreatScore, 
                  AttackVelocity, D365Operations, TotalRecords, UniqueEntities, 
                  AttackPatternAnalysis, InvestigationRecommendations
      EOT
      tags = [
        {
          name = "description"
          value = "Cross-platform attack correlation between Entra ID and D365"
        },
        {
          name = "techniques"
          value = "T1078,T1098,T1083"
        },
        {
          name = "severity"
          value = "Critical"
        }
      ]
    }
  })
}