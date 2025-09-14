"""
Azure Updates RSS Feed Parser

This module handles parsing the Azure Updates RSS feed and extracting relevant information
for presentation generation.
"""

import asyncio
import xml.etree.ElementTree as ET
from datetime import datetime, timezone
from typing import List, Dict, Optional
import aiohttp
import logging
from dataclasses import dataclass
from enum import Enum

# Configure logging
logging.basicConfig(level=logging.INFO)
logger = logging.getLogger(__name__)

class UpdateCategory(Enum):
    """Categories for Azure updates"""
    GENERAL_AVAILABILITY = "GA"
    PREVIEW = "Preview"
    RETIREMENT = "Retirement"
    FEATURE_UPDATE = "Feature"
    REGION_EXPANSION = "Region"
    SECURITY = "Security"
    PRICING = "Pricing"
    OTHER = "Other"

class UpdatePriority(Enum):
    """Priority levels for updates"""
    CRITICAL = "Critical"
    HIGH = "High"
    MEDIUM = "Medium"
    LOW = "Low"

@dataclass
class AzureUpdate:
    """Data class representing an Azure update"""
    id: str
    title: str
    description: str
    link: str
    publication_date: datetime
    category: UpdateCategory
    priority: UpdatePriority
    services: List[str]
    regions: List[str]
    raw_content: str
    impact_level: str = "Unknown"
    customer_action_required: bool = False
    breaking_changes: bool = False

class AzureRSSParser:
    """Parser for Azure Updates RSS feed"""
    
    def __init__(self, rss_url: str = "https://azure.microsoft.com/en-us/updates/feed/"):
        self.rss_url = rss_url
        self.session: Optional[aiohttp.ClientSession] = None
        
    async def __aenter__(self):
        """Async context manager entry"""
        self.session = aiohttp.ClientSession()
        return self
        
    async def __aexit__(self, exc_type, exc_val, exc_tb):
        """Async context manager exit"""
        if self.session:
            await self.session.close()
    
    async def fetch_rss_feed(self) -> str:
        """Fetch the RSS feed content"""
        if not self.session:
            raise RuntimeError("Parser must be used as async context manager")
            
        try:
            async with self.session.get(self.rss_url, timeout=30) as response:
                response.raise_for_status()
                content = await response.text()
                logger.info(f"Successfully fetched RSS feed from {self.rss_url}")
                return content
        except aiohttp.ClientError as e:
            logger.error(f"Failed to fetch RSS feed: {e}")
            raise
    
    def parse_rss_content(self, content: str) -> List[AzureUpdate]:
        """Parse RSS content and extract update information"""
        try:
            root = ET.fromstring(content)
            
            # Find all item elements
            items = root.findall('.//item')
            updates = []
            
            for item in items:
                update = self._parse_rss_item(item)
                if update:
                    updates.append(update)
            
            logger.info(f"Parsed {len(updates)} updates from RSS feed")
            return updates
            
        except ET.ParseError as e:
            logger.error(f"Failed to parse RSS content: {e}")
            raise
    
    def _parse_rss_item(self, item: ET.Element) -> Optional[AzureUpdate]:
        """Parse individual RSS item into AzureUpdate object"""
        try:
            # Extract basic information
            title = self._get_element_text(item, 'title', '')
            description = self._get_element_text(item, 'description', '')
            link = self._get_element_text(item, 'link', '')
            pub_date_str = self._get_element_text(item, 'pubDate', '')
            
            # Parse publication date
            pub_date = self._parse_publication_date(pub_date_str)
            if not pub_date:
                logger.warning(f"Failed to parse publication date for item: {title}")
                return None
            
            # Generate unique ID
            update_id = self._generate_update_id(title, pub_date)
            
            # Categorize the update
            category = self._categorize_update(title, description)
            priority = self._determine_priority(title, description, category)
            
            # Extract services and regions
            services = self._extract_services(title, description)
            regions = self._extract_regions(title, description)
            
            # Analyze impact and breaking changes
            impact_level = self._analyze_impact_level(title, description)
            customer_action_required = self._requires_customer_action(title, description)
            breaking_changes = self._has_breaking_changes(title, description)
            
            return AzureUpdate(
                id=update_id,
                title=title,
                description=description,
                link=link,
                publication_date=pub_date,
                category=category,
                priority=priority,
                services=services,
                regions=regions,
                raw_content=ET.tostring(item, encoding='unicode'),
                impact_level=impact_level,
                customer_action_required=customer_action_required,
                breaking_changes=breaking_changes
            )
            
        except Exception as e:
            logger.error(f"Failed to parse RSS item: {e}")
            return None
    
    def _get_element_text(self, parent: ET.Element, tag: str, default: str = '') -> str:
        """Safely extract text from XML element"""
        element = parent.find(tag)
        return element.text if element is not None and element.text else default
    
    def _parse_publication_date(self, date_str: str) -> Optional[datetime]:
        """Parse publication date string into datetime object"""
        if not date_str:
            return None
            
        # Common RSS date formats
        formats = [
            '%a, %d %b %Y %H:%M:%S %z',  # RFC 822
            '%a, %d %b %Y %H:%M:%S GMT',
            '%Y-%m-%dT%H:%M:%S%z',       # ISO 8601
            '%Y-%m-%d %H:%M:%S',
        ]
        
        for fmt in formats:
            try:
                return datetime.strptime(date_str, fmt)
            except ValueError:
                continue
        
        logger.warning(f"Could not parse date: {date_str}")
        return None
    
    def _generate_update_id(self, title: str, pub_date: datetime) -> str:
        """Generate unique ID for update"""
        # Simple hash-based ID generation
        import hashlib
        content = f"{title}{pub_date.isoformat()}"
        return hashlib.md5(content.encode()).hexdigest()[:12]
    
    def _categorize_update(self, title: str, description: str) -> UpdateCategory:
        """Categorize update based on title and description"""
        text = f"{title} {description}".lower()
        
        if any(keyword in text for keyword in ['general availability', 'generally available', ' ga ']):
            return UpdateCategory.GENERAL_AVAILABILITY
        elif any(keyword in text for keyword in ['preview', 'private preview', 'public preview']):
            return UpdateCategory.PREVIEW
        elif any(keyword in text for keyword in ['retirement', 'retiring', 'deprecated', 'end of life']):
            return UpdateCategory.RETIREMENT
        elif any(keyword in text for keyword in ['region', 'available in', 'new regions']):
            return UpdateCategory.REGION_EXPANSION
        elif any(keyword in text for keyword in ['security', 'vulnerability', 'patch']):
            return UpdateCategory.SECURITY
        elif any(keyword in text for keyword in ['pricing', 'cost', 'billing']):
            return UpdateCategory.PRICING
        elif any(keyword in text for keyword in ['feature', 'enhancement', 'improvement']):
            return UpdateCategory.FEATURE_UPDATE
        else:
            return UpdateCategory.OTHER
    
    def _determine_priority(self, title: str, description: str, category: UpdateCategory) -> UpdatePriority:
        """Determine priority level of update"""
        text = f"{title} {description}".lower()
        
        # Critical priority indicators
        if any(keyword in text for keyword in [
            'critical', 'urgent', 'security', 'vulnerability', 'breaking', 'immediate'
        ]):
            return UpdatePriority.CRITICAL
        
        # High priority categories and keywords
        if (category in [UpdateCategory.RETIREMENT, UpdateCategory.SECURITY] or
            any(keyword in text for keyword in [
                'action required', 'important', 'deprecated', 'migration required'
            ])):
            return UpdatePriority.HIGH
        
        # Medium priority for GA and significant features
        if category in [UpdateCategory.GENERAL_AVAILABILITY, UpdateCategory.FEATURE_UPDATE]:
            return UpdatePriority.MEDIUM
        
        # Low priority for previews and minor updates
        return UpdatePriority.LOW
    
    def _extract_services(self, title: str, description: str) -> List[str]:
        """Extract Azure services mentioned in the update"""
        text = f"{title} {description}".lower()
        
        # Common Azure services (this should be expanded)
        services = []
        service_keywords = {
            'azure functions': ['azure functions', 'functions'],
            'azure app service': ['app service', 'web apps'],
            'azure storage': ['azure storage', 'blob storage', 'storage account'],
            'azure sql': ['azure sql', 'sql database'],
            'azure cosmos db': ['cosmos db', 'cosmosdb'],
            'azure kubernetes service': ['aks', 'kubernetes service'],
            'azure virtual machines': ['virtual machines', 'azure vms', 'vm'],
            'azure active directory': ['azure ad', 'active directory', 'entra id'],
            'azure monitor': ['azure monitor', 'application insights'],
            'azure devops': ['azure devops', 'devops'],
            'azure machine learning': ['machine learning', 'ml', 'azure ml'],
            'azure ai': ['azure ai', 'cognitive services', 'openai'],
            'azure networking': ['virtual network', 'vnet', 'load balancer'],
            'azure security': ['azure security', 'key vault', 'sentinel']
        }
        
        for service_name, keywords in service_keywords.items():
            if any(keyword in text for keyword in keywords):
                services.append(service_name)
        
        return list(set(services))  # Remove duplicates
    
    def _extract_regions(self, title: str, description: str) -> List[str]:
        """Extract Azure regions mentioned in the update"""
        text = f"{title} {description}".lower()
        
        # Common Azure regions
        regions = []
        region_keywords = [
            'east us', 'west us', 'central us', 'north central us', 'south central us',
            'west us 2', 'west us 3', 'east us 2',
            'north europe', 'west europe', 'uk south', 'uk west',
            'southeast asia', 'east asia', 'australia east', 'australia southeast',
            'japan east', 'japan west', 'korea central', 'korea south',
            'canada central', 'canada east',
            'brazil south',
            'south africa north', 'south africa west',
            'india central', 'india south', 'india west',
            'france central', 'france south',
            'germany west central', 'germany north',
            'norway east', 'norway west',
            'switzerland north', 'switzerland west',
            'uae north', 'uae central'
        ]
        
        for region in region_keywords:
            if region in text:
                regions.append(region.title())
        
        return list(set(regions))  # Remove duplicates
    
    def _analyze_impact_level(self, title: str, description: str) -> str:
        """Analyze the impact level of the update"""
        text = f"{title} {description}".lower()
        
        if any(keyword in text for keyword in [
            'breaking', 'breaking change', 'migration required', 'deprecat', 'retir'
        ]):
            return "High"
        elif any(keyword in text for keyword in [
            'action required', 'update required', 'configuration change'
        ]):
            return "Medium"
        else:
            return "Low"
    
    def _requires_customer_action(self, title: str, description: str) -> bool:
        """Determine if customer action is required"""
        text = f"{title} {description}".lower()
        
        action_indicators = [
            'action required', 'update required', 'migration required',
            'please update', 'must update', 'need to', 'should update',
            'breaking change', 'deprecated', 'retiring'
        ]
        
        return any(indicator in text for indicator in action_indicators)
    
    def _has_breaking_changes(self, title: str, description: str) -> bool:
        """Determine if update contains breaking changes"""
        text = f"{title} {description}".lower()
        
        breaking_indicators = [
            'breaking change', 'breaking', 'incompatible',
            'removed', 'no longer supported', 'deprecated api'
        ]
        
        return any(indicator in text for indicator in breaking_indicators)
    
    async def get_latest_updates(self, limit: Optional[int] = None) -> List[AzureUpdate]:
        """Get latest Azure updates from RSS feed"""
        content = await self.fetch_rss_feed()
        updates = self.parse_rss_content(content)
        
        # Sort by publication date (newest first)
        updates.sort(key=lambda x: x.publication_date, reverse=True)
        
        if limit:
            updates = updates[:limit]
        
        return updates
    
    def filter_updates(self, updates: List[AzureUpdate], **filters) -> List[AzureUpdate]:
        """Filter updates based on criteria"""
        filtered = updates.copy()
        
        # Filter by category
        if 'category' in filters:
            categories = filters['category'] if isinstance(filters['category'], list) else [filters['category']]
            filtered = [u for u in filtered if u.category in categories]
        
        # Filter by priority
        if 'priority' in filters:
            priorities = filters['priority'] if isinstance(filters['priority'], list) else [filters['priority']]
            filtered = [u for u in filtered if u.priority in priorities]
        
        # Filter by services
        if 'services' in filters:
            required_services = filters['services'] if isinstance(filters['services'], list) else [filters['services']]
            filtered = [u for u in filtered if any(service in u.services for service in required_services)]
        
        # Filter by date range
        if 'start_date' in filters:
            filtered = [u for u in filtered if u.publication_date >= filters['start_date']]
        
        if 'end_date' in filters:
            filtered = [u for u in filtered if u.publication_date <= filters['end_date']]
        
        # Filter by breaking changes
        if 'breaking_changes' in filters:
            filtered = [u for u in filtered if u.breaking_changes == filters['breaking_changes']]
        
        # Filter by customer action required
        if 'customer_action_required' in filters:
            filtered = [u for u in filtered if u.customer_action_required == filters['customer_action_required']]
        
        return filtered

# Example usage
async def main():
    """Example usage of the RSS parser"""
    async with AzureRSSParser() as parser:
        # Get latest 10 updates
        updates = await parser.get_latest_updates(limit=10)
        
        print(f"Found {len(updates)} updates:")
        for update in updates:
            print(f"\n- {update.title}")
            print(f"  Category: {update.category.value}")
            print(f"  Priority: {update.priority.value}")
            print(f"  Services: {', '.join(update.services) if update.services else 'None'}")
            print(f"  Published: {update.publication_date}")
            print(f"  Action Required: {update.customer_action_required}")
            print(f"  Breaking Changes: {update.breaking_changes}")
        
        # Filter for high-priority updates
        high_priority = parser.filter_updates(
            updates, 
            priority=[UpdatePriority.CRITICAL, UpdatePriority.HIGH]
        )
        
        print(f"\nHigh-priority updates: {len(high_priority)}")
        for update in high_priority:
            print(f"- {update.title} ({update.priority.value})")

if __name__ == "__main__":
    asyncio.run(main())