"""
Azure Updates PowerPoint Generator - Main Application

This is the main orchestration script that coordinates the RSS parsing,
content enrichment, and PowerPoint generation workflow.
"""

import asyncio
import os
import sys
import logging
from datetime import datetime, timedelta
from typing import List, Optional
import json
from pathlib import Path

# Add src directory to path for imports
sys.path.append(str(Path(__file__).parent))

from parsers.rss_parser import AzureRSSParser, UpdatePriority, UpdateCategory
from ai.content_enricher import ContentEnrichmentService, ResearchContext
from generators.powerpoint_generator import PowerPointGenerator

# Configure logging
logging.basicConfig(
    level=logging.INFO,
    format='%(asctime)s - %(name)s - %(levelname)s - %(message)s',
    handlers=[
        logging.FileHandler('azure_updates.log'),
        logging.StreamHandler(sys.stdout)
    ]
)
logger = logging.getLogger(__name__)

class AzureUpdatesOrchestrator:
    """Main orchestrator for the Azure Updates solution"""
    
    def __init__(self):
        """Initialize the orchestrator with all required services"""
        self.rss_parser = None
        self.content_enricher = None
        self.powerpoint_generator = None
        self.config = self._load_configuration()
        
        logger.info("Azure Updates Orchestrator initialized")
    
    def _load_configuration(self) -> dict:
        """Load configuration from environment variables"""
        config = {
            # Azure OpenAI Configuration
            "azure_openai_endpoint": os.getenv("AZURE_OPENAI_ENDPOINT"),
            "azure_openai_key": os.getenv("AZURE_OPENAI_KEY"),
            "azure_openai_deployment": os.getenv("AZURE_OPENAI_DEPLOYMENT", "gpt-4o"),
            
            # Microsoft Graph Configuration
            "graph_client_id": os.getenv("GRAPH_CLIENT_ID"),
            "graph_client_secret": os.getenv("GRAPH_CLIENT_SECRET"),
            "graph_tenant_id": os.getenv("GRAPH_TENANT_ID"),
            
            # SharePoint Configuration
            "sharepoint_site_id": os.getenv("SHAREPOINT_SITE_ID"),
            "sharepoint_drive_id": os.getenv("SHAREPOINT_DRIVE_ID"),
            
            # Application Configuration
            "max_updates_per_run": int(os.getenv("MAX_UPDATES_PER_RUN", "10")),
            "presentation_templates": os.getenv("PRESENTATION_TEMPLATES", "azure_default,customer_facing,technical_deep_dive").split(","),
            "audience_types": os.getenv("AUDIENCE_TYPES", "executive,technical,customer_facing").split(","),
            "output_directory": os.getenv("OUTPUT_DIRECTORY", "./output"),
            
            # Filtering Configuration
            "include_categories": os.getenv("INCLUDE_CATEGORIES", "").split(",") if os.getenv("INCLUDE_CATEGORIES") else [],
            "exclude_categories": os.getenv("EXCLUDE_CATEGORIES", "").split(",") if os.getenv("EXCLUDE_CATEGORIES") else [],
            "min_priority": os.getenv("MIN_PRIORITY", "Low"),
            "days_lookback": int(os.getenv("DAYS_LOOKBACK", "7")),
            
            # Feature Flags
            "enable_ai_enrichment": os.getenv("ENABLE_AI_ENRICHMENT", "true").lower() == "true",
            "enable_sharepoint_upload": os.getenv("ENABLE_SHAREPOINT_UPLOAD", "false").lower() == "true",
            "enable_email_notifications": os.getenv("ENABLE_EMAIL_NOTIFICATIONS", "false").lower() == "true",
        }
        
        # Validate required configuration
        required_fields = ["azure_openai_endpoint", "azure_openai_key"]
        missing_fields = [field for field in required_fields if not config.get(field)]
        
        if missing_fields and config["enable_ai_enrichment"]:
            logger.warning(f"Missing required configuration: {missing_fields}. AI enrichment will be disabled.")
            config["enable_ai_enrichment"] = False
        
        return config
    
    async def initialize_services(self):
        """Initialize all required services"""
        logger.info("Initializing services...")
        
        # Initialize RSS parser
        self.rss_parser = AzureRSSParser()
        
        # Initialize content enricher if enabled
        if self.config["enable_ai_enrichment"]:
            self.content_enricher = ContentEnrichmentService(
                azure_openai_endpoint=self.config["azure_openai_endpoint"],
                azure_openai_key=self.config["azure_openai_key"],
                deployment_name=self.config["azure_openai_deployment"]
            )
            logger.info("AI content enrichment enabled")
        else:
            logger.info("AI content enrichment disabled")
        
        # Initialize PowerPoint generator
        self.powerpoint_generator = PowerPointGenerator(
            sharepoint_site_id=self.config.get("sharepoint_site_id"),
            storage_drive_id=self.config.get("sharepoint_drive_id")
        )
        
        logger.info("All services initialized successfully")
    
    async def fetch_and_filter_updates(self) -> List:
        """Fetch and filter Azure updates based on configuration"""
        logger.info("Fetching Azure updates...")
        
        async with self.rss_parser as parser:
            # Fetch latest updates
            all_updates = await parser.get_latest_updates(
                limit=self.config["max_updates_per_run"] * 2  # Fetch more for filtering
            )
            
            logger.info(f"Fetched {len(all_updates)} updates from RSS feed")
            
            # Apply date filter
            cutoff_date = datetime.utcnow() - timedelta(days=self.config["days_lookback"])
            recent_updates = [u for u in all_updates if u.publication_date >= cutoff_date]
            
            # Apply category filters
            if self.config["include_categories"]:
                include_cats = [UpdateCategory(cat) for cat in self.config["include_categories"] if cat]
                recent_updates = [u for u in recent_updates if u.category in include_cats]
            
            if self.config["exclude_categories"]:
                exclude_cats = [UpdateCategory(cat) for cat in self.config["exclude_categories"] if cat]
                recent_updates = [u for u in recent_updates if u.category not in exclude_cats]
            
            # Apply priority filter
            min_priority = UpdatePriority(self.config["min_priority"])
            priority_order = [UpdatePriority.CRITICAL, UpdatePriority.HIGH, UpdatePriority.MEDIUM, UpdatePriority.LOW]
            min_index = priority_order.index(min_priority)
            
            filtered_updates = [u for u in recent_updates if priority_order.index(u.priority) <= min_index]
            
            # Limit to max updates per run
            final_updates = filtered_updates[:self.config["max_updates_per_run"]]
            
            logger.info(f"Filtered to {len(final_updates)} relevant updates")
            
            return final_updates
    
    async def enrich_content(self, azure_updates: List) -> List:
        """Enrich update content using AI"""
        if not self.config["enable_ai_enrichment"] or not self.content_enricher:
            logger.info("Skipping content enrichment (disabled)")
            return [None] * len(azure_updates)
        
        logger.info(f"Enriching content for {len(azure_updates)} updates...")
        
        try:
            enriched_content = await self.content_enricher.batch_enrich_updates(azure_updates)
            logger.info(f"Successfully enriched {len(enriched_content)} updates")
            
            # Pad with None if some failed
            while len(enriched_content) < len(azure_updates):
                enriched_content.append(None)
            
            return enriched_content
            
        except Exception as e:
            logger.error(f"Content enrichment failed: {e}")
            return [None] * len(azure_updates)
    
    async def generate_presentations(self, azure_updates: List, enriched_content: List) -> List:
        """Generate PowerPoint presentations for different audiences"""
        if not azure_updates:
            logger.warning("No updates to generate presentations for")
            return []
        
        logger.info(f"Generating presentations for {len(azure_updates)} updates...")
        
        presentations = []
        
        # Generate presentation for each template/audience combination
        for template in self.config["presentation_templates"]:
            for audience in self.config["audience_types"]:
                try:
                    logger.info(f"Generating {template} presentation for {audience} audience")
                    
                    metadata = await self.powerpoint_generator.generate_presentation(
                        enriched_content=enriched_content,
                        azure_updates=azure_updates,
                        template_name=template,
                        audience_type=audience
                    )
                    
                    presentations.append(metadata)
                    logger.info(f"Generated presentation: {metadata.title}")
                    
                except Exception as e:
                    logger.error(f"Failed to generate {template}/{audience} presentation: {e}")
                    continue
        
        logger.info(f"Generated {len(presentations)} presentations total")
        return presentations
    
    async def save_outputs(self, azure_updates: List, enriched_content: List, presentations: List):
        """Save all outputs to local files"""
        output_dir = Path(self.config["output_directory"])
        output_dir.mkdir(exist_ok=True)
        
        timestamp = datetime.utcnow().strftime("%Y%m%d_%H%M%S")
        
        # Save raw updates data
        updates_file = output_dir / f"updates_{timestamp}.json"
        with open(updates_file, 'w', encoding='utf-8') as f:
            json.dump([{
                "id": u.id,
                "title": u.title,
                "description": u.description,
                "category": u.category.value,
                "priority": u.priority.value,
                "services": u.services,
                "publication_date": u.publication_date.isoformat(),
                "customer_action_required": u.customer_action_required,
                "breaking_changes": u.breaking_changes
            } for u in azure_updates], f, indent=2)
        
        logger.info(f"Saved updates data to {updates_file}")
        
        # Save enriched content if available
        if enriched_content and any(enriched_content):
            enriched_file = output_dir / f"enriched_content_{timestamp}.json"
            enriched_data = []
            
            for enriched in enriched_content:
                if enriched:
                    data = {
                        "update_id": enriched.update_id,
                        "executive_summary": enriched.executive_summary,
                        "technical_details": enriched.technical_details,
                        "business_impact": enriched.business_impact,
                        "customer_action_items": enriched.customer_action_items,
                        "content_quality_score": enriched.content_quality_score
                    }
                    enriched_data.append(data)
            
            with open(enriched_file, 'w', encoding='utf-8') as f:
                json.dump(enriched_data, f, indent=2)
            
            logger.info(f"Saved enriched content to {enriched_file}")
        
        # Save presentation metadata
        if presentations:
            presentations_file = output_dir / f"presentations_{timestamp}.json"
            presentations_data = []
            
            for pres in presentations:
                data = {
                    "presentation_id": pres.presentation_id,
                    "title": pres.title,
                    "created_date": pres.created_date.isoformat(),
                    "slide_count": pres.slide_count,
                    "template_used": pres.template_used,
                    "audience_type": pres.audience_type,
                    "update_ids": pres.update_ids
                }
                presentations_data.append(data)
            
            with open(presentations_file, 'w', encoding='utf-8') as f:
                json.dump(presentations_data, f, indent=2)
            
            logger.info(f"Saved presentation metadata to {presentations_file}")
        
        # Create summary report
        summary_file = output_dir / f"summary_{timestamp}.md"
        with open(summary_file, 'w', encoding='utf-8') as f:
            f.write(f"# Azure Updates Summary - {datetime.utcnow().strftime('%Y-%m-%d %H:%M:%S')}\n\n")
            f.write(f"## Overview\n")
            f.write(f"- **Updates Processed**: {len(azure_updates)}\n")
            f.write(f"- **Content Enriched**: {len([e for e in enriched_content if e])}\n")
            f.write(f"- **Presentations Generated**: {len(presentations)}\n\n")
            
            if azure_updates:
                f.write(f"## Updates Summary\n")
                for update in azure_updates:
                    f.write(f"### {update.title}\n")
                    f.write(f"- **Category**: {update.category.value}\n")
                    f.write(f"- **Priority**: {update.priority.value}\n")
                    f.write(f"- **Services**: {', '.join(update.services) if update.services else 'None'}\n")
                    f.write(f"- **Action Required**: {'Yes' if update.customer_action_required else 'No'}\n")
                    f.write(f"- **Breaking Changes**: {'Yes' if update.breaking_changes else 'No'}\n\n")
            
            if presentations:
                f.write(f"## Generated Presentations\n")
                for pres in presentations:
                    f.write(f"- **{pres.title}** ({pres.template_used}/{pres.audience_type}) - {pres.slide_count} slides\n")
        
        logger.info(f"Saved summary report to {summary_file}")
    
    async def run_full_pipeline(self):
        """Run the complete Azure Updates pipeline"""
        try:
            logger.info("Starting Azure Updates pipeline execution")
            start_time = datetime.utcnow()
            
            # Initialize services
            await self.initialize_services()
            
            # Fetch and filter updates
            azure_updates = await self.fetch_and_filter_updates()
            
            if not azure_updates:
                logger.warning("No updates found matching criteria")
                return
            
            # Enrich content with AI
            enriched_content = await self.enrich_content(azure_updates)
            
            # Generate presentations
            presentations = await self.generate_presentations(azure_updates, enriched_content)
            
            # Save all outputs
            await self.save_outputs(azure_updates, enriched_content, presentations)
            
            # Log execution summary
            execution_time = datetime.utcnow() - start_time
            logger.info(f"Pipeline execution completed successfully in {execution_time}")
            logger.info(f"Processed {len(azure_updates)} updates, generated {len(presentations)} presentations")
            
        except Exception as e:
            logger.error(f"Pipeline execution failed: {e}")
            raise

async def main():
    """Main entry point"""
    orchestrator = AzureUpdatesOrchestrator()
    await orchestrator.run_full_pipeline()

if __name__ == "__main__":
    asyncio.run(main())