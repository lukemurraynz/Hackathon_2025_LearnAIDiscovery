"""
Test the RSS parser functionality in a simple demo
"""

import asyncio
import sys
from pathlib import Path

# Add src to path
sys.path.append(str(Path(__file__).parent / "src"))

from parsers.rss_parser import AzureRSSParser, UpdatePriority, UpdateCategory

async def demo_rss_parser():
    """Demo the RSS parser functionality"""
    print("🚀 Azure Updates RSS Parser Demo")
    print("=" * 50)
    
    try:
        # Create parser instance
        async with AzureRSSParser() as parser:
            print("📡 Fetching latest Azure updates...")
            
            # Get latest updates
            updates = await parser.get_latest_updates(limit=5)
            
            print(f"✅ Found {len(updates)} updates\n")
            
            # Display updates
            for i, update in enumerate(updates, 1):
                print(f"📋 Update #{i}")
                print(f"   Title: {update.title}")
                print(f"   Category: {update.category.value}")
                print(f"   Priority: {update.priority.value}")
                print(f"   Published: {update.publication_date.strftime('%Y-%m-%d %H:%M')}")
                print(f"   Services: {', '.join(update.services) if update.services else 'None detected'}")
                print(f"   Action Required: {'Yes' if update.customer_action_required else 'No'}")
                print(f"   Breaking Changes: {'Yes' if update.breaking_changes else 'No'}")
                print(f"   Link: {update.link}")
                print()
            
            # Filter for high-priority updates
            high_priority_updates = parser.filter_updates(
                updates, 
                priority=[UpdatePriority.CRITICAL, UpdatePriority.HIGH]
            )
            
            if high_priority_updates:
                print(f"🔥 High-Priority Updates ({len(high_priority_updates)}):")
                for update in high_priority_updates:
                    print(f"   • {update.title} ({update.priority.value})")
                print()
            
            # Filter for updates requiring customer action
            action_required_updates = parser.filter_updates(
                updates, 
                customer_action_required=True
            )
            
            if action_required_updates:
                print(f"⚠️  Updates Requiring Action ({len(action_required_updates)}):")
                for update in action_required_updates:
                    print(f"   • {update.title}")
                print()
            
            # Show category distribution
            categories = {}
            for update in updates:
                cat = update.category.value
                categories[cat] = categories.get(cat, 0) + 1
            
            print("📊 Category Distribution:")
            for category, count in categories.items():
                print(f"   {category}: {count}")
            print()
            
            print("✨ Demo completed successfully!")
            
    except Exception as e:
        print(f"❌ Error: {e}")
        return False
    
    return True

if __name__ == "__main__":
    success = asyncio.run(demo_rss_parser())
    sys.exit(0 if success else 1)