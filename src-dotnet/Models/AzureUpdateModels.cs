using System.Text.Json.Serialization;

namespace AzureUpdatesGenerator.Models;

public class AzureUpdate
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    [JsonPropertyName("link")]
    public string Link { get; set; } = string.Empty;

    [JsonPropertyName("publication_date")]
    public DateTime PublicationDate { get; set; }

    [JsonPropertyName("category")]
    public UpdateCategory Category { get; set; }

    [JsonPropertyName("priority")]
    public UpdatePriority Priority { get; set; }

    [JsonPropertyName("services")]
    public List<string> Services { get; set; } = new();

    [JsonPropertyName("regions")]
    public List<string> Regions { get; set; } = new();

    [JsonPropertyName("customer_action_required")]
    public bool CustomerActionRequired { get; set; }

    [JsonPropertyName("breaking_changes")]
    public bool BreakingChanges { get; set; }

    [JsonPropertyName("raw_content")]
    public string RawContent { get; set; } = string.Empty;

    [JsonPropertyName("source")]
    public string Source { get; set; } = string.Empty;

    [JsonPropertyName("source_category")]
    public string SourceCategory { get; set; } = string.Empty;

    [JsonPropertyName("tags")]
    public List<string> Tags { get; set; } = new();
}

public enum UpdateCategory
{
    Unknown,
    GeneralAvailability,
    Preview,
    Retirement,
    BreakingChange,
    Security,
    Maintenance,
    Feature,
    Pricing
}

public enum UpdatePriority
{
    Low,
    Medium,
    High,
    Critical
}

public class EnrichedContent
{
    [JsonPropertyName("update_id")]
    public string UpdateId { get; set; } = string.Empty;

    [JsonPropertyName("executive_summary")]
    public string ExecutiveSummary { get; set; } = string.Empty;

    [JsonPropertyName("technical_details")]
    public string TechnicalDetails { get; set; } = string.Empty;

    [JsonPropertyName("business_impact")]
    public string BusinessImpact { get; set; } = string.Empty;

    [JsonPropertyName("customer_action_items")]
    public List<string> CustomerActionItems { get; set; } = new();

    [JsonPropertyName("implementation_timeline")]
    public string ImplementationTimeline { get; set; } = string.Empty;

    [JsonPropertyName("risk_assessment")]
    public string RiskAssessment { get; set; } = string.Empty;

    [JsonPropertyName("frequently_asked_questions")]
    public List<FaqItem> FrequentlyAskedQuestions { get; set; } = new();

    [JsonPropertyName("related_services")]
    public List<string> RelatedServices { get; set; } = new();

    [JsonPropertyName("content_quality_score")]
    public double ContentQualityScore { get; set; }

    [JsonPropertyName("enrichment_timestamp")]
    public DateTime EnrichmentTimestamp { get; set; } = DateTime.UtcNow;
}

public class FaqItem
{
    [JsonPropertyName("question")]
    public string Question { get; set; } = string.Empty;

    [JsonPropertyName("answer")]
    public string Answer { get; set; } = string.Empty;
}

public class PresentationMetadata
{
    [JsonPropertyName("presentation_id")]
    public string PresentationId { get; set; } = string.Empty;

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    [JsonPropertyName("created_date")]
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    [JsonPropertyName("slide_count")]
    public int SlideCount { get; set; }

    [JsonPropertyName("template_used")]
    public string TemplateUsed { get; set; } = string.Empty;

    [JsonPropertyName("audience_type")]
    public AudienceType AudienceType { get; set; }

    [JsonPropertyName("update_ids")]
    public List<string> UpdateIds { get; set; } = new();

    [JsonPropertyName("sharepoint_url")]
    public string SharePointUrl { get; set; } = string.Empty;

    [JsonPropertyName("download_url")]
    public string DownloadUrl { get; set; } = string.Empty;

    [JsonPropertyName("created_by")]
    public string CreatedBy { get; set; } = "Azure Updates Generator";

    [JsonPropertyName("last_modified")]
    public DateTime LastModified { get; set; } = DateTime.UtcNow;

    [JsonPropertyName("access_permissions")]
    public List<string> AccessPermissions { get; set; } = new();
}

public enum AudienceType
{
    Executive,
    Technical,
    CustomerFacing,
    Internal,
    Partner
}

public class ProcessingResult
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("updates_processed")]
    public int UpdatesProcessed { get; set; }

    [JsonPropertyName("content_enriched")]
    public int ContentEnriched { get; set; }

    [JsonPropertyName("presentations_generated")]
    public int PresentationsGenerated { get; set; }

    [JsonPropertyName("execution_time")]
    public TimeSpan ExecutionTime { get; set; }

    [JsonPropertyName("error_message")]
    public string? ErrorMessage { get; set; }

    [JsonPropertyName("warnings")]
    public List<string> Warnings { get; set; } = new();

    [JsonPropertyName("generated_presentations")]
    public List<PresentationMetadata> GeneratedPresentations { get; set; } = new();

    [JsonPropertyName("timestamp")]
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}