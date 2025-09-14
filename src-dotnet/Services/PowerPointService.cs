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

    public async Task<string> CreatePresentationAsync(List<AzureUpdate> updates, AudienceType audienceType, string title)
    {
        try
        {
            _logger.LogInformation("Creating PowerPoint presentation for {Count} updates, audience: {Audience}", 
                updates.Count, audienceType);

            // For now, generate rich text content that would be used in the presentation
            var content = await GeneratePresentationContentAsync(updates, audienceType, title);
            var fileName = GenerateFileName(title, audienceType);
            
            var sharePointUrl = await SaveToSharePointAsync(Encoding.UTF8.GetBytes(content), fileName, audienceType);
            
            _logger.LogInformation("Successfully created presentation: {FileName}", fileName);
            return sharePointUrl;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create PowerPoint presentation");
            throw;
        }
    }

    public async Task<byte[]> GeneratePresentationBytesAsync(List<AzureUpdate> updates, AudienceType audienceType, string title)
    {
        // For now, return text content as bytes
        // TODO: Implement actual PPTX generation using OpenXML
        var content = await GeneratePresentationContentAsync(updates, audienceType, title);
        return Encoding.UTF8.GetBytes(content);
    }

    public async Task<string> SaveToSharePointAsync(byte[] presentationData, string fileName, AudienceType audienceType)
    {
        try
        {
            var siteUrl = _configuration["SharePoint:SiteUrl"];
            var siteId = _configuration["SharePoint:SiteId"];
            var libraryId = _configuration["SharePoint:LibraryId"];

            if (string.IsNullOrEmpty(siteId) || string.IsNullOrEmpty(libraryId))
            {
                _logger.LogWarning("SharePoint configuration not provided, storing locally");
                var localPath = $"presentations/{audienceType}/{DateTime.UtcNow:yyyy/MM}";
                Directory.CreateDirectory(localPath);
                var filePath = Path.Combine(localPath, fileName);
                await File.WriteAllBytesAsync(filePath, presentationData);
                return $"file://{Path.GetFullPath(filePath)}";
            }

            // TODO: Implement actual SharePoint upload using Microsoft Graph
            // For now, return a mock SharePoint URL
            var mockSharePointUrl = $"{siteUrl}/sites/azureupdates/Presentations/{audienceType}/{DateTime.UtcNow:yyyy/MM}/{fileName}";
            _logger.LogInformation("Would upload presentation to SharePoint: {Url}", mockSharePointUrl);
            
            return mockSharePointUrl;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to save to SharePoint, using local storage");
            return $"local://presentations/{fileName}";
        }
    }

    private async Task<string> GeneratePresentationContentAsync(List<AzureUpdate> updates, AudienceType audienceType, string title)
    {
        var content = new StringBuilder();
        content.AppendLine($"# {title}");
        content.AppendLine($"**Audience:** {GetAudienceDisplayName(audienceType)}");
        content.AppendLine($"**Generated:** {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC");
        content.AppendLine($"**Updates Count:** {updates.Count}");
        content.AppendLine();

        // Generate content based on audience type
        switch (audienceType)
        {
            case AudienceType.Executive:
                await AppendExecutiveContentAsync(content, updates);
                break;
            case AudienceType.Technical:
                await AppendTechnicalContentAsync(content, updates);
                break;
            case AudienceType.CustomerFacing:
                await AppendCustomerContentAsync(content, updates);
                break;
            default:
                await AppendGeneralContentAsync(content, updates);
                break;
        }

        content.AppendLine();
        content.AppendLine("## Summary");
        var actionRequired = updates.Count(u => u.CustomerActionRequired);
        var breakingChanges = updates.Count(u => u.BreakingChanges);
        content.AppendLine($"- {updates.Count} updates reviewed");
        content.AppendLine($"- {actionRequired} require customer action");
        content.AppendLine($"- {breakingChanges} contain breaking changes");

        return content.ToString();
    }

    private async Task AppendExecutiveContentAsync(StringBuilder content, List<AzureUpdate> updates)
    {
        content.AppendLine("## Executive Summary");
        
        var highPriorityUpdates = updates.Where(u => u.Priority >= UpdatePriority.High).ToList();
        content.AppendLine($"- **High Priority Items:** {highPriorityUpdates.Count}");
        
        var categories = updates.GroupBy(u => u.Category).OrderByDescending(g => g.Count()).Take(3);
        content.AppendLine($"- **Top Categories:** {string.Join(", ", categories.Select(c => c.Key))}");
        
        content.AppendLine();
        content.AppendLine("## Business Impact");
        foreach (var update in highPriorityUpdates.Take(5))
        {
            var enriched = await _contentAnalysisService.AnalyzeContentAsync(update);
            content.AppendLine($"### {update.Title}");
            content.AppendLine(enriched.BusinessImpact);
            content.AppendLine();
        }
    }

    private async Task AppendTechnicalContentAsync(StringBuilder content, List<AzureUpdate> updates)
    {
        content.AppendLine("## Technical Updates");
        
        foreach (var update in updates.Take(10))
        {
            var enriched = await _contentAnalysisService.AnalyzeContentAsync(update);
            content.AppendLine($"### {update.Title}");
            content.AppendLine($"**Category:** {update.Category}");
            content.AppendLine($"**Priority:** {update.Priority}");
            content.AppendLine($"**Services:** {string.Join(", ", update.Services)}");
            content.AppendLine();
            content.AppendLine(enriched.TechnicalDetails);
            
            if (update.CustomerActionRequired)
            {
                content.AppendLine("**Action Required:** Yes");
                content.AppendLine($"**Timeline:** {enriched.ImplementationTimeline}");
            }
            content.AppendLine();
        }
    }

    private async Task AppendCustomerContentAsync(StringBuilder content, List<AzureUpdate> updates)
    {
        content.AppendLine("## Customer Impact Updates");
        
        var customerImpactUpdates = updates.Where(u => u.CustomerActionRequired || u.Priority >= UpdatePriority.Medium).ToList();
        
        foreach (var update in customerImpactUpdates.Take(8))
        {
            var enriched = await _contentAnalysisService.AnalyzeContentAsync(update);
            content.AppendLine($"### {update.Title}");
            content.AppendLine($"**What's New:** {enriched.ExecutiveSummary}");
            content.AppendLine($"**Benefits:** {enriched.BusinessImpact}");
            
            if (enriched.CustomerActionItems.Any())
            {
                content.AppendLine("**Next Steps:**");
                foreach (var action in enriched.CustomerActionItems.Take(3))
                {
                    content.AppendLine($"- {action}");
                }
            }
            content.AppendLine();
        }
    }

    private async Task AppendGeneralContentAsync(StringBuilder content, List<AzureUpdate> updates)
    {
        content.AppendLine("## Azure Updates Overview");
        
        var groupedUpdates = updates.GroupBy(u => u.Category);
        foreach (var group in groupedUpdates)
        {
            content.AppendLine($"### {group.Key}");
            foreach (var update in group.Take(3))
            {
                content.AppendLine($"- **{update.Title}**");
                if (!string.IsNullOrEmpty(update.Description))
                {
                    content.AppendLine($"  {update.Description.Substring(0, Math.Min(100, update.Description.Length))}...");
                }
            }
            content.AppendLine();
        }
    }

    private string GenerateFileName(string title, AudienceType audienceType)
    {
        var safeTitle = string.Join("_", title.Split(Path.GetInvalidFileNameChars()));
        return $"Azure_Updates_{audienceType}_{DateTime.UtcNow:yyyyMMdd_HHmmss}_{safeTitle}.pptx";
    }

    private string GetAudienceDisplayName(AudienceType audience)
    {
        return audience switch
        {
            AudienceType.Executive => "Executive",
            AudienceType.Technical => "Technical",
            AudienceType.CustomerFacing => "Customer",
            AudienceType.Internal => "Internal",
            AudienceType.Partner => "Partner",
            _ => "General"
        };
    }
}