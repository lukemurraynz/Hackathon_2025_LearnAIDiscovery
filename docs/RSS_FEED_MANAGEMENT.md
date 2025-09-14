# RSS Feed Management Guide

This guide explains how to easily manage RSS feeds in the Azure Updates PowerPoint Generator solution.

## 📁 Configuration File Location

The RSS feeds are configured in: `src-dotnet/rss-feeds.json`

## 🔧 Adding a New RSS Feed

To add a new RSS feed, follow these steps:

### 1. Add Feed Definition

Edit `rss-feeds.json` and add a new feed object to the `feeds` array:

```json
{
  "id": "unique-feed-id",
  "name": "Display Name for the Feed",
  "description": "Brief description of what this feed contains",
  "url": "https://example.com/feed.xml",
  "enabled": true,
  "priority": "high|medium|low",
  "category": "announcements|status|architecture|documentation",
  "updateFrequency": "realtime|daily|weekly",
  "maxItems": 10,
  "tags": ["tag1", "tag2", "tag3"]
}
```

### 2. Field Explanations

| Field | Required | Description | Examples |
|-------|----------|-------------|----------|
| `id` | ✅ | Unique identifier for the feed | `"azure-security-blog"` |
| `name` | ✅ | Human-readable name | `"Azure Security Blog"` |
| `description` | ✅ | Brief description | `"Security updates and announcements"` |
| `url` | ✅ | RSS/Atom feed URL | `"https://azure.microsoft.com/blog/security/feed/"` |
| `enabled` | ✅ | Whether to process this feed | `true` or `false` |
| `priority` | ✅ | Feed importance level | `"critical"`, `"high"`, `"medium"`, `"low"` |
| `category` | ✅ | Content category | `"announcements"`, `"status"`, `"architecture"`, `"documentation"` |
| `updateFrequency` | ✅ | How often content changes | `"realtime"`, `"daily"`, `"weekly"` |
| `maxItems` | ✅ | Maximum items to fetch | `10`, `20`, etc. |
| `tags` | ✅ | Array of tags for filtering | `["security", "azure", "blog"]` |

### 3. Example: Adding Azure Security Blog

```json
{
  "id": "azure-security-blog",
  "name": "Azure Security Blog", 
  "description": "Latest Azure security updates, threats, and best practices",
  "url": "https://azure.microsoft.com/en-us/blog/topics/security/feed/",
  "enabled": true,
  "priority": "high",
  "category": "announcements",
  "updateFrequency": "daily",
  "maxItems": 15,
  "tags": ["security", "azure", "blog", "threats", "compliance"]
}
```

## ❌ Removing an RSS Feed

### Method 1: Disable the Feed
Set `enabled` to `false` to temporarily disable without removing:

```json
{
  "id": "azure-monitor-docs",
  "enabled": false,
  // ... rest of configuration
}
```

### Method 2: Delete the Feed Entry
Remove the entire feed object from the `feeds` array in `rss-feeds.json`.

## 🔍 Testing New Feeds

### 1. Test Individual Feed
Use the test endpoint to verify a new feed URL works:

```bash
# Test if the feed URL is accessible and parseable
curl "http://localhost:7071/api/TestRssFeeds"
```

### 2. Validate Feed Format
Ensure your RSS feed URL returns valid RSS/Atom XML:

```bash
# Check the feed directly
curl -H "User-Agent: Azure Updates PowerPoint Generator/1.0" \
     "https://your-new-feed-url.com/feed.xml"
```

### 3. Run Full Test Suite
Execute the comprehensive test script:

```bash
python test_rss_feeds.py
```

## 📋 Supported Feed Categories

The solution supports these predefined categories:

### announcements
- **Purpose**: Product announcements, GA releases, new features
- **Color**: #0078d4 (Azure Blue)
- **Icon**: 📢
- **Priority Weight**: 100

### status
- **Purpose**: Service status, incidents, outages
- **Color**: #d13438 (Red)
- **Icon**: 🚨  
- **Priority Weight**: 90

### architecture
- **Purpose**: Architecture patterns, best practices, guidance
- **Color**: #107c10 (Green)
- **Icon**: 🏗️
- **Priority Weight**: 80

### documentation
- **Purpose**: Documentation updates, learning materials
- **Color**: #5c2d91 (Purple)
- **Icon**: 📚
- **Priority Weight**: 70

## 🔧 Global Settings Configuration

You can modify global settings in the `globalSettings` section:

```json
{
  "globalSettings": {
    "userAgent": "Azure Updates PowerPoint Generator/1.0",
    "timeout": 30,
    "retryCount": 3,
    "retryDelay": 5,
    "defaultMaxItems": 10,
    "cacheDuration": 3600,
    "enableParallelFetching": true,
    "filterKeywords": {
      "include": ["azure", "microsoft", "update", "feature"],
      "exclude": ["test", "internal", "draft"]
    }
  }
}
```

## 🎯 Best Practices

### 1. Feed Selection Criteria
- ✅ Choose official Microsoft RSS feeds
- ✅ Verify feeds are actively maintained
- ✅ Ensure feeds contain Azure-related content
- ✅ Test feeds before adding to production

### 2. Configuration Guidelines
- Use descriptive `id` values (lowercase, hyphen-separated)
- Set appropriate `maxItems` (5-20 recommended)
- Choose correct `priority` based on business impact
- Add relevant `tags` for better filtering

### 3. Performance Considerations
- Don't add too many feeds (recommended: < 10)
- Set reasonable `maxItems` values
- Use `enableParallelFetching: true` for better performance
- Monitor processing times in test results

## 🧪 Example RSS Feeds to Consider

Here are some additional Microsoft RSS feeds you might want to add:

### Azure Architecture Center
```json
{
  "id": "azure-architecture-center",
  "name": "Azure Architecture Center",
  "url": "https://docs.microsoft.com/en-us/azure/architecture/feed.atom",
  "category": "architecture"
}
```

### Microsoft Tech Community - Azure
```json
{
  "id": "tech-community-azure",
  "name": "Microsoft Tech Community - Azure",
  "url": "https://techcommunity.microsoft.com/gxcuf89792/rss/board?board.id=AzureGeneralBoard",
  "category": "announcements"
}
```

### Power Platform Blog
```json
{
  "id": "power-platform-blog",
  "name": "Microsoft Power Platform Blog",
  "url": "https://cloudblogs.microsoft.com/powerplatform/feed/",
  "category": "announcements"
}
```

## 🚨 Troubleshooting

### Common Issues

#### Feed Not Loading
1. Check if URL is accessible
2. Verify RSS/Atom format
3. Check for SSL/TLS issues
4. Verify User-Agent acceptance

#### No Updates Found
1. Check date filters (`daysLookback`)
2. Verify feed has recent content
3. Check filter keywords
4. Ensure feed is `enabled: true`

#### Performance Issues
1. Reduce `maxItems` for slow feeds
2. Increase `timeout` for slow feeds
3. Check `retryCount` and `retryDelay`
4. Monitor processing times

### Validation Commands

```bash
# Test all feeds
curl "http://localhost:7071/api/TestRssFeeds"

# Import updates with custom parameters
curl "http://localhost:7071/api/ImportLatestUpdates?maxUpdates=15&daysLookback=30"

# Get current configuration
curl "http://localhost:7071/api/GetFeedConfiguration"
```

## 📈 Monitoring and Maintenance

### Regular Tasks
1. **Weekly**: Review feed performance in test results
2. **Monthly**: Validate all feed URLs are still active  
3. **Quarterly**: Review and update feed list based on relevance
4. **As needed**: Add new feeds for emerging Azure services

### Health Checks
- Monitor success rates in test results
- Check processing times for performance
- Review data quality scores
- Validate content relevance and accuracy

This RSS management system is designed to be flexible and easily maintainable, allowing you to adapt to changing Azure service announcements and organizational needs.