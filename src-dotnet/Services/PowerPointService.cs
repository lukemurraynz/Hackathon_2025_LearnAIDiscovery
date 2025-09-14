using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using AzureUpdatesGenerator.Models;
using System.Text;

namespace AzureUpdatesGenerator.Services;

public class PowerPointService : IPowerPointService
{
    private readonly ILogger<PowerPointService> _logger;
    private readonly IConfiguration _configuration;
    private readonly IContentAnalysisService _contentAnalysisService;

    public PowerPointService(
        ILogger<PowerPointService> logger,
        IConfiguration configuration,
        IContentAnalysisService contentAnalysisService)
    {
        _logger = logger;
        _configuration = configuration;
        _contentAnalysisService = contentAnalysisService;
    }

    public async Task<string> CreatePresentationAsync(List<AzureUpdate> updates, string title)
    {
        try
        {
            _logger.LogInformation("Creating PowerPoint presentation for {Count} updates", updates.Count);

            // Generate comprehensive presentation with multiple audience sections
            var content = await GenerateComprehensivePresentationContentAsync(updates, title);
            var fileName = GenerateFileName(title);
            
            var sharePointUrl = await SaveToSharePointAsync(Encoding.UTF8.GetBytes(content), fileName);
            
            _logger.LogInformation("Successfully created presentation: {FileName}", fileName);
            return sharePointUrl;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create PowerPoint presentation");
            throw;
        }
    }

    public async Task<byte[]> GeneratePresentationBytesAsync(List<AzureUpdate> updates, string title)
    {
        // For now, return text content as bytes
        // TODO: Implement actual PPTX generation using OpenXML
        var content = await GenerateComprehensivePresentationContentAsync(updates, title);
        return Encoding.UTF8.GetBytes(content);
    }

    public async Task<string> SaveToSharePointAsync(byte[] presentationData, string fileName)
    {
        try
        {
            var siteUrl = _configuration["SharePoint:SiteUrl"];
            var siteId = _configuration["SharePoint:SiteId"];
            var libraryId = _configuration["SharePoint:LibraryId"];

            if (string.IsNullOrEmpty(siteId) || string.IsNullOrEmpty(libraryId))
            {
                _logger.LogWarning("SharePoint configuration not provided, storing locally");
                var localPath = $"presentations/{DateTime.UtcNow:yyyy/MM}";
                Directory.CreateDirectory(localPath);
                var filePath = Path.Combine(localPath, fileName);
                await File.WriteAllBytesAsync(filePath, presentationData);
                return $"file://{Path.GetFullPath(filePath)}";
            }

            // TODO: Implement actual SharePoint upload using Microsoft Graph
            // For now, return a mock SharePoint URL
            var mockSharePointUrl = $"{siteUrl}/sites/azureupdates/Presentations/{DateTime.UtcNow:yyyy/MM}/{fileName}";
            _logger.LogInformation("Would upload presentation to SharePoint: {Url}", mockSharePointUrl);
            
            return mockSharePointUrl;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to save to SharePoint, using local storage");
            return $"local://presentations/{fileName}";
        }
    }

    private async Task<string> GenerateComprehensivePresentationContentAsync(List<AzureUpdate> updates, string title)
    {
        var content = new StringBuilder();
        content.AppendLine($"# {title}");
        content.AppendLine($"**Generated:** {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC");
        content.AppendLine($"**Updates Count:** {updates.Count}");
        content.AppendLine();

        // Section 1: Executive Summary (High-level overview for executives)
        await AppendExecutiveSectionAsync(content, updates);

        // Section 2: Event Information (General information about the updates)
        await AppendEventInformationSectionAsync(content, updates);

        // Section 3: Technical Information (Detailed technical content)
        await AppendTechnicalSectionAsync(content, updates);

        // Final Summary
        content.AppendLine();
        content.AppendLine("## Summary");
        var actionRequired = updates.Count(u => u.CustomerActionRequired);
        var breakingChanges = updates.Count(u => u.BreakingChanges);
        var highPriority = updates.Count(u => u.Priority >= UpdatePriority.High);
        content.AppendLine($"- {updates.Count} updates reviewed");
        content.AppendLine($"- {highPriority} high priority updates");
        content.AppendLine($"- {actionRequired} require customer action");
        content.AppendLine($"- {breakingChanges} contain breaking changes");

        return content.ToString();
    }

    private async Task AppendExecutiveSectionAsync(StringBuilder content, List<AzureUpdate> updates)
    {
        content.AppendLine("# Executive Summary");
        content.AppendLine("*This section provides a high-level overview for executive stakeholders*");
        content.AppendLine();
        
        var highPriorityUpdates = updates.Where(u => u.Priority >= UpdatePriority.High).ToList();
        var criticalUpdates = updates.Where(u => u.Priority == UpdatePriority.Critical).ToList();
        var actionRequiredUpdates = updates.Where(u => u.CustomerActionRequired).ToList();
        
        content.AppendLine("## Key Highlights");
        content.AppendLine($"- **Total Updates:** {updates.Count}");
        content.AppendLine($"- **Critical Updates:** {criticalUpdates.Count}");
        content.AppendLine($"- **High Priority Updates:** {highPriorityUpdates.Count}");
        content.AppendLine($"- **Action Required:** {actionRequiredUpdates.Count}");
        content.AppendLine();

        // Top categories by impact
        var categories = updates.GroupBy(u => u.Category).OrderByDescending(g => g.Count()).Take(3);
        content.AppendLine("## Top Impact Areas");
        foreach (var category in categories)
        {
            content.AppendLine($"- **{category.Key}:** {category.Count()} updates");
        }
        content.AppendLine();

        // Business impact analysis for critical/high priority items
        if (highPriorityUpdates.Any())
        {
            content.AppendLine("## Business Impact Analysis");
            foreach (var update in highPriorityUpdates.Take(3))
            {
                var enriched = await _contentAnalysisService.AnalyzeContentAsync(update);
                content.AppendLine($"### {update.Title}");
                content.AppendLine($"**Priority:** {update.Priority}");
                content.AppendLine($"**Business Impact:** {enriched.BusinessImpact}");
                if (update.CustomerActionRequired)
                {
                    content.AppendLine($"**Action Timeline:** {enriched.ImplementationTimeline}");
                }
                content.AppendLine();
            }
        }
    }

    private async Task AppendEventInformationSectionAsync(StringBuilder content, List<AzureUpdate> updates)
    {
        content.AppendLine("# Event Information");
        content.AppendLine("*This section provides detailed information about each update*");
        content.AppendLine();

        // Group updates by category for better organization
        var groupedUpdates = updates.GroupBy(u => u.Category).OrderByDescending(g => g.Max(u => u.Priority));

        foreach (var group in groupedUpdates)
        {
            content.AppendLine($"## {group.Key} Updates");
            
            foreach (var update in group.OrderByDescending(u => u.Priority).Take(5))
            {
                var enriched = await _contentAnalysisService.AnalyzeContentAsync(update);
                
                content.AppendLine($"### {update.Title}");
                content.AppendLine($"**Published:** {update.PublicationDate:yyyy-MM-dd}");
                content.AppendLine($"**Priority:** {update.Priority}");
                
                if (update.Services.Any())
                {
                    content.AppendLine($"**Affected Services:** {string.Join(", ", update.Services.Take(3))}");
                }
                
                content.AppendLine();
                content.AppendLine($"**Overview:** {enriched.ExecutiveSummary}");
                
                if (update.CustomerActionRequired)
                {
                    content.AppendLine();
                    content.AppendLine("**⚠️ Customer Action Required**");
                    if (enriched.CustomerActionItems.Any())
                    {
                        foreach (var action in enriched.CustomerActionItems.Take(2))
                        {
                            content.AppendLine($"- {action}");
                        }
                    }
                }

                if (update.BreakingChanges)
                {
                    content.AppendLine();
                    content.AppendLine("**🚨 Breaking Changes Included**");
                }
                
                content.AppendLine();
                content.AppendLine($"**More Information:** [{update.Link}]({update.Link})");
                content.AppendLine();
            }
        }
    }

    private async Task AppendTechnicalSectionAsync(StringBuilder content, List<AzureUpdate> updates)
    {
        content.AppendLine("# Technical Information");
        content.AppendLine("*This section provides detailed technical information for implementation teams*");
        content.AppendLine();

        // Focus on updates that require action or have technical implications
        var technicalUpdates = updates.Where(u => 
            u.CustomerActionRequired || 
            u.BreakingChanges || 
            u.Priority >= UpdatePriority.Medium).ToList();

        if (!technicalUpdates.Any())
        {
            content.AppendLine("No technical action items identified for these updates.");
            return;
        }

        content.AppendLine("## Implementation Details");
        
        foreach (var update in technicalUpdates.Take(8))
        {
            var enriched = await _contentAnalysisService.AnalyzeContentAsync(update);
            
            content.AppendLine($"### {update.Title}");
            content.AppendLine($"**Category:** {update.Category}");
            content.AppendLine($"**Priority:** {update.Priority}");
            
            if (update.Services.Any())
            {
                content.AppendLine($"**Affected Services:** {string.Join(", ", update.Services)}");
            }
            
            if (update.Regions.Any())
            {
                content.AppendLine($"**Affected Regions:** {string.Join(", ", update.Regions)}");
            }
            
            content.AppendLine();
            content.AppendLine("**Technical Details:**");
            content.AppendLine(enriched.TechnicalDetails);
            
            if (update.CustomerActionRequired)
            {
                content.AppendLine();
                content.AppendLine("**Required Actions:**");
                if (enriched.CustomerActionItems.Any())
                {
                    foreach (var action in enriched.CustomerActionItems)
                    {
                        content.AppendLine($"- {action}");
                    }
                }
                content.AppendLine($"**Implementation Timeline:** {enriched.ImplementationTimeline}");
            }

            if (!string.IsNullOrEmpty(enriched.RiskAssessment))
            {
                content.AppendLine();
                content.AppendLine($"**Risk Assessment:** {enriched.RiskAssessment}");
            }

            content.AppendLine();
            content.AppendLine($"**Reference:** [{update.Link}]({update.Link})");
            content.AppendLine();
        }

        // Add FAQ section if available
        var allFaqs = new List<FaqItem>();
        foreach (var update in technicalUpdates.Take(3))
        {
            var enriched = await _contentAnalysisService.AnalyzeContentAsync(update);
            allFaqs.AddRange(enriched.FrequentlyAskedQuestions.Take(2));
        }

        if (allFaqs.Any())
        {
            content.AppendLine("## Frequently Asked Questions");
            foreach (var faq in allFaqs.Take(5))
            {
                content.AppendLine($"**Q: {faq.Question}**");
                content.AppendLine($"A: {faq.Answer}");
                content.AppendLine();
            }
        }
    }

    private string GenerateFileName(string title)
    {
        var safeTitle = string.Join("_", title.Split(Path.GetInvalidFileNameChars()));
        return $"Azure_Updates_{DateTime.UtcNow:yyyyMMdd_HHmmss}_{safeTitle}.pptx";
    }
}