using System.ComponentModel;
using System.Text.Json;
using Microsoft.SemanticKernel;
using Microsoft.Extensions.Logging;
using AzureUpdatesGenerator.Models;
using AzureUpdatesGenerator.Services;

namespace AzureUpdatesGenerator.Plugins;

public class PowerPointGenerationPlugin
{
    private readonly IPresentationService _presentationService;
    private readonly ILogger<PowerPointGenerationPlugin> _logger;

    public PowerPointGenerationPlugin(IPresentationService presentationService, ILogger<PowerPointGenerationPlugin> logger)
    {
        _presentationService = presentationService;
        _logger = logger;
    }

    [KernelFunction("create_executive_presentation")]
    [Description("Creates a PowerPoint presentation optimized for executive audiences")]
    public async Task<string> CreateExecutivePresentationAsync(
        [Description("JSON array of enriched content to include in presentation")] string enrichedContentJson,
        [Description("Presentation title")] string title = "Azure Updates Executive Summary",
        [Description("Maximum number of slides")] int maxSlides = 10)
    {
        try
        {
            _logger.LogInformation("Creating executive presentation with title: {Title}", title);

            var enrichedContent = JsonSerializer.Deserialize<List<EnrichedContent>>(enrichedContentJson);
            if (enrichedContent == null || !enrichedContent.Any())
            {
                throw new ArgumentException("No enriched content provided");
            }

            var presentationMetadata = await _presentationService.CreatePresentationAsync(
                enrichedContent,
                AudienceType.Executive,
                title,
                maxSlides);

            var result = new
            {
                presentation_id = presentationMetadata.PresentationId,
                title = presentationMetadata.Title,
                slide_count = presentationMetadata.SlideCount,
                sharepoint_url = presentationMetadata.SharePointUrl,
                download_url = presentationMetadata.DownloadUrl,
                audience_type = "Executive",
                created_date = presentationMetadata.CreatedDate,
                access_instructions = "Presentation has been uploaded to SharePoint and is ready for download or sharing."
            };

            _logger.LogInformation("Successfully created executive presentation: {PresentationId}", presentationMetadata.PresentationId);
            return JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create executive presentation");
            return JsonSerializer.Serialize(new { error = ex.Message });
        }
    }

    [KernelFunction("create_technical_presentation")]
    [Description("Creates a PowerPoint presentation optimized for technical audiences")]
    public async Task<string> CreateTechnicalPresentationAsync(
        [Description("JSON array of enriched content to include in presentation")] string enrichedContentJson,
        [Description("Presentation title")] string title = "Azure Updates Technical Deep Dive",
        [Description("Maximum number of slides")] int maxSlides = 20)
    {
        try
        {
            _logger.LogInformation("Creating technical presentation with title: {Title}", title);

            var enrichedContent = JsonSerializer.Deserialize<List<EnrichedContent>>(enrichedContentJson);
            if (enrichedContent == null || !enrichedContent.Any())
            {
                throw new ArgumentException("No enriched content provided");
            }

            var presentationMetadata = await _presentationService.CreatePresentationAsync(
                enrichedContent,
                AudienceType.Technical,
                title,
                maxSlides);

            var result = new
            {
                presentation_id = presentationMetadata.PresentationId,
                title = presentationMetadata.Title,
                slide_count = presentationMetadata.SlideCount,
                sharepoint_url = presentationMetadata.SharePointUrl,
                download_url = presentationMetadata.DownloadUrl,
                audience_type = "Technical",
                created_date = presentationMetadata.CreatedDate,
                technical_depth = "Deep dive with implementation details",
                access_instructions = "Presentation includes technical diagrams and detailed implementation guidance."
            };

            _logger.LogInformation("Successfully created technical presentation: {PresentationId}", presentationMetadata.PresentationId);
            return JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create technical presentation");
            return JsonSerializer.Serialize(new { error = ex.Message });
        }
    }

    [KernelFunction("create_customer_presentation")]
    [Description("Creates a PowerPoint presentation optimized for customer-facing communications")]
    public async Task<string> CreateCustomerPresentationAsync(
        [Description("JSON array of enriched content to include in presentation")] string enrichedContentJson,
        [Description("Presentation title")] string title = "Azure Platform Updates",
        [Description("Customer name or organization")] string customerName = "",
        [Description("Maximum number of slides")] int maxSlides = 15)
    {
        try
        {
            var fullTitle = string.IsNullOrEmpty(customerName) 
                ? title 
                : $"{title} - {customerName}";

            _logger.LogInformation("Creating customer presentation with title: {Title}", fullTitle);

            var enrichedContent = JsonSerializer.Deserialize<List<EnrichedContent>>(enrichedContentJson);
            if (enrichedContent == null || !enrichedContent.Any())
            {
                throw new ArgumentException("No enriched content provided");
            }

            var presentationMetadata = await _presentationService.CreatePresentationAsync(
                enrichedContent,
                AudienceType.CustomerFacing,
                fullTitle,
                maxSlides);

            var result = new
            {
                presentation_id = presentationMetadata.PresentationId,
                title = presentationMetadata.Title,
                slide_count = presentationMetadata.SlideCount,
                sharepoint_url = presentationMetadata.SharePointUrl,
                download_url = presentationMetadata.DownloadUrl,
                audience_type = "Customer-Facing",
                customer_name = customerName,
                created_date = presentationMetadata.CreatedDate,
                customization_level = "Branded for external communications",
                access_instructions = "Presentation is ready for customer delivery with Microsoft branding."
            };

            _logger.LogInformation("Successfully created customer presentation: {PresentationId}", presentationMetadata.PresentationId);
            return JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create customer presentation");
            return JsonSerializer.Serialize(new { error = ex.Message });
        }
    }

    [KernelFunction("generate_presentation_outline")]
    [Description("Generates a structured outline for a PowerPoint presentation based on content")]
    public async Task<string> GeneratePresentationOutlineAsync(
        [Description("JSON array of enriched content to outline")] string enrichedContentJson,
        [Description("Target audience type")] string audienceType = "Executive",
        [Description("Maximum number of slides")] int maxSlides = 10)
    {
        try
        {
            var enrichedContent = JsonSerializer.Deserialize<List<EnrichedContent>>(enrichedContentJson);
            if (enrichedContent == null || !enrichedContent.Any())
            {
                throw new ArgumentException("No enriched content provided");
            }

            var outline = audienceType.ToLowerInvariant() switch
            {
                "executive" => GenerateExecutiveOutline(enrichedContent, maxSlides),
                "technical" => GenerateTechnicalOutline(enrichedContent, maxSlides),
                "customer" or "customerfacing" => GenerateCustomerOutline(enrichedContent, maxSlides),
                _ => GenerateGenericOutline(enrichedContent, maxSlides)
            };

            var result = new
            {
                outline = outline,
                total_slides = outline.Count,
                audience_type = audienceType,
                estimated_duration_minutes = outline.Count * 2, // 2 minutes per slide estimate
                content_updates_count = enrichedContent.Count
            };

            return JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate presentation outline");
            return JsonSerializer.Serialize(new { error = ex.Message });
        }
    }

    [KernelFunction("list_available_templates")]
    [Description("Lists available PowerPoint templates for different audience types")]
    public async Task<string> ListAvailableTemplatesAsync()
    {
        try
        {
            var templates = new
            {
                executive_templates = new[]
                {
                    new { name = "Microsoft Executive", description = "Clean, professional design for C-level presentations", slide_layouts = 8 },
                    new { name = "Business Impact", description = "Focus on ROI and business outcomes", slide_layouts = 6 },
                    new { name = "Strategic Overview", description = "High-level strategic communication", slide_layouts = 5 }
                },
                technical_templates = new[]
                {
                    new { name = "Technical Deep Dive", description = "Detailed technical content with code samples", slide_layouts = 12 },
                    new { name = "Architecture Review", description = "Focus on system architecture and design", slide_layouts = 10 },
                    new { name = "DevOps Workflow", description = "Process and workflow focused", slide_layouts = 8 }
                },
                customer_templates = new[]
                {
                    new { name = "Microsoft Professional", description = "Branded template for customer communications", slide_layouts = 10 },
                    new { name = "Solution Overview", description = "Solution-focused customer presentations", slide_layouts = 8 },
                    new { name = "Service Update", description = "Service update communications", slide_layouts = 6 }
                },
                features = new[]
                {
                    "Microsoft branding and color schemes",
                    "Responsive design for different screen sizes",
                    "Accessibility compliance",
                    "Customizable layouts",
                    "Animation and transition effects",
                    "Charts and diagram templates"
                }
            };

            return JsonSerializer.Serialize(templates, new JsonSerializerOptions { WriteIndented = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to list available templates");
            return JsonSerializer.Serialize(new { error = ex.Message });
        }
    }

    private List<object> GenerateExecutiveOutline(List<EnrichedContent> content, int maxSlides)
    {
        var outline = new List<object>
        {
            new { slide_number = 1, title = "Executive Summary", content_type = "Overview", description = "High-level summary of Azure updates and business impact" },
            new { slide_number = 2, title = "Key Highlights", content_type = "Bullet Points", description = "Most important updates and their business value" }
        };

        var contentSlides = content.Take(maxSlides - 4).Select((item, index) => new
        {
            slide_number = index + 3,
            title = $"Update: {item.UpdateId}",
            content_type = "Business Impact",
            description = item.BusinessImpact.Length > 100 ? item.BusinessImpact.Substring(0, 100) + "..." : item.BusinessImpact
        }).ToList();

        outline.AddRange(contentSlides);
        outline.Add(new { slide_number = outline.Count + 1, title = "Recommended Actions", content_type = "Action Items", description = "Next steps and recommendations for leadership" });
        outline.Add(new { slide_number = outline.Count + 2, title = "Questions & Discussion", content_type = "Interactive", description = "Q&A and discussion session" });

        return outline.Cast<object>().ToList();
    }

    private List<object> GenerateTechnicalOutline(List<EnrichedContent> content, int maxSlides)
    {
        var outline = new List<object>
        {
            new { slide_number = 1, title = "Technical Overview", content_type = "Overview", description = "Technical summary of Azure platform updates" },
            new { slide_number = 2, title = "Architecture Impact", content_type = "Diagrams", description = "How updates affect current architecture" }
        };

        var contentSlides = content.Take(maxSlides - 5).Select((item, index) => new
        {
            slide_number = index + 3,
            title = $"Technical Analysis: {item.UpdateId}",
            content_type = "Technical Details",
            description = item.TechnicalDetails.Length > 100 ? item.TechnicalDetails.Substring(0, 100) + "..." : item.TechnicalDetails
        }).ToList();

        outline.AddRange(contentSlides);
        outline.Add(new { slide_number = outline.Count + 1, title = "Implementation Plan", content_type = "Timeline", description = "Recommended implementation timeline and approach" });
        outline.Add(new { slide_number = outline.Count + 2, title = "Risk Assessment", content_type = "Risk Matrix", description = "Technical risks and mitigation strategies" });
        outline.Add(new { slide_number = outline.Count + 3, title = "Next Steps", content_type = "Action Items", description = "Technical action items and owners" });

        return outline.Cast<object>().ToList();
    }

    private List<object> GenerateCustomerOutline(List<EnrichedContent> content, int maxSlides)
    {
        var outline = new List<object>
        {
            new { slide_number = 1, title = "Azure Platform Updates", content_type = "Cover", description = "Welcome and introduction to Azure updates" },
            new { slide_number = 2, title = "What's New", content_type = "Feature Highlights", description = "Latest features and improvements" }
        };

        var contentSlides = content.Take(maxSlides - 4).Select((item, index) => new
        {
            slide_number = index + 3,
            title = $"Feature Spotlight: {item.UpdateId}",
            content_type = "Feature Benefits",
            description = $"Benefits and value proposition of this update"
        }).ToList();

        outline.AddRange(contentSlides);
        outline.Add(new { slide_number = outline.Count + 1, title = "Getting Started", content_type = "How To", description = "How to access and use new features" });
        outline.Add(new { slide_number = outline.Count + 2, title = "Support & Resources", content_type = "Resources", description = "Documentation, support, and additional resources" });

        return outline.Cast<object>().ToList();
    }

    private List<object> GenerateGenericOutline(List<EnrichedContent> content, int maxSlides)
    {
        var outline = new List<object>
        {
            new { slide_number = 1, title = "Azure Updates Overview", content_type = "Introduction", description = "Introduction to recent Azure platform updates" }
        };

        var contentSlides = content.Take(maxSlides - 2).Select((item, index) => new
        {
            slide_number = index + 2,
            title = $"Update: {item.UpdateId}",
            content_type = "Update Details",
            description = item.ExecutiveSummary.Length > 100 ? item.ExecutiveSummary.Substring(0, 100) + "..." : item.ExecutiveSummary
        }).ToList();

        outline.AddRange(contentSlides);
        outline.Add(new { slide_number = outline.Count + 1, title = "Summary", content_type = "Conclusion", description = "Summary and key takeaways" });

        return outline.Cast<object>().ToList();
    }
}