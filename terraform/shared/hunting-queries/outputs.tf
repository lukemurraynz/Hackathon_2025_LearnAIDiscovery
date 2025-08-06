output "hunting_queries_deployed" {
  description = "List of deployed hunting queries"
  value = {
    entra_id_queries = var.enable_entra_id_hunting ? [
      "EntraID-PrivilegeEscalationHunt",
      "EntraID-TokenManipulationHunt"
    ] : []
    dynamics365_queries = var.enable_dynamics365_hunting ? [
      "Dynamics365-BusinessLogicHunt",
      "Dynamics365-DataPatternHunt"  
    ] : []
    cross_platform_queries = var.enable_cross_platform_hunting ? [
      "CrossPlatform-IntegrationHunt"
    ] : []
  }
}

output "hunting_capabilities" {
  description = "Summary of hunting capabilities and features"
  value = {
    total_queries_available = (
      (var.enable_entra_id_hunting ? 2 : 0) +
      (var.enable_dynamics365_hunting ? 2 : 0) +
      (var.enable_cross_platform_hunting ? 1 : 0)
    )
    advanced_features = {
      behavioral_analytics = var.behavioral_analytics_enabled
      threat_intelligence_integration = var.threat_intelligence_indicators
      cross_platform_correlation = var.enable_cross_platform_hunting
      apac_geographic_focus = var.apac_countries_focus
    }
    time_ranges = {
      default_hunting_range_days = var.hunting_time_range_days
      baseline_period_days = var.baseline_period_days
      correlation_window_hours = var.correlation_window_hours
    }
    threat_score_threshold = var.threat_score_threshold
  }
}

output "hunting_data_sources" {
  description = "Data sources required for hunting queries"
  value = {
    primary_sources = [
      "AuditLogs",
      "SigninLogs", 
      "AzureActivity",
      "CommonSecurityLog",
      "SecurityIncident",
      "SecurityAlert"
    ]
    optional_sources = [
      "OfficeActivity",
      "ThreatIntelligenceIndicator",
      "SecurityEvent",
      "Heartbeat"
    ]
    watchlists_required = [
      var.suspicious_ip_watchlist,
      "HSO-ThreatIndicators",
      "CriticalAssets"
    ]
    privileged_roles_monitored = var.privileged_roles_list
    critical_entities_monitored = var.critical_d365_entities
  }
}

output "hunting_execution_guidance" {
  description = "Guidance for executing hunting queries effectively"
  value = {
    recommended_schedule = {
      daily_hunts = [
        "Cross-platform correlation hunt",
        "Token manipulation detection"
      ]
      weekly_hunts = [
        "Privilege escalation analysis",
        "Business logic manipulation review"
      ]
      monthly_hunts = [
        "Data access pattern analysis",
        "Baseline behavior review"
      ]
    }
    performance_considerations = [
      "Run complex queries during off-peak hours",
      "Use time-boxed queries to prevent resource exhaustion", 
      "Implement query result caching for repeated investigations",
      "Monitor query execution time and optimize as needed"
    ]
    investigation_workflow = [
      "1. Start with high-level correlation queries",
      "2. Drill down into specific timeframes and entities",
      "3. Cross-reference with threat intelligence",
      "4. Validate findings with additional data sources",
      "5. Document findings and update baselines"
    ]
  }
}

output "threat_hunting_metrics" {
  description = "Key metrics for measuring threat hunting effectiveness"
  value = {
    effectiveness_kpis = [
      "True positive rate from hunting activities",
      "Mean time to threat discovery",
      "Number of advanced threats detected proactively",
      "Coverage of MITRE ATT&CK techniques",
      "Hunter productivity metrics"
    ]
    baseline_establishment = {
      minimum_baseline_period = "${var.baseline_period_days} days"
      recommended_review_frequency = "Monthly"
      deviation_threshold_percentage = 200
    }
    automation_opportunities = [
      "Automated baseline calculation and updating",
      "Dynamic threshold adjustment based on trends",
      "Automated investigation workflow initiation",
      "Machine learning model integration for anomaly detection"
    ]
  }
}

output "apac_specific_features" {
  description = "APAC-specific hunting features and considerations"
  value = {
    geographic_focus = var.apac_countries_focus
    business_hours_awareness = "Configured for APAC business hours"
    data_residency_compliance = "Australia/APAC data residency maintained"
    regulatory_alignment = [
      "Australian Essential 8 framework alignment",
      "SOCI compliance monitoring",
      "ASD ISM control validation"
    ]
    timezone_considerations = [
      "Query scheduling optimized for APAC time zones",
      "Business hours filtering for normal activity baselines",
      "After-hours activity flagging for suspicious behavior"
    ]
  }
}