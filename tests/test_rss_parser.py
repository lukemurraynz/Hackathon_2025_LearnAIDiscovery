"""
Test suite for Azure Updates RSS Parser
"""

import pytest
import asyncio
from datetime import datetime, timezone
from unittest.mock import Mock, AsyncMock, patch
import xml.etree.ElementTree as ET

# Add src to path
import sys
from pathlib import Path
sys.path.append(str(Path(__file__).parent.parent / "src"))

from parsers.rss_parser import AzureRSSParser, AzureUpdate, UpdateCategory, UpdatePriority

class TestAzureRSSParser:
    """Test cases for RSS parser"""
    
    @pytest.fixture
    def sample_rss_content(self):
        """Sample RSS content for testing"""
        return """<?xml version="1.0" encoding="UTF-8"?>
        <rss version="2.0">
            <channel>
                <title>Azure Updates</title>
                <link>https://azure.microsoft.com/en-us/updates/</link>
                <description>Azure service updates</description>
                <item>
                    <title>Azure Functions now supports Python 3.11 - Generally Available</title>
                    <description>Azure Functions runtime now includes support for Python 3.11, providing improved performance and new language features.</description>
                    <link>https://azure.microsoft.com/updates/azure-functions-python311-ga</link>
                    <pubDate>Mon, 04 Dec 2023 10:00:00 GMT</pubDate>
                </item>
                <item>
                    <title>Azure SQL Database - New features in preview</title>
                    <description>Several new features for Azure SQL Database are now available in public preview.</description>
                    <link>https://azure.microsoft.com/updates/azure-sql-database-preview</link>
                    <pubDate>Fri, 01 Dec 2023 15:30:00 GMT</pubDate>
                </item>
            </channel>
        </rss>"""
    
    @pytest.fixture
    def parser(self):
        """Create parser instance for testing"""
        return AzureRSSParser()
    
    def test_parse_rss_content(self, parser, sample_rss_content):
        """Test RSS content parsing"""
        updates = parser.parse_rss_content(sample_rss_content)
        
        assert len(updates) == 2
        
        # Test first update
        update1 = updates[0]
        assert update1.title == "Azure Functions now supports Python 3.11 - Generally Available"
        assert "Azure Functions runtime" in update1.description
        assert update1.category == UpdateCategory.GENERAL_AVAILABILITY
        assert "azure functions" in update1.services
        
        # Test second update
        update2 = updates[1]
        assert update2.title == "Azure SQL Database - New features in preview"
        assert update2.category == UpdateCategory.PREVIEW
    
    def test_categorize_update(self, parser):
        """Test update categorization"""
        # Test GA categorization
        assert parser._categorize_update("Service Generally Available", "This is now GA") == UpdateCategory.GENERAL_AVAILABILITY
        
        # Test Preview categorization
        assert parser._categorize_update("New Preview Features", "Public preview") == UpdateCategory.PREVIEW
        
        # Test Retirement categorization
        assert parser._categorize_update("Service Retiring", "End of life") == UpdateCategory.RETIREMENT
        
        # Test Feature categorization
        assert parser._categorize_update("New Feature Added", "Enhancement available") == UpdateCategory.FEATURE_UPDATE
    
    def test_determine_priority(self, parser):
        """Test priority determination"""
        # Test critical priority
        assert parser._determine_priority("Critical Security Update", "Immediate action required", UpdateCategory.SECURITY) == UpdatePriority.CRITICAL
        
        # Test high priority
        assert parser._determine_priority("Service Retirement", "Migration required", UpdateCategory.RETIREMENT) == UpdatePriority.HIGH
        
        # Test medium priority
        assert parser._determine_priority("New GA Feature", "Generally available", UpdateCategory.GENERAL_AVAILABILITY) == UpdatePriority.MEDIUM
        
        # Test low priority
        assert parser._determine_priority("Preview Feature", "Public preview", UpdateCategory.PREVIEW) == UpdatePriority.LOW
    
    def test_extract_services(self, parser):
        """Test service extraction"""
        title = "Azure Functions and App Service updates"
        description = "Updates for Azure Functions, App Service, and Virtual Machines"
        
        services = parser._extract_services(title, description)
        
        assert "azure functions" in services
        assert "azure app service" in services
        assert "azure virtual machines" in services
    
    def test_extract_regions(self, parser):
        """Test region extraction"""
        title = "Service available in East US and West Europe"
        description = "Now available in East US, West Europe, and Southeast Asia"
        
        regions = parser._extract_regions(title, description)
        
        assert "East Us" in regions
        assert "West Europe" in regions
        assert "Southeast Asia" in regions
    
    def test_requires_customer_action(self, parser):
        """Test customer action detection"""
        # Should require action
        assert parser._requires_customer_action("Action Required", "Please update your configuration")
        assert parser._requires_customer_action("Breaking Change", "Migration required")
        
        # Should not require action
        assert not parser._requires_customer_action("New Feature", "Available for use")
    
    def test_has_breaking_changes(self, parser):
        """Test breaking changes detection"""
        # Should detect breaking changes
        assert parser._has_breaking_changes("Breaking Change", "API removed")
        assert parser._has_breaking_changes("Update Required", "No longer supported")
        
        # Should not detect breaking changes
        assert not parser._has_breaking_changes("New Feature", "Enhanced functionality")
    
    @pytest.mark.asyncio
    async def test_fetch_rss_feed_success(self, parser):
        """Test successful RSS feed fetching"""
        with patch('aiohttp.ClientSession.get') as mock_get:
            # Mock successful response
            mock_response = AsyncMock()
            mock_response.text = AsyncMock(return_value="<rss>test</rss>")
            mock_response.raise_for_status = Mock()
            mock_get.return_value.__aenter__.return_value = mock_response
            
            async with parser:
                content = await parser.fetch_rss_feed()
                assert content == "<rss>test</rss>"
    
    @pytest.mark.asyncio
    async def test_fetch_rss_feed_failure(self, parser):
        """Test RSS feed fetching failure"""
        with patch('aiohttp.ClientSession.get') as mock_get:
            # Mock failed response
            mock_get.side_effect = Exception("Network error")
            
            async with parser:
                with pytest.raises(Exception):
                    await parser.fetch_rss_feed()
    
    def test_filter_updates(self, parser):
        """Test update filtering"""
        # Create sample updates
        updates = [
            AzureUpdate(
                id="1",
                title="Test 1",
                description="Test",
                link="",
                publication_date=datetime.now(timezone.utc),
                category=UpdateCategory.GENERAL_AVAILABILITY,
                priority=UpdatePriority.HIGH,
                services=["azure functions"],
                regions=[],
                raw_content="",
                customer_action_required=True,
                breaking_changes=False
            ),
            AzureUpdate(
                id="2",
                title="Test 2",
                description="Test",
                link="",
                publication_date=datetime.now(timezone.utc),
                category=UpdateCategory.PREVIEW,
                priority=UpdatePriority.LOW,
                services=["azure sql"],
                regions=[],
                raw_content="",
                customer_action_required=False,
                breaking_changes=True
            )
        ]
        
        # Test category filtering
        ga_updates = parser.filter_updates(updates, category=UpdateCategory.GENERAL_AVAILABILITY)
        assert len(ga_updates) == 1
        assert ga_updates[0].id == "1"
        
        # Test priority filtering
        high_priority = parser.filter_updates(updates, priority=UpdatePriority.HIGH)
        assert len(high_priority) == 1
        assert high_priority[0].id == "1"
        
        # Test service filtering
        functions_updates = parser.filter_updates(updates, services=["azure functions"])
        assert len(functions_updates) == 1
        assert functions_updates[0].id == "1"
        
        # Test breaking changes filtering
        breaking_updates = parser.filter_updates(updates, breaking_changes=True)
        assert len(breaking_updates) == 1
        assert breaking_updates[0].id == "2"
        
        # Test customer action filtering
        action_required = parser.filter_updates(updates, customer_action_required=True)
        assert len(action_required) == 1
        assert action_required[0].id == "1"

if __name__ == "__main__":
    pytest.main([__file__])