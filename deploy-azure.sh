# Azure Container Apps Deployment Template
# This template shows how to deploy the VNC + DOSBox container to Azure Container Apps

# Prerequisites:
# 1. Azure CLI installed and logged in
# 2. Container image pushed to Azure Container Registry
# 3. Azure Container Apps environment created

# Variables (replace with your values)
$RESOURCE_GROUP = "your-resource-group"
$LOCATION = "eastus"
$ENVIRONMENT_NAME = "vnc-dosbox-env"
$APP_NAME = "vnc-dosbox-app"
$REGISTRY_NAME = "your-registry"
$IMAGE_NAME = "vnc-dosbox:latest"

# Create resource group (if it doesn't exist)
az group create \
  --name $RESOURCE_GROUP \
  --location $LOCATION

# Create Container Apps environment
az containerapp env create \
  --name $ENVIRONMENT_NAME \
  --resource-group $RESOURCE_GROUP \
  --location $LOCATION

# Create the container app
az containerapp create \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --environment $ENVIRONMENT_NAME \
  --image "$REGISTRY_NAME.azurecr.io/$IMAGE_NAME" \
  --target-port 5901 \
  --ingress external \
  --transport tcp \
  --cpu 1.0 \
  --memory 2.0Gi \
  --min-replicas 0 \
  --max-replicas 1

# Get the app URL
az containerapp show \
  --name $APP_NAME \
  --resource-group $RESOURCE_GROUP \
  --query properties.configuration.ingress.fqdn \
  --output tsv

# Example output: vnc-dosbox-app.kindstone-12345678.eastus.azurecontainerapps.io
# Connect via VNC to: vnc-dosbox-app.kindstone-12345678.eastus.azurecontainerapps.io:5901
# Password: vncpassword