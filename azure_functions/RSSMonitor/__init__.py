"""
Azure Function: RSS Monitor
Scheduled function to monitor Azure RSS feed and trigger presentation generation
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

async def main(mytimer: func.TimerRequest) -> None:
    """
    Timer-triggered function to run Azure Updates pipeline
    Runs every 4 hours: 0 */4 * * * *
    """
    utc_timestamp = datetime.utcnow().replace(tzinfo=None).isoformat()
    
    if mytimer.past_due:
        logging.info('The timer is past due!')
    
    logging.info(f'Azure Updates RSS Monitor timer trigger function executed at {utc_timestamp}')
    
    try:
        # Initialize and run the orchestrator
        orchestrator = AzureUpdatesOrchestrator()
        await orchestrator.run_full_pipeline()
        
        logging.info('Azure Updates pipeline completed successfully')
        
    except Exception as e:
        logging.error(f'Azure Updates pipeline failed: {str(e)}')
        raise