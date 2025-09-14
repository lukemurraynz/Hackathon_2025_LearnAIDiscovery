# PowerPoint Presentation Storage Strategy

## Overview

The Azure Updates PowerPoint Generator creates actual PPTX files that are stored and made accessible through multiple channels. This document outlines where presentations are stored, how they're accessed, and the authentication mechanisms involved.

## Storage Architecture

### Primary Storage: SharePoint Online

**Location Structure:**
```
SharePoint Site: [Configured via SharePoint:SiteUrl]
├── Presentations/
│   ├── Executive/
│   │   ├── 2024/
│   │   │   ├── 01-January/
│   │   │   ├── 02-February/
│   │   │   └── ...
│   ├── Technical/
│   │   ├── 2024/
│   │   │   ├── 01-January/
│   │   │   └── ...
│   ├── CustomerFacing/
│   └── Internal/
│   └── Partner/
```

**Benefits:**
- **Enterprise Integration**: Native Microsoft 365 integration
- **Version Control**: SharePoint's built-in versioning
- **Collaboration**: Teams and Outlook integration
- **Security**: Azure AD-based access control
- **Compliance**: Meets enterprise data governance requirements

### Fallback Storage: Local File System

When SharePoint is not configured or unavailable, presentations are stored locally and referenced via API endpoints.

**Location:**
- Development: `./presentations/` folder
- Production: Function App temporary storage (for download only)

## Authentication: System Managed Identity

### Implementation Details

**Configured Authentication:**
- **Primary**: Function App System Managed Identity
- **Scope**: Microsoft Graph API with SharePoint permissions
- **Permissions Required**:
  - `Sites.ReadWrite.All` - Access SharePoint sites and document libraries
  - `Files.ReadWrite.All` - Create and manage files in SharePoint

**Setup Process:**
1. Function App automatically creates System Managed Identity during deployment
2. Managed Identity must be granted Microsoft Graph permissions post-deployment
3. No client secrets or service principals required

### Permission Grant Commands

After deploying the infrastructure, grant required permissions:

```bash
# Get the Function App's Managed Identity Object ID
MANAGED_IDENTITY_ID=$(az functionapp show --name <function-app-name> --resource-group <resource-group> --query identity.principalId -o tsv)

# Grant Microsoft Graph permissions using Azure CLI
az rest --method POST --uri "https://graph.microsoft.com/v1.0/servicePrincipals/$MANAGED_IDENTITY_ID/appRoleAssignments" \
  --body '{
    "principalId": "'$MANAGED_IDENTITY_ID'",
    "resourceId": "graph-service-principal-id",
    "appRoleId": "sites-readwrite-all-app-role-id"
  }'
```

Or using Microsoft Graph PowerShell:
```powershell
Connect-MgGraph -Scopes Application.ReadWrite.All

# Get the managed identity service principal
$managedIdentitySP = Get-MgServicePrincipal -Filter "displayName eq 'your-function-app-name'"

# Get Microsoft Graph service principal
$graphSP = Get-MgServicePrincipal -Filter "appId eq '00000003-0000-0000-c000-000000000000'"

# Grant Sites.ReadWrite.All permission
$sitesPermission = $graphSP.AppRoles | Where-Object {$_.Value -eq "Sites.ReadWrite.All"}
New-MgServicePrincipalAppRoleAssignment -ServicePrincipalId $managedIdentitySP.Id -PrincipalId $managedIdentitySP.Id -AppRoleId $sitesPermission.Id -ResourceId $graphSP.Id

# Grant Files.ReadWrite.All permission  
$filesPermission = $graphSP.AppRoles | Where-Object {$_.Value -eq "Files.ReadWrite.All"}
New-MgServicePrincipalAppRoleAssignment -ServicePrincipalId $managedIdentitySP.Id -PrincipalId $managedIdentitySP.Id -AppRoleId $filesPermission.Id -ResourceId $graphSP.Id
```

## Presentation Access Methods

### 1. Direct SharePoint Access

**URL Format:**
`https://company.sharepoint.com/sites/azureupdates/Presentations/Executive/2024/01/Azure_Updates_Executive_20240115_143022.pptx`

**Features:**
- Native SharePoint permissions apply
- Version history available
- Collaborative editing supported
- Mobile app access via SharePoint mobile

### 2. API Download Endpoints

**Direct Download:**
```http
GET /api/DownloadPresentation?audienceType=Executive&maxUpdates=10&daysLookback=7&title=Weekly%20Update
Authorization: function-key
Content-Type: application/vnd.openxmlformats-officedocument.presentationml.presentation
```

**Response:**
- Binary PPTX file stream
- Appropriate filename in Content-Disposition header
- Generated on-demand from latest Azure updates

### 3. Presentation Metadata API

**List Presentations:**
```http
GET /api/GeneratePresentations
Authorization: function-key
Content-Type: application/json
```

**Response includes SharePoint URLs:**
```json
{
  "success": true,
  "presentations": [
    {
      "presentation_id": "uuid",
      "title": "Azure Updates - Executive Summary",
      "audience_type": "Executive",
      "sharepoint_url": "https://company.sharepoint.com/sites/azureupdates/...",
      "download_url": "https://function-app.azurewebsites.net/api/DownloadPresentation?...",
      "created_date": "2024-01-15T14:30:22Z",
      "slide_count": 8
    }
  ]
}
```

## File Naming Convention

**Pattern:**
`Azure_Updates_{AudienceType}_{YYYYMMDD_HHMMSS}_{SafeTitle}.pptx`

**Examples:**
- `Azure_Updates_Executive_20240115_143022_Weekly_Summary.pptx`
- `Azure_Updates_Technical_20240115_143025_Detailed_Analysis.pptx`
- `Azure_Updates_CustomerFacing_20240115_143028_Customer_Impact.pptx`

## Security and Permissions

### SharePoint Access Control

**Audience-Based Permissions:**
- **Executive**: Senior leadership group access
- **Technical**: IT and engineering teams
- **CustomerFacing**: Sales and customer success teams
- **Internal**: All employees
- **Partner**: External partner access (guest users)

**Implementation:**
```csharp
// Automatic permission assignment based on audience type
var permissions = audienceType switch
{
    AudienceType.Executive => new[] { "Executives", "VPs", "Directors" },
    AudienceType.Technical => new[] { "TechnicalTeam", "Architects", "DevOps" },
    AudienceType.CustomerFacing => new[] { "Sales", "CustomerSuccess", "Marketing" },
    AudienceType.Internal => new[] { "AllEmployees" },
    AudienceType.Partner => new[] { "ExternalPartners" },
    _ => new[] { "AllEmployees" }
};
```

### API Security

**Function Key Authentication:**
- All API endpoints require function-level keys
- Keys can be rotated through Azure Portal
- Different keys for different environments (dev/prod)

**Rate Limiting:**
- Built-in Azure Functions consumption plan limits
- Additional rate limiting can be implemented via API Management

## Configuration

### Required App Settings

```json
{
  "SharePoint:SiteUrl": "https://company.sharepoint.com/sites/azureupdates",
  "SharePoint:SiteId": "site-guid-from-graph-api",
  "SharePoint:LibraryId": "document-library-guid"
}
```

### Getting SharePoint Configuration Values

```powershell
# Connect to Microsoft Graph
Connect-MgGraph -Scopes Sites.Read.All

# Get site information
$site = Get-MgSite -Search "azureupdates"
Write-Host "Site ID: $($site.Id)"

# Get document library information  
$drives = Get-MgSiteDrive -SiteId $site.Id
$presentationsLibrary = $drives | Where-Object {$_.Name -eq "Presentations"}
Write-Host "Library ID: $($presentationsLibrary.Id)"
```

## Monitoring and Analytics

### Application Insights Tracking

**Custom Events:**
- `PresentationGenerated`: When a new presentation is created
- `PresentationDownloaded`: When a presentation is accessed via API
- `SharePointUpload`: When a presentation is uploaded to SharePoint
- `SharePointError`: When SharePoint upload fails

**Custom Metrics:**
- Generation time per presentation
- File size distribution
- Audience type usage patterns
- SharePoint vs API access ratios

### Usage Analytics

**SharePoint Analytics:**
- Native SharePoint usage reports
- File access and download statistics
- User engagement metrics

**Function App Analytics:**
- Request rates and response times
- Error rates and failure patterns
- Resource consumption metrics

## Disaster Recovery

### Backup Strategy

**SharePoint:**
- Built-in SharePoint Online backup (Microsoft responsibility)
- Optional: Third-party backup solutions for additional protection

**Function App:**
- Infrastructure as Code deployment for quick recovery
- Configuration stored in Azure Key Vault
- Source code in Git repository

### Recovery Procedures

1. **SharePoint Site Recovery**: Contact Microsoft Support for site-level issues
2. **Function App Recovery**: Redeploy using Bicep templates
3. **Permission Recovery**: Re-run permission grant scripts
4. **Configuration Recovery**: Restore from Key Vault or deployment parameters

## Performance Optimization

### Caching Strategy

**Generated Presentations:**
- Cache presentations for 24 hours to avoid regeneration
- Use Azure Blob Storage for temporary caching
- Implement cache invalidation on new Azure updates

**SharePoint Operations:**
- Batch upload operations when possible
- Use Microsoft Graph batch requests
- Implement retry logic with exponential backoff

### Cost Optimization

**SharePoint Storage:**
- Monitor storage usage and implement retention policies
- Archive old presentations to cheaper storage tiers
- Compress presentations when appropriate

**Function App:**
- Use consumption plan for variable workloads
- Optimize memory usage during presentation generation
- Implement async patterns for better throughput

## Troubleshooting

### Common Issues

**1. SharePoint Upload Failures**
- **Cause**: Missing permissions or invalid configuration
- **Solution**: Verify managed identity permissions and SharePoint configuration
- **Logs**: Check Application Insights for detailed error messages

**2. Authentication Errors**
- **Cause**: Managed identity not properly configured
- **Solution**: Re-run permission grant scripts
- **Verification**: Test managed identity access using Azure CLI

**3. File Generation Errors**
- **Cause**: OpenXML library issues or memory constraints
- **Solution**: Monitor memory usage and optimize generation code
- **Fallback**: Return generated content as text if PPTX generation fails

### Diagnostic Commands

```bash
# Test managed identity access
az account get-access-token --resource https://graph.microsoft.com/

# Test SharePoint access
az rest --method GET --uri "https://graph.microsoft.com/v1.0/sites/{site-id}"

# Check function app logs
az functionapp logs tail --name <function-app-name> --resource-group <resource-group>
```

## Future Enhancements

### Planned Features

1. **Template Customization**: Custom PowerPoint templates per audience
2. **Advanced Analytics**: Presentation engagement tracking
3. **Automated Distribution**: Scheduled delivery to teams
4. **Multi-language Support**: Automatic translation of presentations
5. **Interactive Elements**: Embedded links and dynamic content

### Integration Opportunities

1. **Microsoft Teams**: Direct posting to Teams channels
2. **Power BI**: Integration with usage dashboards
3. **Power Automate**: Workflow automation for distribution
4. **Outlook**: Calendar integration for scheduled deliveries

---

This storage strategy ensures secure, scalable, and enterprise-ready PowerPoint presentation management while leveraging Microsoft 365 ecosystem benefits and maintaining security best practices through managed identity authentication.