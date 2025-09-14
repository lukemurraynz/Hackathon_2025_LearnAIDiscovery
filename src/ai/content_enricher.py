"""
Azure OpenAI Content Enrichment Service

This module uses Azure OpenAI to analyze Azure updates and generate enriched content
suitable for PowerPoint presentations.
"""

import asyncio
import json
from typing import List, Dict, Optional, Any
from dataclasses import dataclass, asdict
import logging
from datetime import datetime
import os

# Azure OpenAI imports (these would be actual imports in a real implementation)
try:
    from openai import AsyncAzureOpenAI
except ImportError:
    # Fallback for development/testing
    class AsyncAzureOpenAI:
        def __init__(self, **kwargs):
            pass

# Configure logging
logging.basicConfig(level=logging.INFO)
logger = logging.getLogger(__name__)

@dataclass
class EnrichedContent:
    """Data class for enriched Azure update content"""
    update_id: str
    executive_summary: str
    technical_details: str
    business_impact: str
    customer_action_items: List[str]
    implementation_guidance: str
    timeline: str
    related_services: List[str]
    competitive_insights: str
    speaking_notes: str
    faq_items: List[Dict[str, str]]
    risk_assessment: str
    opportunity_analysis: str
    slide_suggestions: List[Dict[str, str]]
    content_quality_score: float
    generation_timestamp: datetime

@dataclass
class ResearchContext:
    """Context information for content research"""
    related_documentation: List[str]
    similar_updates: List[str]
    market_trends: List[str]
    customer_feedback: List[str]
    competitive_landscape: str

class ContentEnrichmentService:
    """Service for enriching Azure update content using AI"""
    
    def __init__(self, 
                 azure_openai_endpoint: str,
                 azure_openai_key: str,
                 deployment_name: str = "gpt-4o",
                 api_version: str = "2024-02-01"):
        """Initialize the content enrichment service"""
        self.client = AsyncAzureOpenAI(
            azure_endpoint=azure_openai_endpoint,
            api_key=azure_openai_key,
            api_version=api_version
        )
        self.deployment_name = deployment_name
        self.max_tokens = 4000
        self.temperature = 0.3  # Lower temperature for more consistent, factual content
        
    async def enrich_update_content(self, azure_update, research_context: Optional[ResearchContext] = None) -> EnrichedContent:
        """Enrich an Azure update with comprehensive content analysis"""
        try:
            logger.info(f"Enriching content for update: {azure_update.title}")
            
            # Generate different types of content in parallel
            tasks = [
                self._generate_executive_summary(azure_update, research_context),
                self._generate_technical_details(azure_update, research_context),
                self._generate_business_impact(azure_update, research_context),
                self._generate_action_items(azure_update),
                self._generate_implementation_guidance(azure_update),
                self._generate_timeline_analysis(azure_update),
                self._generate_competitive_insights(azure_update, research_context),
                self._generate_speaking_notes(azure_update),
                self._generate_faq_items(azure_update),
                self._generate_risk_assessment(azure_update),
                self._generate_opportunity_analysis(azure_update),
                self._generate_slide_suggestions(azure_update)
            ]
            
            results = await asyncio.gather(*tasks, return_exceptions=True)
            
            # Handle any exceptions
            for i, result in enumerate(results):
                if isinstance(result, Exception):
                    logger.error(f"Task {i} failed: {result}")
                    results[i] = "Content generation failed"
            
            # Create enriched content object
            enriched = EnrichedContent(
                update_id=azure_update.id,
                executive_summary=results[0],
                technical_details=results[1],
                business_impact=results[2],
                customer_action_items=results[3] if isinstance(results[3], list) else [],
                implementation_guidance=results[4],
                timeline=results[5],
                related_services=azure_update.services,
                competitive_insights=results[6],
                speaking_notes=results[7],
                faq_items=results[8] if isinstance(results[8], list) else [],
                risk_assessment=results[9],
                opportunity_analysis=results[10],
                slide_suggestions=results[11] if isinstance(results[11], list) else [],
                content_quality_score=await self._calculate_quality_score(azure_update, results),
                generation_timestamp=datetime.utcnow()
            )
            
            logger.info(f"Successfully enriched content for update {azure_update.id}")
            return enriched
            
        except Exception as e:
            logger.error(f"Failed to enrich content for update {azure_update.id}: {e}")
            raise
    
    async def _generate_executive_summary(self, azure_update, research_context: Optional[ResearchContext]) -> str:
        """Generate executive summary for the update"""
        prompt = f"""
        Create a concise executive summary for this Azure update suitable for C-level executives:
        
        Title: {azure_update.title}
        Description: {azure_update.description}
        Category: {azure_update.category.value}
        Priority: {azure_update.priority.value}
        Services: {', '.join(azure_update.services)}
        
        The summary should:
        - Be 2-3 sentences maximum
        - Focus on business value and strategic implications
        - Use executive-friendly language
        - Highlight key benefits or impacts
        - Avoid technical jargon
        
        Executive Summary:
        """
        
        return await self._call_openai(prompt)
    
    async def _generate_technical_details(self, azure_update, research_context: Optional[ResearchContext]) -> str:
        """Generate detailed technical analysis"""
        prompt = f"""
        Provide detailed technical analysis for this Azure update:
        
        Title: {azure_update.title}
        Description: {azure_update.description}
        Category: {azure_update.category.value}
        Services: {', '.join(azure_update.services)}
        Breaking Changes: {azure_update.breaking_changes}
        
        Include:
        - Technical specifications and capabilities
        - Architecture considerations
        - Integration requirements
        - Performance implications
        - Security considerations
        - Compatibility information
        
        Technical Details:
        """
        
        return await self._call_openai(prompt)
    
    async def _generate_business_impact(self, azure_update, research_context: Optional[ResearchContext]) -> str:
        """Generate business impact analysis"""
        prompt = f"""
        Analyze the business impact of this Azure update:
        
        Title: {azure_update.title}
        Description: {azure_update.description}
        Category: {azure_update.category.value}
        Priority: {azure_update.priority.value}
        Customer Action Required: {azure_update.customer_action_required}
        
        Address:
        - Cost implications (savings or additional costs)
        - Operational efficiency improvements
        - Risk mitigation benefits
        - Competitive advantages
        - Time-to-market impact
        - Compliance and governance benefits
        
        Business Impact:
        """
        
        return await self._call_openai(prompt)
    
    async def _generate_action_items(self, azure_update) -> List[str]:
        """Generate customer action items"""
        prompt = f"""
        Create specific, actionable items customers should take regarding this Azure update:
        
        Title: {azure_update.title}
        Description: {azure_update.description}
        Customer Action Required: {azure_update.customer_action_required}
        Breaking Changes: {azure_update.breaking_changes}
        Priority: {azure_update.priority.value}
        
        Provide 3-7 specific action items in JSON array format. Each item should be:
        - Specific and actionable
        - Include timeframes where appropriate
        - Consider different customer scenarios
        - Be prioritized by importance
        
        Return only the JSON array of strings:
        """
        
        response = await self._call_openai(prompt)
        try:
            return json.loads(response)
        except json.JSONDecodeError:
            # Fallback to simple parsing if JSON fails
            items = [line.strip('- ').strip() for line in response.split('\n') if line.strip().startswith('-')]
            return items[:7]  # Limit to 7 items
    
    async def _generate_implementation_guidance(self, azure_update) -> str:
        """Generate implementation guidance"""
        prompt = f"""
        Provide step-by-step implementation guidance for this Azure update:
        
        Title: {azure_update.title}
        Description: {azure_update.description}
        Services: {', '.join(azure_update.services)}
        Customer Action Required: {azure_update.customer_action_required}
        
        Include:
        - Prerequisites and preparation steps
        - Implementation methodology
        - Testing recommendations
        - Rollback procedures
        - Monitoring and validation
        - Best practices and gotchas
        
        Implementation Guidance:
        """
        
        return await self._call_openai(prompt)
    
    async def _generate_timeline_analysis(self, azure_update) -> str:
        """Generate timeline and roadmap analysis"""
        prompt = f"""
        Analyze the timeline implications of this Azure update:
        
        Title: {azure_update.title}
        Description: {azure_update.description}
        Category: {azure_update.category.value}
        Publication Date: {azure_update.publication_date}
        
        Consider:
        - Implementation timeline recommendations
        - Dependencies and prerequisites
        - Sunset dates for deprecated features
        - Milestone dates and deadlines
        - Planning considerations
        
        Timeline Analysis:
        """
        
        return await self._call_openai(prompt)
    
    async def _generate_competitive_insights(self, azure_update, research_context: Optional[ResearchContext]) -> str:
        """Generate competitive landscape insights"""
        prompt = f"""
        Provide competitive analysis for this Azure update:
        
        Title: {azure_update.title}
        Description: {azure_update.description}
        Category: {azure_update.category.value}
        Services: {', '.join(azure_update.services)}
        
        Compare with:
        - AWS equivalent services and features
        - Google Cloud Platform capabilities
        - Other major cloud providers
        - Market positioning implications
        - Competitive advantages gained
        
        Keep the analysis balanced and factual.
        
        Competitive Insights:
        """
        
        return await self._call_openai(prompt)
    
    async def _generate_speaking_notes(self, azure_update) -> str:
        """Generate speaker notes for presentations"""
        prompt = f"""
        Create comprehensive speaking notes for presenting this Azure update:
        
        Title: {azure_update.title}
        Description: {azure_update.description}
        Category: {azure_update.category.value}
        Priority: {azure_update.priority.value}
        
        Include:
        - Key talking points and messages
        - Audience-specific considerations
        - Anticipated questions and answers
        - Transition phrases between topics
        - Emphasis points and call-outs
        - Presentation flow suggestions
        
        Speaking Notes:
        """
        
        return await self._call_openai(prompt)
    
    async def _generate_faq_items(self, azure_update) -> List[Dict[str, str]]:
        """Generate FAQ items"""
        prompt = f"""
        Create frequently asked questions and answers for this Azure update:
        
        Title: {azure_update.title}
        Description: {azure_update.description}
        Category: {azure_update.category.value}
        Customer Action Required: {azure_update.customer_action_required}
        Breaking Changes: {azure_update.breaking_changes}
        
        Generate 5-8 FAQ items in JSON format with "question" and "answer" fields.
        Focus on common customer concerns and practical implementation questions.
        
        Return only the JSON array:
        """
        
        response = await self._call_openai(prompt)
        try:
            return json.loads(response)
        except json.JSONDecodeError:
            # Fallback parsing
            return [{"question": "What does this update mean?", "answer": "Please review the technical details for more information."}]
    
    async def _generate_risk_assessment(self, azure_update) -> str:
        """Generate risk assessment"""
        prompt = f"""
        Provide a comprehensive risk assessment for this Azure update:
        
        Title: {azure_update.title}
        Description: {azure_update.description}
        Breaking Changes: {azure_update.breaking_changes}
        Customer Action Required: {azure_update.customer_action_required}
        Priority: {azure_update.priority.value}
        
        Assess:
        - Implementation risks
        - Business continuity risks
        - Security implications
        - Compliance considerations
        - Performance impact risks
        - Mitigation strategies
        
        Risk Assessment:
        """
        
        return await self._call_openai(prompt)
    
    async def _generate_opportunity_analysis(self, azure_update) -> str:
        """Generate opportunity analysis"""
        prompt = f"""
        Analyze the opportunities presented by this Azure update:
        
        Title: {azure_update.title}
        Description: {azure_update.description}
        Category: {azure_update.category.value}
        Services: {', '.join(azure_update.services)}
        
        Identify:
        - New business opportunities
        - Cost optimization potential
        - Innovation possibilities
        - Competitive advantages
        - Market expansion opportunities
        - Strategic benefits
        
        Opportunity Analysis:
        """
        
        return await self._call_openai(prompt)
    
    async def _generate_slide_suggestions(self, azure_update) -> List[Dict[str, str]]:
        """Generate slide structure suggestions"""
        prompt = f"""
        Suggest PowerPoint slide structure for this Azure update:
        
        Title: {azure_update.title}
        Description: {azure_update.description}
        Category: {azure_update.category.value}
        
        Create 5-8 slide suggestions in JSON format with "title" and "content_type" fields.
        Content types can be: "title", "overview", "details", "impact", "timeline", "action", "qa"
        
        Return only the JSON array:
        """
        
        response = await self._call_openai(prompt)
        try:
            return json.loads(response)
        except json.JSONDecodeError:
            # Fallback slide structure
            return [
                {"title": azure_update.title, "content_type": "title"},
                {"title": "Overview", "content_type": "overview"},
                {"title": "Business Impact", "content_type": "impact"},
                {"title": "Next Steps", "content_type": "action"}
            ]
    
    async def _calculate_quality_score(self, azure_update, generated_content: List[Any]) -> float:
        """Calculate content quality score"""
        # Simple quality scoring based on content completeness and update characteristics
        score = 0.5  # Base score
        
        # Bonus for high-priority updates
        if azure_update.priority.value in ["Critical", "High"]:
            score += 0.2
        
        # Bonus for breaking changes (more detailed analysis needed)
        if azure_update.breaking_changes:
            score += 0.15
        
        # Bonus for customer action required
        if azure_update.customer_action_required:
            score += 0.1
        
        # Penalty if any generation failed
        failed_generations = sum(1 for result in generated_content if isinstance(result, str) and "failed" in result.lower())
        score -= (failed_generations * 0.05)
        
        return max(0.0, min(1.0, score))  # Clamp between 0 and 1
    
    async def _call_openai(self, prompt: str, max_retries: int = 3) -> str:
        """Make API call to Azure OpenAI with retry logic"""
        for attempt in range(max_retries):
            try:
                response = await self.client.chat.completions.create(
                    model=self.deployment_name,
                    messages=[
                        {"role": "system", "content": "You are an expert Azure solutions architect and technical writer. Provide accurate, professional, and customer-focused content."},
                        {"role": "user", "content": prompt}
                    ],
                    max_tokens=self.max_tokens,
                    temperature=self.temperature,
                    top_p=0.95,
                    frequency_penalty=0.0,
                    presence_penalty=0.0
                )
                
                return response.choices[0].message.content.strip()
                
            except Exception as e:
                logger.warning(f"OpenAI API call failed (attempt {attempt + 1}): {e}")
                if attempt == max_retries - 1:
                    raise
                await asyncio.sleep(2 ** attempt)  # Exponential backoff
        
        raise Exception("Max retries exceeded for OpenAI API call")
    
    async def batch_enrich_updates(self, azure_updates: List, research_contexts: Optional[List[ResearchContext]] = None) -> List[EnrichedContent]:
        """Enrich multiple updates in batch"""
        if research_contexts is None:
            research_contexts = [None] * len(azure_updates)
        
        tasks = []
        for update, context in zip(azure_updates, research_contexts):
            task = self.enrich_update_content(update, context)
            tasks.append(task)
        
        results = await asyncio.gather(*tasks, return_exceptions=True)
        
        # Filter out exceptions and log errors
        enriched_content = []
        for i, result in enumerate(results):
            if isinstance(result, Exception):
                logger.error(f"Failed to enrich update {azure_updates[i].id}: {result}")
            else:
                enriched_content.append(result)
        
        return enriched_content

# Example usage and testing
async def main():
    """Example usage of the content enrichment service"""
    # This would normally use real credentials from environment variables
    service = ContentEnrichmentService(
        azure_openai_endpoint=os.getenv("AZURE_OPENAI_ENDPOINT", "https://example.openai.azure.com/"),
        azure_openai_key=os.getenv("AZURE_OPENAI_KEY", "dummy-key"),
        deployment_name=os.getenv("AZURE_OPENAI_DEPLOYMENT", "gpt-4o")
    )
    
    # Mock update object for testing
    class MockUpdate:
        def __init__(self):
            self.id = "test-123"
            self.title = "Azure Functions now supports Python 3.11"
            self.description = "Azure Functions runtime now includes support for Python 3.11, providing improved performance and new language features."
            self.category = type('Category', (), {'value': 'Feature'})()
            self.priority = type('Priority', (), {'value': 'Medium'})()
            self.services = ["Azure Functions"]
            self.customer_action_required = True
            self.breaking_changes = False
            self.publication_date = datetime.utcnow()
    
    mock_update = MockUpdate()
    
    try:
        enriched = await service.enrich_update_content(mock_update)
        print(f"Generated enriched content for: {mock_update.title}")
        print(f"Quality Score: {enriched.content_quality_score}")
        print(f"Executive Summary: {enriched.executive_summary[:200]}...")
        print(f"Action Items: {len(enriched.customer_action_items)}")
        print(f"FAQ Items: {len(enriched.faq_items)}")
        
    except Exception as e:
        print(f"Failed to generate content: {e}")

if __name__ == "__main__":
    asyncio.run(main())