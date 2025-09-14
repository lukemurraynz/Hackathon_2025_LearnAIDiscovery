#!/usr/bin/env python3
"""
Direct RSS Feed Testing for Azure Updates PowerPoint Generator

Tests the RSS feed parsing functionality directly without requiring
the full Azure Functions infrastructure to be running.
"""

import asyncio
import aiohttp
import json
import xml.etree.ElementTree as ET
from datetime import datetime
from typing import Dict, List, Any

class DirectRssTester:
    def __init__(self):
        self.session = None
        self.config = self.load_rss_config()
        
    async def __aenter__(self):
        self.session = aiohttp.ClientSession()
        return self
        
    async def __aexit__(self, exc_type, exc_val, exc_tb):
        if self.session:
            await self.session.close()
    
    def load_rss_config(self) -> Dict[str, Any]:
        """Load RSS configuration from the JSON file"""
        try:
            with open('src-dotnet/rss-feeds.json', 'r') as f:
                return json.load(f)
        except Exception as e:
            print(f"⚠️  Could not load RSS config: {e}")
            return {"feeds": [], "globalSettings": {}}
    
    async def test_feed(self, feed_config: Dict[str, Any]) -> Dict[str, Any]:
        """Test an individual RSS feed"""
        feed_id = feed_config.get("id", "unknown")
        feed_name = feed_config.get("name", "Unknown")
        feed_url = feed_config.get("url", "")
        
        result = {
            "id": feed_id,
            "name": feed_name,
            "url": feed_url,
            "success": False,
            "items": [],
            "error": None,
            "processing_time": 0
        }
        
        start_time = datetime.now()
        
        try:
            print(f"  Testing: {feed_name}")
            
            headers = {
                "User-Agent": self.config.get("globalSettings", {}).get("userAgent", "Azure Updates Generator/1.0")
            }
            
            async with self.session.get(feed_url, headers=headers, timeout=30) as response:
                if response.status != 200:
                    result["error"] = f"HTTP {response.status}"
                    return result
                
                content = await response.text()
                
                # Parse XML
                root = ET.fromstring(content)
                
                # Extract items based on feed type
                items = []
                if root.tag.lower() == 'rss':
                    channel = root.find('channel')
                    if channel is not None:
                        for item in channel.findall('item'):
                            items.append(self.parse_rss_item(item))
                elif 'feed' in root.tag.lower():
                    for entry in root.findall('.//{http://www.w3.org/2005/Atom}entry'):
                        items.append(self.parse_atom_item(entry))
                
                # Apply max items limit
                max_items = feed_config.get("maxItems", 10)
                items = items[:max_items]
                
                result["success"] = True
                result["items"] = items
                
                print(f"    ✅ Success - {len(items)} items found")
                
        except Exception as e:
            result["error"] = str(e)
            print(f"    ❌ Error: {e}")
        
        result["processing_time"] = (datetime.now() - start_time).total_seconds()
        return result
    
    def parse_rss_item(self, item) -> Dict[str, Any]:
        """Parse an RSS item element"""
        title_elem = item.find('title')
        desc_elem = item.find('description')
        link_elem = item.find('link')
        date_elem = item.find('pubDate')
        
        return {
            "title": title_elem.text if title_elem is not None else "",
            "description": self.clean_html(desc_elem.text if desc_elem is not None else ""),
            "link": link_elem.text if link_elem is not None else "",
            "publication_date": date_elem.text if date_elem is not None else "",
            "category": self.categorize_content(title_elem.text if title_elem is not None else ""),
            "services": self.extract_services(title_elem.text if title_elem is not None else ""),
            "customer_action": self.has_customer_action(title_elem.text if title_elem is not None else ""),
            "breaking_changes": self.has_breaking_changes(title_elem.text if title_elem is not None else "")
        }
    
    def parse_atom_item(self, entry) -> Dict[str, Any]:
        """Parse an Atom entry element"""
        title_elem = entry.find('.//{http://www.w3.org/2005/Atom}title')
        summary_elem = entry.find('.//{http://www.w3.org/2005/Atom}summary')
        link_elem = entry.find('.//{http://www.w3.org/2005/Atom}link')
        date_elem = entry.find('.//{http://www.w3.org/2005/Atom}published')
        
        link = ""
        if link_elem is not None:
            link = link_elem.get('href', '')
        
        title_text = title_elem.text if title_elem is not None else ""
        
        return {
            "title": title_text,
            "description": self.clean_html(summary_elem.text if summary_elem is not None else ""),
            "link": link,
            "publication_date": date_elem.text if date_elem is not None else "",
            "category": self.categorize_content(title_text),
            "services": self.extract_services(title_text),
            "customer_action": self.has_customer_action(title_text),
            "breaking_changes": self.has_breaking_changes(title_text)
        }
    
    def clean_html(self, text: str) -> str:
        """Remove HTML tags from text"""
        import re
        if not text:
            return ""
        # Simple HTML tag removal
        clean_text = re.sub(r'<[^>]+>', '', text)
        return clean_text.strip()[:200]  # Limit to 200 chars
    
    def categorize_content(self, content: str) -> str:
        """Categorize content based on keywords"""
        content_lower = content.lower()
        
        if any(keyword in content_lower for keyword in ['general availability', 'ga ', 'generally available']):
            return 'GeneralAvailability'
        elif any(keyword in content_lower for keyword in ['preview', 'private preview', 'public preview']):
            return 'Preview'
        elif any(keyword in content_lower for keyword in ['retirement', 'retiring', 'deprecated', 'end of life']):
            return 'Retirement'
        elif any(keyword in content_lower for keyword in ['breaking change', 'breaking']):
            return 'BreakingChange'
        elif any(keyword in content_lower for keyword in ['security', 'vulnerability', 'patch']):
            return 'Security'
        elif any(keyword in content_lower for keyword in ['feature', 'enhancement', 'improvement']):
            return 'Feature'
        else:
            return 'Unknown'
    
    def extract_services(self, content: str) -> List[str]:
        """Extract Azure services mentioned in content"""
        content_lower = content.lower()
        services = []
        
        service_keywords = {
            'Azure Functions': ['functions', 'azure functions'],
            'Azure App Service': ['app service', 'web app'],
            'Azure Storage': ['storage', 'blob storage'],
            'Azure SQL': ['sql database', 'azure sql'],
            'Azure Kubernetes Service': ['aks', 'kubernetes'],
            'Azure AI': ['azure ai', 'cognitive services', 'openai'],
            'Azure Monitor': ['monitor', 'application insights']
        }
        
        for service_name, keywords in service_keywords.items():
            if any(keyword in content_lower for keyword in keywords):
                services.append(service_name)
        
        return services
    
    def has_customer_action(self, content: str) -> bool:
        """Check if customer action is required"""
        content_lower = content.lower()
        return any(keyword in content_lower for keyword in [
            'action required', 'customer action', 'you must', 'you need to', 'please update'
        ])
    
    def has_breaking_changes(self, content: str) -> bool:
        """Check if there are breaking changes"""
        content_lower = content.lower()
        return any(keyword in content_lower for keyword in [
            'breaking change', 'breaking', 'incompatible', 'not backwards compatible'
        ])
    
    async def test_all_feeds(self) -> Dict[str, Any]:
        """Test all configured RSS feeds"""
        print("🚀 Testing Azure RSS Feeds Configuration")
        print("=" * 60)
        
        feeds = self.config.get("feeds", [])
        enabled_feeds = [f for f in feeds if f.get("enabled", False)]
        
        print(f"Total feeds configured: {len(feeds)}")
        print(f"Enabled feeds: {len(enabled_feeds)}")
        print()
        
        results = []
        total_items = 0
        successful_feeds = 0
        
        for feed_config in enabled_feeds:
            result = await self.test_feed(feed_config)
            results.append(result)
            
            if result["success"]:
                successful_feeds += 1
                total_items += len(result["items"])
        
        # Summary statistics
        print("\n" + "=" * 60)
        print("📊 RSS FEED TEST SUMMARY")
        print("=" * 60)
        
        print(f"Feeds tested: {len(enabled_feeds)}")
        print(f"Successful: {successful_feeds}")
        print(f"Failed: {len(enabled_feeds) - successful_feeds}")
        print(f"Total items found: {total_items}")
        
        if successful_feeds > 0:
            avg_processing_time = sum(r["processing_time"] for r in results if r["success"]) / successful_feeds
            print(f"Average processing time: {avg_processing_time:.2f}s")
        
        # Category breakdown
        all_items = []
        for result in results:
            if result["success"]:
                all_items.extend(result["items"])
        
        if all_items:
            print("\n📋 Content Analysis:")
            
            # Categories
            categories = {}
            for item in all_items:
                cat = item.get("category", "Unknown")
                categories[cat] = categories.get(cat, 0) + 1
            
            print("  Categories:")
            for cat, count in sorted(categories.items(), key=lambda x: x[1], reverse=True):
                print(f"    {cat}: {count}")
            
            # Services
            all_services = []
            for item in all_items:
                all_services.extend(item.get("services", []))
            
            if all_services:
                service_counts = {}
                for service in all_services:
                    service_counts[service] = service_counts.get(service, 0) + 1
                
                print("  Top Services:")
                for service, count in sorted(service_counts.items(), key=lambda x: x[1], reverse=True)[:5]:
                    print(f"    {service}: {count}")
            
            # Action required
            action_required = sum(1 for item in all_items if item.get("customer_action", False))
            breaking_changes = sum(1 for item in all_items if item.get("breaking_changes", False))
            
            print(f"  Customer action required: {action_required}")
            print(f"  Breaking changes: {breaking_changes}")
        
        # Sample updates
        print("\n📄 Sample Updates:")
        sample_count = 0
        for result in results:
            if result["success"] and result["items"] and sample_count < 5:
                feed_name = result["name"]
                for item in result["items"][:2]:  # Show 2 items per successful feed
                    if sample_count >= 5:
                        break
                    title = item.get("title", "No title")
                    category = item.get("category", "Unknown")
                    print(f"  {sample_count + 1}. [{feed_name}] {title[:60]}...")
                    print(f"     Category: {category}")
                    if item.get("services"):
                        print(f"     Services: {', '.join(item['services'][:3])}")
                    sample_count += 1
                    print()
        
        # Failed feeds
        failed_feeds = [r for r in results if not r["success"]]
        if failed_feeds:
            print("❌ Failed Feeds:")
            for failed in failed_feeds:
                print(f"  {failed['name']}: {failed.get('error', 'Unknown error')}")
        
        print(f"\nTest completed at: {datetime.now().strftime('%Y-%m-%d %H:%M:%S')}")
        
        success_rate = (successful_feeds / len(enabled_feeds) * 100) if enabled_feeds else 0
        if success_rate >= 80:
            print(f"🎉 Success rate: {success_rate:.1f}% - RSS feeds are working well!")
            return {"overall_success": True, "results": results}
        else:
            print(f"⚠️  Success rate: {success_rate:.1f}% - Some feeds need attention")
            return {"overall_success": False, "results": results}

async def main():
    """Main test execution"""
    async with DirectRssTester() as tester:
        result = await tester.test_all_feeds()
        
        # Exit with appropriate code
        exit_code = 0 if result["overall_success"] else 1
        exit(exit_code)

if __name__ == "__main__":
    asyncio.run(main())