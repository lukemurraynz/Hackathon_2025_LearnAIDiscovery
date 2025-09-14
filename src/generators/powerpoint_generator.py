"""
PowerPoint Presentation Generator

This module creates professional PowerPoint presentations using Microsoft Graph API
and Microsoft-branded templates.
"""

import asyncio
import json
import base64
import io
from typing import List, Dict, Optional, Any, Tuple
from dataclasses import dataclass
import logging
from datetime import datetime
import tempfile
import os

# Microsoft Graph SDK imports (these would be actual imports in a real implementation)
try:
    from msgraph import GraphServiceClient
    from msgraph.generated.models.presentation import Presentation
    from msgraph.generated.models.slide import Slide
    from azure.identity import DefaultAzureCredential
except ImportError:
    # Fallback for development/testing
    class GraphServiceClient:
        def __init__(self, credentials, scopes):
            pass
    
    class DefaultAzureCredential:
        pass

# Configure logging
logging.basicConfig(level=logging.INFO)
logger = logging.getLogger(__name__)

@dataclass
class SlideContent:
    """Data class for slide content"""
    title: str
    content_type: str  # 'title', 'overview', 'details', 'impact', 'timeline', 'action', 'qa'
    bullet_points: List[str]
    speaker_notes: str
    chart_data: Optional[Dict[str, Any]] = None
    image_url: Optional[str] = None
    layout_type: str = "content"  # 'title', 'content', 'two_column', 'chart', 'image'

@dataclass
class PresentationMetadata:
    """Metadata for generated presentations"""
    presentation_id: str
    title: str
    created_date: datetime
    update_ids: List[str]
    slide_count: int
    template_used: str
    audience_type: str
    file_size_bytes: Optional[int] = None
    sharepoint_url: Optional[str] = None
    download_url: Optional[str] = None

class MicrosoftBrandedTemplates:
    """Microsoft-branded PowerPoint templates and styling"""
    
    @staticmethod
    def get_template_config(template_name: str = "azure_default") -> Dict[str, Any]:
        """Get template configuration"""
        templates = {
            "azure_default": {
                "name": "Azure Default Template",
                "theme_colors": {
                    "primary": "#0078D4",      # Microsoft Blue
                    "secondary": "#106EBE",    # Dark Blue
                    "accent": "#00BCF2",       # Light Blue
                    "success": "#107C10",      # Green
                    "warning": "#FF8C00",      # Orange
                    "danger": "#D13438",       # Red
                    "dark": "#323130",         # Gray 90
                    "light": "#F3F2F1"         # Gray 10
                },
                "fonts": {
                    "heading": "Segoe UI",
                    "body": "Segoe UI",
                    "monospace": "Consolas"
                },
                "layouts": {
                    "title_slide": {
                        "background": "gradient_blue",
                        "logo_position": "top_right",
                        "title_size": 44,
                        "subtitle_size": 24
                    },
                    "content_slide": {
                        "background": "white",
                        "header_color": "#0078D4",
                        "title_size": 32,
                        "body_size": 18
                    },
                    "section_break": {
                        "background": "gradient_blue",
                        "title_color": "white",
                        "title_size": 36
                    }
                }
            },
            "executive_summary": {
                "name": "Executive Summary Template",
                "focus": "high_level_overview",
                "slide_limit": 10,
                "content_density": "low"
            },
            "technical_deep_dive": {
                "name": "Technical Deep Dive Template",
                "focus": "detailed_technical",
                "slide_limit": 25,
                "content_density": "high"
            },
            "customer_facing": {
                "name": "Customer Facing Template",
                "focus": "business_value",
                "slide_limit": 15,
                "content_density": "medium"
            }
        }
        
        return templates.get(template_name, templates["azure_default"])

class PowerPointGenerator:
    """Service for generating PowerPoint presentations"""
    
    def __init__(self, 
                 graph_client: Optional[GraphServiceClient] = None,
                 sharepoint_site_id: Optional[str] = None,
                 storage_drive_id: Optional[str] = None):
        """Initialize the PowerPoint generator"""
        self.graph_client = graph_client
        self.sharepoint_site_id = sharepoint_site_id
        self.storage_drive_id = storage_drive_id
        self.templates = MicrosoftBrandedTemplates()
        
    async def generate_presentation(self, 
                                  enriched_content,
                                  azure_updates: List,
                                  template_name: str = "azure_default",
                                  audience_type: str = "technical") -> PresentationMetadata:
        """Generate a complete PowerPoint presentation"""
        try:
            logger.info(f"Generating presentation for {len(azure_updates)} updates")
            
            # Create presentation structure
            slides = await self._create_slide_structure(enriched_content, azure_updates, audience_type)
            
            # Generate presentation content
            presentation_title = self._generate_presentation_title(azure_updates)
            
            # Create the PowerPoint file
            if self.graph_client:
                presentation_data = await self._create_graph_presentation(
                    presentation_title, slides, template_name
                )
            else:
                # Fallback to local generation for development
                presentation_data = await self._create_local_presentation(
                    presentation_title, slides, template_name
                )
            
            # Generate metadata
            metadata = PresentationMetadata(
                presentation_id=self._generate_presentation_id(),
                title=presentation_title,
                created_date=datetime.utcnow(),
                update_ids=[update.id for update in azure_updates],
                slide_count=len(slides),
                template_used=template_name,
                audience_type=audience_type,
                file_size_bytes=len(presentation_data) if isinstance(presentation_data, bytes) else None
            )
            
            # Upload to SharePoint if configured
            if self.sharepoint_site_id and self.graph_client:
                metadata.sharepoint_url = await self._upload_to_sharepoint(
                    presentation_data, metadata
                )
            
            logger.info(f"Successfully generated presentation: {metadata.title}")
            return metadata
            
        except Exception as e:
            logger.error(f"Failed to generate presentation: {e}")
            raise
    
    async def _create_slide_structure(self, 
                                    enriched_content, 
                                    azure_updates: List,
                                    audience_type: str) -> List[SlideContent]:
        """Create the slide structure based on content and audience"""
        slides = []
        
        # Title slide
        slides.append(self._create_title_slide(azure_updates))
        
        # Executive summary (for all audiences)
        slides.append(self._create_executive_summary_slide(enriched_content, azure_updates))
        
        # Agenda slide
        slides.append(self._create_agenda_slide(azure_updates))
        
        # Individual update slides
        for i, (update, enriched) in enumerate(zip(azure_updates, enriched_content)):
            # Section break for major updates
            if update.priority.value in ["Critical", "High"]:
                slides.append(self._create_section_break_slide(update))
            
            # Update overview
            slides.append(self._create_update_overview_slide(update, enriched))
            
            # Detailed content based on audience type
            if audience_type in ["technical", "detailed"]:
                slides.extend(self._create_technical_slides(update, enriched))
            
            # Business impact (for executive and customer-facing)
            if audience_type in ["executive", "customer_facing", "mixed"]:
                slides.append(self._create_business_impact_slide(update, enriched))
            
            # Action items
            if enriched.customer_action_items:
                slides.append(self._create_action_items_slide(update, enriched))
        
        # Summary and next steps
        slides.append(self._create_summary_slide(azure_updates, enriched_content))
        slides.append(self._create_next_steps_slide(enriched_content))
        
        # Q&A slide
        slides.append(self._create_qa_slide(enriched_content))
        
        return slides
    
    def _create_title_slide(self, azure_updates: List) -> SlideContent:
        """Create the title slide"""
        title = self._generate_presentation_title(azure_updates)
        date_str = datetime.utcnow().strftime("%B %Y")
        
        return SlideContent(
            title=title,
            content_type="title",
            bullet_points=[
                f"Azure Updates Summary - {date_str}",
                f"Covering {len(azure_updates)} key updates",
                "Microsoft Azure"
            ],
            speaker_notes="Welcome to the Azure Updates presentation. This covers the most important recent updates to Microsoft Azure services.",
            layout_type="title"
        )
    
    def _create_executive_summary_slide(self, enriched_content: List, azure_updates: List) -> SlideContent:
        """Create executive summary slide"""
        # Aggregate key insights from all enriched content
        key_points = []
        
        critical_updates = [u for u in azure_updates if u.priority.value == "Critical"]
        high_updates = [u for u in azure_updates if u.priority.value == "High"]
        
        if critical_updates:
            key_points.append(f"{len(critical_updates)} critical updates requiring immediate attention")
        
        if high_updates:
            key_points.append(f"{len(high_updates)} high-priority updates with significant impact")
        
        # Extract key themes
        services = set()
        for update in azure_updates:
            services.update(update.services)
        
        top_services = list(services)[:5]  # Top 5 services
        if top_services:
            key_points.append(f"Key services affected: {', '.join(top_services)}")
        
        # Add business impact summary
        if enriched_content:
            key_points.append("Significant opportunities for cost optimization and innovation")
            key_points.append("Enhanced security and compliance capabilities")
        
        return SlideContent(
            title="Executive Summary",
            content_type="overview",
            bullet_points=key_points,
            speaker_notes="This executive summary highlights the most important aspects of recent Azure updates from a business perspective.",
            layout_type="content"
        )
    
    def _create_agenda_slide(self, azure_updates: List) -> SlideContent:
        """Create agenda slide"""
        agenda_items = ["Executive Summary"]
        
        # Group updates by category
        categories = {}
        for update in azure_updates:
            cat = update.category.value
            if cat not in categories:
                categories[cat] = []
            categories[cat].append(update)
        
        # Add categories to agenda
        for category, updates in categories.items():
            if len(updates) > 1:
                agenda_items.append(f"{category} Updates ({len(updates)} items)")
            else:
                agenda_items.append(f"{category} Update")
        
        agenda_items.extend(["Summary & Next Steps", "Q&A"])
        
        return SlideContent(
            title="Agenda",
            content_type="overview",
            bullet_points=agenda_items,
            speaker_notes="Here's what we'll cover in today's presentation.",
            layout_type="content"
        )
    
    def _create_section_break_slide(self, azure_update) -> SlideContent:
        """Create section break slide for major updates"""
        return SlideContent(
            title=azure_update.title,
            content_type="section_break",
            bullet_points=[
                f"Priority: {azure_update.priority.value}",
                f"Category: {azure_update.category.value}"
            ],
            speaker_notes=f"Now let's dive into this {azure_update.priority.value.lower()}-priority update.",
            layout_type="section_break"
        )
    
    def _create_update_overview_slide(self, azure_update, enriched_content) -> SlideContent:
        """Create overview slide for an update"""
        bullet_points = [
            f"Category: {azure_update.category.value}",
            f"Priority: {azure_update.priority.value}"
        ]
        
        if azure_update.services:
            bullet_points.append(f"Services: {', '.join(azure_update.services)}")
        
        if azure_update.customer_action_required:
            bullet_points.append("⚠️ Customer action required")
        
        if azure_update.breaking_changes:
            bullet_points.append("🔧 Contains breaking changes")
        
        # Add executive summary from enriched content
        if enriched_content and enriched_content.executive_summary:
            bullet_points.append(f"Summary: {enriched_content.executive_summary}")
        
        return SlideContent(
            title=azure_update.title,
            content_type="overview",
            bullet_points=bullet_points,
            speaker_notes=f"This update was published on {azure_update.publication_date.strftime('%B %d, %Y')}. {enriched_content.speaking_notes[:200] if enriched_content else ''}",
            layout_type="content"
        )
    
    def _create_technical_slides(self, azure_update, enriched_content) -> List[SlideContent]:
        """Create technical detail slides"""
        slides = []
        
        if enriched_content and enriched_content.technical_details:
            # Technical details slide
            tech_points = self._extract_bullet_points(enriched_content.technical_details, max_points=6)
            slides.append(SlideContent(
                title=f"{azure_update.title} - Technical Details",
                content_type="details",
                bullet_points=tech_points,
                speaker_notes=enriched_content.technical_details,
                layout_type="content"
            ))
        
        if enriched_content and enriched_content.implementation_guidance:
            # Implementation guidance slide
            impl_points = self._extract_bullet_points(enriched_content.implementation_guidance, max_points=6)
            slides.append(SlideContent(
                title=f"{azure_update.title} - Implementation",
                content_type="details",
                bullet_points=impl_points,
                speaker_notes=enriched_content.implementation_guidance,
                layout_type="content"
            ))
        
        return slides
    
    def _create_business_impact_slide(self, azure_update, enriched_content) -> SlideContent:
        """Create business impact slide"""
        bullet_points = []
        
        if enriched_content and enriched_content.business_impact:
            bullet_points = self._extract_bullet_points(enriched_content.business_impact, max_points=5)
        else:
            # Fallback business impact points
            bullet_points = [
                "Enhanced service capabilities",
                "Improved performance and reliability",
                "Better security and compliance",
                "Potential cost optimizations"
            ]
        
        return SlideContent(
            title=f"{azure_update.title} - Business Impact",
            content_type="impact",
            bullet_points=bullet_points,
            speaker_notes=enriched_content.business_impact if enriched_content else "This update provides significant business value for organizations using Azure.",
            layout_type="content"
        )
    
    def _create_action_items_slide(self, azure_update, enriched_content) -> SlideContent:
        """Create action items slide"""
        action_items = enriched_content.customer_action_items if enriched_content else []
        
        if not action_items:
            # Fallback action items
            if azure_update.customer_action_required:
                action_items = [
                    "Review the update documentation",
                    "Assess impact on current deployments",
                    "Plan implementation timeline",
                    "Test in non-production environment"
                ]
            else:
                action_items = [
                    "No immediate action required",
                    "Consider for future planning",
                    "Monitor for additional updates"
                ]
        
        return SlideContent(
            title=f"{azure_update.title} - Action Items",
            content_type="action",
            bullet_points=action_items,
            speaker_notes="Here are the specific actions customers should consider taking.",
            layout_type="content"
        )
    
    def _create_summary_slide(self, azure_updates: List, enriched_content: List) -> SlideContent:
        """Create summary slide"""
        summary_points = [
            f"Reviewed {len(azure_updates)} Azure updates",
            f"Identified {len([u for u in azure_updates if u.customer_action_required])} updates requiring action"
        ]
        
        # Count breaking changes
        breaking_changes = len([u for u in azure_updates if u.breaking_changes])
        if breaking_changes > 0:
            summary_points.append(f"{breaking_changes} updates contain breaking changes")
        
        # Highlight key themes
        categories = set(update.category.value for update in azure_updates)
        summary_points.append(f"Categories covered: {', '.join(categories)}")
        
        return SlideContent(
            title="Summary",
            content_type="overview",
            bullet_points=summary_points,
            speaker_notes="Let's summarize what we've covered in this presentation.",
            layout_type="content"
        )
    
    def _create_next_steps_slide(self, enriched_content: List) -> SlideContent:
        """Create next steps slide"""
        next_steps = [
            "Review detailed documentation for relevant updates",
            "Assess impact on your Azure environment",
            "Create implementation timeline for required actions",
            "Monitor Azure updates for future changes",
            "Engage Microsoft support for complex implementations"
        ]
        
        return SlideContent(
            title="Next Steps",
            content_type="action",
            bullet_points=next_steps,
            speaker_notes="These are the recommended next steps for your organization.",
            layout_type="content"
        )
    
    def _create_qa_slide(self, enriched_content: List) -> SlideContent:
        """Create Q&A slide"""
        return SlideContent(
            title="Questions & Discussion",
            content_type="qa",
            bullet_points=[
                "Thank you for your attention",
                "Questions and discussion",
                "Additional resources available"
            ],
            speaker_notes="Time for questions and discussion. I have additional technical details available if needed.",
            layout_type="title"
        )
    
    def _extract_bullet_points(self, text: str, max_points: int = 5) -> List[str]:
        """Extract bullet points from text"""
        if not text:
            return []
        
        # Split text into sentences and clean up
        sentences = [s.strip() for s in text.split('.') if s.strip()]
        
        # Take first max_points sentences and ensure they're not too long
        bullet_points = []
        for sentence in sentences[:max_points]:
            if len(sentence) > 150:
                # Truncate long sentences
                sentence = sentence[:147] + "..."
            bullet_points.append(sentence)
        
        return bullet_points
    
    def _generate_presentation_title(self, azure_updates: List) -> str:
        """Generate presentation title"""
        if len(azure_updates) == 1:
            return f"Azure Update: {azure_updates[0].title}"
        else:
            date_str = datetime.utcnow().strftime("%B %Y")
            return f"Azure Updates Summary - {date_str}"
    
    def _generate_presentation_id(self) -> str:
        """Generate unique presentation ID"""
        import uuid
        return str(uuid.uuid4())[:8]
    
    async def _create_graph_presentation(self, 
                                       title: str, 
                                       slides: List[SlideContent], 
                                       template_name: str) -> bytes:
        """Create presentation using Microsoft Graph API"""
        # This would implement actual Graph API calls
        logger.info("Creating presentation using Microsoft Graph API")
        
        # Placeholder implementation
        # In real implementation, this would:
        # 1. Create a new presentation file
        # 2. Apply the Microsoft-branded template
        # 3. Add slides with proper formatting
        # 4. Insert content, images, and charts
        # 5. Return the presentation as bytes
        
        return b"Placeholder presentation data"
    
    async def _create_local_presentation(self, 
                                       title: str, 
                                       slides: List[SlideContent], 
                                       template_name: str) -> Dict[str, Any]:
        """Create presentation locally for development/testing"""
        logger.info(f"Creating local presentation: {title}")
        
        # Create a structured representation of the presentation
        presentation_data = {
            "title": title,
            "template": template_name,
            "created_date": datetime.utcnow().isoformat(),
            "slide_count": len(slides),
            "slides": []
        }
        
        for i, slide in enumerate(slides):
            slide_data = {
                "slide_number": i + 1,
                "title": slide.title,
                "content_type": slide.content_type,
                "layout_type": slide.layout_type,
                "bullet_points": slide.bullet_points,
                "speaker_notes": slide.speaker_notes
            }
            
            if slide.chart_data:
                slide_data["chart_data"] = slide.chart_data
            
            if slide.image_url:
                slide_data["image_url"] = slide.image_url
            
            presentation_data["slides"].append(slide_data)
        
        return presentation_data
    
    async def _upload_to_sharepoint(self, 
                                  presentation_data: Any, 
                                  metadata: PresentationMetadata) -> str:
        """Upload presentation to SharePoint"""
        if not self.graph_client or not self.sharepoint_site_id:
            logger.warning("SharePoint upload not configured")
            return ""
        
        try:
            # This would implement actual SharePoint upload
            logger.info(f"Uploading presentation to SharePoint: {metadata.title}")
            
            # Placeholder implementation
            # In real implementation, this would:
            # 1. Upload file to SharePoint document library
            # 2. Set metadata and permissions
            # 3. Return the SharePoint URL
            
            return f"https://contoso.sharepoint.com/sites/azureupdates/presentations/{metadata.presentation_id}.pptx"
            
        except Exception as e:
            logger.error(f"Failed to upload to SharePoint: {e}")
            return ""
    
    async def generate_multiple_presentations(self,
                                            updates_groups: List[Tuple[List, List]],
                                            template_configs: List[Dict[str, str]]) -> List[PresentationMetadata]:
        """Generate multiple presentations for different audiences"""
        tasks = []
        
        for (azure_updates, enriched_content), config in zip(updates_groups, template_configs):
            task = self.generate_presentation(
                enriched_content,
                azure_updates,
                config.get("template_name", "azure_default"),
                config.get("audience_type", "technical")
            )
            tasks.append(task)
        
        results = await asyncio.gather(*tasks, return_exceptions=True)
        
        presentations = []
        for i, result in enumerate(results):
            if isinstance(result, Exception):
                logger.error(f"Failed to generate presentation {i}: {result}")
            else:
                presentations.append(result)
        
        return presentations

# Example usage
async def main():
    """Example usage of the PowerPoint generator"""
    generator = PowerPointGenerator()
    
    # Mock data for testing
    class MockUpdate:
        def __init__(self, title, priority="Medium", category="Feature"):
            self.id = "test-123"
            self.title = title
            self.description = f"Description for {title}"
            self.category = type('Category', (), {'value': category})()
            self.priority = type('Priority', (), {'value': priority})()
            self.services = ["Azure Functions"]
            self.customer_action_required = True
            self.breaking_changes = False
            self.publication_date = datetime.utcnow()
    
    class MockEnriched:
        def __init__(self):
            self.executive_summary = "This is an important update for Azure customers."
            self.technical_details = "Technical implementation details here."
            self.business_impact = "Significant business value and cost savings."
            self.customer_action_items = ["Review documentation", "Plan implementation"]
            self.implementation_guidance = "Step-by-step implementation guide."
            self.speaking_notes = "Key points for the presenter."
    
    mock_updates = [
        MockUpdate("Azure Functions supports Python 3.11", "High", "Feature"),
        MockUpdate("New Azure regions in Asia", "Medium", "Region")
    ]
    
    mock_enriched = [MockEnriched(), MockEnriched()]
    
    try:
        metadata = await generator.generate_presentation(
            mock_enriched,
            mock_updates,
            template_name="customer_facing",
            audience_type="executive"
        )
        
        print(f"Generated presentation: {metadata.title}")
        print(f"Slides: {metadata.slide_count}")
        print(f"Template: {metadata.template_used}")
        
    except Exception as e:
        print(f"Failed to generate presentation: {e}")

if __name__ == "__main__":
    asyncio.run(main())