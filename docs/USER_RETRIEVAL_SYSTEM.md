# User Presentation Retrieval System Design

## Overview

The Azure Updates presentation retrieval system provides multiple access methods for users to obtain and interact with AI-generated PowerPoint presentations. This system integrates seamlessly with the azureupdates.com domain to offer a comprehensive user experience.

## Architecture Components

### 1. Web Portal (presentations.azureupdates.com)

#### Features
- **Authentication**: Azure AD B2C integration for secure access
- **Presentation Library**: Browse and search generated presentations
- **Download Manager**: Secure download links with expiration
- **Sharing Tools**: Direct sharing via email and Microsoft Teams
- **Analytics**: Usage tracking and presentation effectiveness metrics

#### User Interface
```html
<!-- Presentation Portal Home -->
<div class="presentation-portal">
  <header>
    <h1>Azure Updates Presentations</h1>
    <nav>
      <a href="/browse">Browse</a>
      <a href="/recent">Recent</a>
      <a href="/favorites">Favorites</a>
      <a href="/api-docs">API</a>
    </nav>
  </header>
  
  <main>
    <section class="search-filter">
      <input type="search" placeholder="Search presentations..." />
      <select id="audience-filter">
        <option value="">All Audiences</option>
        <option value="executive">Executive</option>
        <option value="technical">Technical</option>
        <option value="customer">Customer-Facing</option>
      </select>
      <input type="date" id="date-filter" />
    </section>
    
    <section class="presentation-grid">
      <!-- Dynamically populated presentation cards -->
    </section>
  </main>
</div>
```

### 2. REST API Endpoints

#### Core API Operations
```csharp
// GET /api/presentations
// List available presentations with filtering
[HttpGet]
public async Task<IActionResult> GetPresentations(
    [FromQuery] string? audience = null,
    [FromQuery] DateTime? fromDate = null,
    [FromQuery] DateTime? toDate = null,
    [FromQuery] int page = 1,
    [FromQuery] int pageSize = 20)

// GET /api/presentations/{id}
// Get presentation metadata
[HttpGet("{id}")]
public async Task<IActionResult> GetPresentation(string id)

// GET /api/presentations/{id}/download
// Download presentation file
[HttpGet("{id}/download")]
public async Task<IActionResult> DownloadPresentation(string id)

// POST /api/presentations/{id}/share
// Share presentation with users
[HttpPost("{id}/share")]
public async Task<IActionResult> SharePresentation(string id, [FromBody] ShareRequest request)

// POST /api/presentations/generate
// Request new presentation generation
[HttpPost("generate")]
public async Task<IActionResult> GeneratePresentation([FromBody] GenerateRequest request)
```

#### Authentication & Authorization
```csharp
[Authorize(Policy = "AzureUpdatesUser")]
public class PresentationsController : ControllerBase
{
    // JWT token validation with Azure AD
    // Role-based access control for different presentation types
    // Rate limiting for API calls
}
```

### 3. Integration Methods

#### A. Direct Web Access
```typescript
// JavaScript SDK for web integration
class AzureUpdatesClient {
  constructor(apiKey: string, baseUrl: string = 'https://presentations.azureupdates.com/api') {
    this.apiKey = apiKey;
    this.baseUrl = baseUrl;
  }

  async listPresentations(filters?: PresentationFilters): Promise<Presentation[]> {
    const response = await fetch(`${this.baseUrl}/presentations`, {
      headers: { 'Authorization': `Bearer ${this.apiKey}` }
    });
    return response.json();
  }

  async downloadPresentation(id: string): Promise<Blob> {
    const response = await fetch(`${this.baseUrl}/presentations/${id}/download`, {
      headers: { 'Authorization': `Bearer ${this.apiKey}` }
    });
    return response.blob();
  }
}
```

#### B. Email Integration
```csharp
public class EmailDeliveryService
{
    public async Task SendPresentationEmail(string recipient, PresentationMetadata presentation)
    {
        var email = new EmailMessage
        {
            To = recipient,
            Subject = $"Azure Updates: {presentation.Title}",
            Body = GenerateEmailBody(presentation),
            Attachments = new[] 
            { 
                await GetPresentationAttachment(presentation.PresentationId) 
            }
        };

        await _emailService.SendAsync(email);
    }

    private string GenerateEmailBody(PresentationMetadata presentation)
    {
        return $"""
        <html>
        <body>
            <h2>Azure Updates Presentation Ready</h2>
            <p>Your requested Azure updates presentation is ready for download.</p>
            
            <div style="background: #f5f5f5; padding: 20px; margin: 20px 0;">
                <h3>{presentation.Title}</h3>
                <p><strong>Audience:</strong> {presentation.AudienceType}</p>
                <p><strong>Slides:</strong> {presentation.SlideCount}</p>
                <p><strong>Created:</strong> {presentation.CreatedDate:yyyy-MM-dd HH:mm}</p>
            </div>
            
            <p>
                <a href="{presentation.DownloadUrl}" 
                   style="background: #0078d4; color: white; padding: 10px 20px; text-decoration: none;">
                   Download Presentation
                </a>
            </p>
            
            <p>This link expires in 7 days. For questions, contact the Azure Updates team.</p>
        </body>
        </html>
        """;
    }
}
```

#### C. Microsoft Teams Integration
```csharp
public class TeamsIntegrationService
{
    public async Task ShareToTeamsChannel(string channelId, PresentationMetadata presentation)
    {
        var adaptiveCard = new
        {
            type = "message",
            attachments = new[]
            {
                new
                {
                    contentType = "application/vnd.microsoft.card.adaptive",
                    content = new
                    {
                        type = "AdaptiveCard",
                        version = "1.3",
                        body = new[]
                        {
                            new
                            {
                                type = "TextBlock",
                                text = "🔔 New Azure Updates Presentation Available",
                                weight = "Bolder",
                                size = "Medium"
                            },
                            new
                            {
                                type = "TextBlock",
                                text = presentation.Title,
                                weight = "Bolder"
                            },
                            new
                            {
                                type = "FactSet",
                                facts = new[]
                                {
                                    new { title = "Audience", value = presentation.AudienceType.ToString() },
                                    new { title = "Slides", value = presentation.SlideCount.ToString() },
                                    new { title = "Updates", value = presentation.UpdateIds.Count.ToString() }
                                }
                            }
                        },
                        actions = new[]
                        {
                            new
                            {
                                type = "Action.OpenUrl",
                                title = "View Presentation",
                                url = presentation.SharePointUrl
                            },
                            new
                            {
                                type = "Action.OpenUrl", 
                                title = "Download",
                                url = presentation.DownloadUrl
                            }
                        }
                    }
                }
            }
        };

        await _graphServiceClient.Teams[channelId].Channels["general"]
            .Messages.Request().AddAsync(adaptiveCard);
    }
}
```

### 4. SharePoint Integration

#### Document Library Structure
```
SharePoint Site: https://company.sharepoint.com/sites/azureupdates
├── Presentations/
│   ├── Executive/
│   │   ├── 2024/
│   │   │   ├── 01-January/
│   │   │   └── 02-February/
│   ├── Technical/
│   └── Customer-Facing/
├── Templates/
│   ├── Executive-Template.potx
│   ├── Technical-Template.potx
│   └── Customer-Template.potx
└── Archive/
    └── [Older presentations]
```

#### Permissions Model
```csharp
public class SharePointPermissionManager
{
    public async Task SetPresentationPermissions(string driveItemId, AudienceType audienceType)
    {
        var permissions = audienceType switch
        {
            AudienceType.Executive => new[] { "Executives", "VPs", "Directors" },
            AudienceType.Technical => new[] { "TechnicalTeam", "Architects", "DevOps" },
            AudienceType.CustomerFacing => new[] { "Sales", "CustomerSuccess", "Marketing" },
            _ => new[] { "AllEmployees" }
        };

        foreach (var group in permissions)
        {
            await _graphServiceClient.Drives[_driveId].Items[driveItemId]
                .Invite(new DriveItemInvitePostRequestBody
                {
                    Recipients = new[] { new DriveRecipient { Alias = $"{group}@company.com" } },
                    Roles = new[] { "read" },
                    SendInvitation = false
                });
        }
    }
}
```

### 5. Mobile App Integration

#### React Native Component
```tsx
import React, { useState, useEffect } from 'react';
import { View, Text, FlatList, TouchableOpacity } from 'react-native';
import { AzureUpdatesClient } from './AzureUpdatesClient';

export const PresentationsList: React.FC = () => {
  const [presentations, setPresentations] = useState<Presentation[]>([]);
  const client = new AzureUpdatesClient();

  useEffect(() => {
    loadPresentations();
  }, []);

  const loadPresentations = async () => {
    const data = await client.listPresentations();
    setPresentations(data);
  };

  const downloadPresentation = async (id: string) => {
    const blob = await client.downloadPresentation(id);
    // Handle file download/sharing
  };

  return (
    <View>
      <Text style={styles.title}>Azure Updates Presentations</Text>
      <FlatList
        data={presentations}
        renderItem={({ item }) => (
          <TouchableOpacity onPress={() => downloadPresentation(item.id)}>
            <View style={styles.card}>
              <Text style={styles.cardTitle}>{item.title}</Text>
              <Text>{item.audienceType} • {item.slideCount} slides</Text>
            </View>
          </TouchableOpacity>
        )}
      />
    </View>
  );
};
```

### 6. Access Control & Security

#### Authentication Flow
```mermaid
sequenceDiagram
    participant User
    participant Portal
    participant AzureAD
    participant API
    participant SharePoint

    User->>Portal: Request access
    Portal->>AzureAD: Redirect for auth
    AzureAD->>Portal: Return token
    Portal->>API: Request with token
    API->>SharePoint: Access presentation
    SharePoint->>API: Return secure URL
    API->>Portal: Presentation metadata
    Portal->>User: Display download option
```

#### Security Features
- **Token-based Authentication**: JWT tokens with Azure AD integration
- **Role-based Access Control**: Different permissions based on user roles
- **Temporary Download URLs**: Signed URLs that expire after specified time
- **Audit Logging**: Track all access and download activities
- **Rate Limiting**: Prevent abuse of API endpoints

### 7. Analytics & Monitoring

#### Usage Tracking
```csharp
public class PresentationAnalytics
{
    public void TrackPresentationAccess(string presentationId, string userId, string action)
    {
        var telemetry = new Dictionary<string, string>
        {
            ["PresentationId"] = presentationId,
            ["UserId"] = userId,
            ["Action"] = action, // view, download, share
            ["Timestamp"] = DateTime.UtcNow.ToString(),
            ["UserAgent"] = HttpContext.Request.Headers["User-Agent"]
        };

        _telemetryClient.TrackEvent("PresentationAccess", telemetry);
    }

    public async Task<PresentationStats> GetPresentationStats(string presentationId)
    {
        // Query Application Insights for presentation usage data
        return new PresentationStats
        {
            ViewCount = await GetViewCount(presentationId),
            DownloadCount = await GetDownloadCount(presentationId),
            ShareCount = await GetShareCount(presentationId),
            LastAccessed = await GetLastAccessTime(presentationId)
        };
    }
}
```

## Implementation Summary

This comprehensive user retrieval system provides:

1. **Multiple Access Methods**: Web portal, API, email, Teams, mobile
2. **Secure Authentication**: Azure AD B2C integration
3. **Flexible Sharing**: SharePoint integration with permission management
4. **Rich Analytics**: Usage tracking and effectiveness metrics
5. **Mobile Support**: Native mobile app integration
6. **Enterprise Integration**: Teams and SharePoint native features

The system ensures that Azure Updates presentations are easily accessible while maintaining security and providing comprehensive usage insights for continuous improvement.