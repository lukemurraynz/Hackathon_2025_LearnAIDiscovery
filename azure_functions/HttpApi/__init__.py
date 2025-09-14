"""
Azure Function: HTTP API
Provides HTTP endpoints for manual triggering and status checking
"""

import azure.functions as func
import logging
import json
import os
import sys
from datetime import datetime

# Add src directory to path
sys.path.append(os.path.join(os.path.dirname(__file__), '..', '..', 'src'))

from main import AzureUpdatesOrchestrator
from parsers.rss_parser import UpdatePriority, UpdateCategory

async def main(req: func.HttpRequest) -> func.HttpResponse:
    """
    HTTP-triggered function for manual operations
    """
    logging.info('Azure Updates HTTP API function processed a request.')
    
    try:
        method = req.method
        route = req.route_params.get('route', '')
        
        if method == 'GET' and route == 'status':
            return await handle_status_request(req)
        elif method == 'POST' and route == 'generate':
            return await handle_generate_request(req)
        elif method == 'GET' and route == 'updates':
            return await handle_updates_request(req)
        else:
            return func.HttpResponse(
                json.dumps({"error": "Invalid endpoint"}),
                status_code=404,
                headers={"Content-Type": "application/json"}
            )
    
    except Exception as e:
        logging.error(f'HTTP API error: {str(e)}')
        return func.HttpResponse(
            json.dumps({"error": str(e)}),
            status_code=500,
            headers={"Content-Type": "application/json"}
        )

async def handle_status_request(req: func.HttpRequest) -> func.HttpResponse:
    """Handle status check requests"""
    status = {
        "service": "Azure Updates PowerPoint Generator",
        "status": "healthy",
        "timestamp": datetime.utcnow().isoformat(),
        "version": "1.0.0",
        "features": {
            "rss_parsing": True,
            "ai_enrichment": os.getenv("ENABLE_AI_ENRICHMENT", "true").lower() == "true",
            "powerpoint_generation": True,
            "sharepoint_upload": os.getenv("ENABLE_SHAREPOINT_UPLOAD", "false").lower() == "true"
        }
    }
    
    return func.HttpResponse(
        json.dumps(status, indent=2),
        status_code=200,
        headers={"Content-Type": "application/json"}
    )

async def handle_generate_request(req: func.HttpRequest) -> func.HttpResponse:
    """Handle manual presentation generation requests"""
    try:
        # Parse request body for configuration
        config = {}
        if req.get_body():
            config = req.get_json()
        
        # Override environment variables with request parameters
        if config.get('max_updates'):
            os.environ['MAX_UPDATES_PER_RUN'] = str(config['max_updates'])
        
        if config.get('priority_filter'):
            os.environ['MIN_PRIORITY'] = config['priority_filter']
        
        if config.get('days_lookback'):
            os.environ['DAYS_LOOKBACK'] = str(config['days_lookback'])
        
        # Run the orchestrator
        orchestrator = AzureUpdatesOrchestrator()
        await orchestrator.run_full_pipeline()
        
        response = {
            "message": "Presentation generation completed successfully",
            "timestamp": datetime.utcnow().isoformat(),
            "configuration": config
        }
        
        return func.HttpResponse(
            json.dumps(response, indent=2),
            status_code=200,
            headers={"Content-Type": "application/json"}
        )
        
    except Exception as e:
        return func.HttpResponse(
            json.dumps({"error": f"Generation failed: {str(e)}"}),
            status_code=500,
            headers={"Content-Type": "application/json"}
        )

async def handle_updates_request(req: func.HttpRequest) -> func.HttpResponse:
    """Handle requests to fetch latest updates"""
    try:
        # Parse query parameters
        limit = int(req.params.get('limit', 10))
        priority = req.params.get('priority', 'Low')
        category = req.params.get('category', '')
        
        # Initialize RSS parser
        from parsers.rss_parser import AzureRSSParser
        
        async with AzureRSSParser() as parser:
            updates = await parser.get_latest_updates(limit=limit * 2)
            
            # Apply filters
            if priority:
                try:
                    min_priority = UpdatePriority(priority)
                    priority_order = [UpdatePriority.CRITICAL, UpdatePriority.HIGH, UpdatePriority.MEDIUM, UpdatePriority.LOW]
                    min_index = priority_order.index(min_priority)
                    updates = [u for u in updates if priority_order.index(u.priority) <= min_index]
                except ValueError:
                    pass  # Invalid priority, skip filter
            
            if category:
                try:
                    filter_category = UpdateCategory(category)
                    updates = [u for u in updates if u.category == filter_category]
                except ValueError:
                    pass  # Invalid category, skip filter
            
            # Limit results
            updates = updates[:limit]
            
            # Convert to JSON serializable format
            updates_data = []
            for update in updates:
                update_dict = {
                    "id": update.id,
                    "title": update.title,
                    "description": update.description,
                    "category": update.category.value,
                    "priority": update.priority.value,
                    "services": update.services,
                    "regions": update.regions,
                    "publication_date": update.publication_date.isoformat(),
                    "customer_action_required": update.customer_action_required,
                    "breaking_changes": update.breaking_changes,
                    "impact_level": update.impact_level,
                    "link": update.link
                }
                updates_data.append(update_dict)
            
            response = {
                "updates": updates_data,
                "count": len(updates_data),
                "timestamp": datetime.utcnow().isoformat(),
                "filters": {
                    "limit": limit,
                    "priority": priority,
                    "category": category
                }
            }
            
            return func.HttpResponse(
                json.dumps(response, indent=2),
                status_code=200,
                headers={"Content-Type": "application/json"}
            )
    
    except Exception as e:
        return func.HttpResponse(
            json.dumps({"error": f"Failed to fetch updates: {str(e)}"}),
            status_code=500,
            headers={"Content-Type": "application/json"}
        )