#!/usr/bin/env python3
"""
Azure Updates PowerPoint Generator - RSS Feed Testing Script

This script tests the RSS feed functionality and validates the import responses
to ensure the solution works correctly with all configured feeds.
"""

import asyncio
import aiohttp
import json
import sys
import time
from datetime import datetime
from typing import Dict, List, Any

class RssFeedTester:
    def __init__(self, base_url: str = "http://localhost:7071"):
        self.base_url = base_url
        self.session = None
        
    async def __aenter__(self):
        self.session = aiohttp.ClientSession()
        return self
        
    async def __aexit__(self, exc_type, exc_val, exc_tb):
        if self.session:
            await self.session.close()
    
    async def test_feed_configuration(self) -> Dict[str, Any]:
        """Test getting the RSS feed configuration"""
        print("🔧 Testing RSS feed configuration...")
        
        try:
            async with self.session.get(f"{self.base_url}/api/GetFeedConfiguration") as response:
                if response.status == 200:
                    config = await response.json()
                    print(f"✅ Configuration loaded successfully")
                    print(f"   Total feeds: {len(config.get('feeds', []))}")
                    print(f"   Enabled feeds: {sum(1 for f in config.get('feeds', []) if f.get('enabled', False))}")
                    return {"success": True, "config": config}
                else:
                    error_text = await response.text()
                    print(f"❌ Configuration test failed: {response.status} - {error_text}")
                    return {"success": False, "error": f"HTTP {response.status}"}
        except Exception as e:
            print(f"❌ Configuration test error: {e}")
            return {"success": False, "error": str(e)}
    
    async def test_all_feeds(self) -> Dict[str, Any]:
        """Test all RSS feeds for connectivity and parsing"""
        print("\n📡 Testing RSS feed connectivity and parsing...")
        
        try:
            async with self.session.get(f"{self.base_url}/api/TestRssFeeds") as response:
                if response.status == 200:
                    result = await response.json()
                    
                    if result.get("success"):
                        summary = result.get("summary", {})
                        feed_tests = result.get("feedTests", [])
                        feed_data = result.get("feedData", [])
                        
                        print(f"✅ RSS feed test completed")
                        print(f"   Working feeds: {summary.get('workingFeeds', 0)}/{summary.get('totalFeeds', 0)}")
                        print(f"   Total updates found: {summary.get('totalUpdatesFound', 0)}")
                        print(f"   Average processing time: {summary.get('averageProcessingTimeMs', 0):.1f}ms")
                        
                        # Show individual feed results
                        print("\n   Feed Details:")
                        for feed_test in feed_tests:
                            status = "✅ Working" if feed_test.get("isWorking") else "❌ Failed"
                            enabled = "Enabled" if feed_test.get("enabled") else "Disabled"
                            print(f"     {feed_test.get('feedName', 'Unknown')}: {status} ({enabled})")
                        
                        # Show sample updates
                        print("\n   Sample Updates:")
                        for i, feed in enumerate(feed_data[:3]):  # Show first 3 feeds
                            if feed.get("success") and feed.get("sampleUpdates"):
                                print(f"     From {feed.get('feedName', 'Unknown')}:")
                                for update in feed.get("sampleUpdates", [])[:2]:  # Show 2 updates per feed
                                    print(f"       - {update.get('title', 'No title')}")
                                    print(f"         Priority: {update.get('priority')}, Category: {update.get('category')}")
                        
                        return {"success": True, "result": result}
                    else:
                        print(f"❌ RSS feed test failed")
                        return {"success": False, "result": result}
                else:
                    error_text = await response.text()
                    print(f"❌ RSS feed test failed: {response.status} - {error_text}")
                    return {"success": False, "error": f"HTTP {response.status}"}
        except Exception as e:
            print(f"❌ RSS feed test error: {e}")
            return {"success": False, "error": str(e)}
    
    async def test_import_updates(self, max_updates: int = 20, days_lookback: int = 7) -> Dict[str, Any]:
        """Test importing latest updates from all feeds"""
        print(f"\n📥 Testing update import (max: {max_updates}, lookback: {days_lookback} days)...")
        
        try:
            url = f"{self.base_url}/api/ImportLatestUpdates?maxUpdates={max_updates}&daysLookback={days_lookback}"
            async with self.session.get(url) as response:
                if response.status == 200:
                    result = await response.json()
                    
                    if result.get("success"):
                        total_updates = result.get("totalUpdates", 0)
                        category_summary = result.get("categorySummary", [])
                        priority_summary = result.get("prioritySummary", [])
                        service_summary = result.get("serviceSummary", [])
                        action_required = result.get("actionRequiredCount", 0)
                        breaking_changes = result.get("breakingChangesCount", 0)
                        
                        print(f"✅ Import test completed")
                        print(f"   Total updates imported: {total_updates}")
                        print(f"   Action required: {action_required}")
                        print(f"   Breaking changes: {breaking_changes}")
                        
                        # Show category breakdown
                        if category_summary:
                            print("\n   By Category:")
                            for cat in category_summary:
                                print(f"     {cat.get('category', 'Unknown')}: {cat.get('count', 0)}")
                        
                        # Show priority breakdown
                        if priority_summary:
                            print("\n   By Priority:")
                            for pri in priority_summary:
                                print(f"     {pri.get('priority', 'Unknown')}: {pri.get('count', 0)}")
                        
                        # Show top services
                        if service_summary:
                            print("\n   Top Services:")
                            for svc in service_summary[:5]:
                                print(f"     {svc.get('service', 'Unknown')}: {svc.get('count', 0)} updates")
                        
                        # Show sample updates
                        updates = result.get("updates", [])
                        if updates:
                            print("\n   Sample Updates:")
                            for update in updates[:3]:
                                print(f"     - {update.get('title', 'No title')}")
                                print(f"       Source: {update.get('source', 'Unknown')}")
                                print(f"       Priority: {update.get('priority')}, Category: {update.get('category')}")
                                if update.get('services'):
                                    print(f"       Services: {', '.join(update.get('services', [])[:3])}")
                                print()
                        
                        return {"success": True, "result": result}
                    else:
                        print(f"❌ Import test failed")
                        return {"success": False, "result": result}
                else:
                    error_text = await response.text()
                    print(f"❌ Import test failed: {response.status} - {error_text}")
                    return {"success": False, "error": f"HTTP {response.status}"}
        except Exception as e:
            print(f"❌ Import test error: {e}")
            return {"success": False, "error": str(e)}
    
    async def validate_data_quality(self, updates: List[Dict[str, Any]]) -> Dict[str, Any]:
        """Validate the quality and completeness of imported data"""
        print("\n🔍 Validating data quality...")
        
        if not updates:
            print("❌ No updates to validate")
            return {"success": False, "error": "No updates provided"}
        
        issues = []
        stats = {
            "total": len(updates),
            "with_titles": 0,
            "with_descriptions": 0,
            "with_links": 0,
            "with_services": 0,
            "with_dates": 0,
            "customer_action": 0,
            "breaking_changes": 0
        }
        
        for update in updates:
            # Check required fields
            if update.get("title"):
                stats["with_titles"] += 1
            else:
                issues.append(f"Update {update.get('id', 'unknown')} missing title")
            
            if update.get("description"):
                stats["with_descriptions"] += 1
            else:
                issues.append(f"Update {update.get('id', 'unknown')} missing description")
            
            if update.get("link"):
                stats["with_links"] += 1
            
            if update.get("services"):
                stats["with_services"] += 1
            
            if update.get("publicationDate"):
                stats["with_dates"] += 1
            
            if update.get("customerActionRequired"):
                stats["customer_action"] += 1
            
            if update.get("breakingChanges"):
                stats["breaking_changes"] += 1
        
        # Calculate percentages
        total = stats["total"]
        completeness = {
            "titles": (stats["with_titles"] / total * 100) if total > 0 else 0,
            "descriptions": (stats["with_descriptions"] / total * 100) if total > 0 else 0,
            "links": (stats["with_links"] / total * 100) if total > 0 else 0,
            "services": (stats["with_services"] / total * 100) if total > 0 else 0,
            "dates": (stats["with_dates"] / total * 100) if total > 0 else 0
        }
        
        print(f"✅ Data quality validation completed")
        print(f"   Total updates analyzed: {total}")
        print(f"   Completeness scores:")
        print(f"     Titles: {completeness['titles']:.1f}%")
        print(f"     Descriptions: {completeness['descriptions']:.1f}%")
        print(f"     Links: {completeness['links']:.1f}%")
        print(f"     Services: {completeness['services']:.1f}%")
        print(f"     Dates: {completeness['dates']:.1f}%")
        print(f"   Customer action required: {stats['customer_action']}")
        print(f"   Breaking changes: {stats['breaking_changes']}")
        
        if issues:
            print(f"\n⚠️  Data quality issues found: {len(issues)}")
            for issue in issues[:5]:  # Show first 5 issues
                print(f"     - {issue}")
            if len(issues) > 5:
                print(f"     ... and {len(issues) - 5} more")
        
        return {
            "success": True,
            "stats": stats,
            "completeness": completeness,
            "issues": issues,
            "quality_score": sum(completeness.values()) / len(completeness)
        }

async def main():
    """Main test execution"""
    print("🚀 Azure Updates PowerPoint Generator - RSS Feed Testing")
    print("=" * 60)
    
    # Check if Azure Functions is running
    tester_url = "http://localhost:7071"
    if len(sys.argv) > 1:
        tester_url = sys.argv[1]
    
    print(f"Testing against: {tester_url}")
    print(f"Test started at: {datetime.now().strftime('%Y-%m-%d %H:%M:%S')}")
    print()
    
    async with RssFeedTester(tester_url) as tester:
        # Test 1: Configuration
        config_result = await tester.test_feed_configuration()
        
        # Test 2: Feed connectivity and parsing
        feed_result = await tester.test_all_feeds()
        
        # Test 3: Import updates
        import_result = await tester.test_import_updates(max_updates=25, days_lookback=14)
        
        # Test 4: Data quality validation
        quality_result = {"success": False}
        if import_result.get("success"):
            updates = import_result.get("result", {}).get("updates", [])
            quality_result = await tester.validate_data_quality(updates)
        
        # Summary
        print("\n" + "=" * 60)
        print("📊 TEST SUMMARY")
        print("=" * 60)
        
        tests = [
            ("Configuration", config_result.get("success", False)),
            ("Feed Connectivity", feed_result.get("success", False)),
            ("Update Import", import_result.get("success", False)),
            ("Data Quality", quality_result.get("success", False))
        ]
        
        passed = sum(1 for _, success in tests if success)
        total = len(tests)
        
        for test_name, success in tests:
            status = "✅ PASS" if success else "❌ FAIL"
            print(f"{test_name:<20} {status}")
        
        print(f"\nOverall: {passed}/{total} tests passed")
        
        if passed == total:
            print("🎉 All tests passed! RSS feed functionality is working correctly.")
        else:
            print(f"⚠️  {total - passed} test(s) failed. Please check the issues above.")
        
        # Quality score
        if quality_result.get("success"):
            quality_score = quality_result.get("quality_score", 0)
            print(f"📈 Data Quality Score: {quality_score:.1f}/100")
        
        print(f"\nTest completed at: {datetime.now().strftime('%Y-%m-%d %H:%M:%S')}")
        
        # Return appropriate exit code
        sys.exit(0 if passed == total else 1)

if __name__ == "__main__":
    asyncio.run(main())