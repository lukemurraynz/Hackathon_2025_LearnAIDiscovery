#!/bin/bash

# Azure Updates Function App Deployment Script
# This script deploys the Azure Functions app with all required infrastructure

set -e

# Default values
ENVIRONMENT="dev"
LOCATION="East US"
RESOURCE_GROUP=""
SUBSCRIPTION_ID=""
OPENAI_SERVICE_NAME=""
APP_NAME="azure-updates-generator"

# Colors for output
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
NC='\033[0m' # No Color

# Function to print colored output
print_status() {
    echo -e "${GREEN}[INFO]${NC} $1"
}

print_warning() {
    echo -e "${YELLOW}[WARNING]${NC} $1"
}

print_error() {
    echo -e "${RED}[ERROR]${NC} $1"
}

# Function to show usage
show_usage() {
    echo "Usage: $0 [OPTIONS]"
    echo ""
    echo "Options:"
    echo "  -e, --environment       Environment (dev/prod) [default: dev]"
    echo "  -l, --location          Azure location [default: East US]"
    echo "  -g, --resource-group    Resource group name (required)"
    echo "  -s, --subscription      Azure subscription ID (required)"
    echo "  -o, --openai-service    Azure OpenAI service name (required)"
    echo "  -a, --app-name          Application name [default: azure-updates-generator]"
    echo "  -h, --help              Show this help message"
    echo ""
    echo "Example:"
    echo "  $0 -g rg-azure-updates -s 12345678-1234-1234-1234-123456789012 -o my-openai-service"
}

# Parse command line arguments
while [[ $# -gt 0 ]]; do
    case $1 in
        -e|--environment)
            ENVIRONMENT="$2"
            shift 2
            ;;
        -l|--location)
            LOCATION="$2"
            shift 2
            ;;
        -g|--resource-group)
            RESOURCE_GROUP="$2"
            shift 2
            ;;
        -s|--subscription)
            SUBSCRIPTION_ID="$2"
            shift 2
            ;;
        -o|--openai-service)
            OPENAI_SERVICE_NAME="$2"
            shift 2
            ;;
        -a|--app-name)
            APP_NAME="$2"
            shift 2
            ;;
        -h|--help)
            show_usage
            exit 0
            ;;
        *)
            print_error "Unknown option: $1"
            show_usage
            exit 1
            ;;
    esac
done

# Validate required parameters
if [ -z "$RESOURCE_GROUP" ] || [ -z "$SUBSCRIPTION_ID" ] || [ -z "$OPENAI_SERVICE_NAME" ]; then
    print_error "Missing required parameters"
    show_usage
    exit 1
fi

# Validate environment
if [ "$ENVIRONMENT" != "dev" ] && [ "$ENVIRONMENT" != "prod" ]; then
    print_error "Environment must be either 'dev' or 'prod'"
    exit 1
fi

print_status "Starting deployment with the following configuration:"
echo "  Environment: $ENVIRONMENT"
echo "  Location: $LOCATION"
echo "  Resource Group: $RESOURCE_GROUP"
echo "  Subscription: $SUBSCRIPTION_ID"
echo "  OpenAI Service: $OPENAI_SERVICE_NAME"
echo "  App Name: $APP_NAME"
echo ""

# Check if Azure CLI is installed
if ! command -v az &> /dev/null; then
    print_error "Azure CLI is not installed. Please install it first."
    exit 1
fi

# Check if .NET is installed
if ! command -v dotnet &> /dev/null; then
    print_error ".NET SDK is not installed. Please install .NET 8.0 SDK first."
    exit 1
fi

# Login to Azure (if not already logged in)
print_status "Checking Azure login status..."
if ! az account show &> /dev/null; then
    print_status "Logging in to Azure..."
    az login
fi

# Set subscription
print_status "Setting Azure subscription..."
az account set --subscription "$SUBSCRIPTION_ID"

# Check if resource group exists
print_status "Checking if resource group exists..."
if ! az group show --name "$RESOURCE_GROUP" &> /dev/null; then
    print_status "Creating resource group: $RESOURCE_GROUP"
    az group create --name "$RESOURCE_GROUP" --location "$LOCATION"
else
    print_status "Resource group $RESOURCE_GROUP already exists"
fi

# Check if OpenAI service exists
print_status "Verifying Azure OpenAI service..."
if ! az cognitiveservices account show --name "$OPENAI_SERVICE_NAME" --resource-group "$RESOURCE_GROUP" &> /dev/null; then
    print_error "Azure OpenAI service '$OPENAI_SERVICE_NAME' not found in resource group '$RESOURCE_GROUP'"
    print_warning "Please create the Azure OpenAI service first or use an existing one"
    exit 1
fi

# Deploy infrastructure
print_status "Deploying infrastructure using Bicep..."
DEPLOYMENT_NAME="${APP_NAME}-${ENVIRONMENT}-$(date +%s)"

az deployment group create \
    --resource-group "$RESOURCE_GROUP" \
    --template-file "./infrastructure/main.bicep" \
    --parameters "./infrastructure/main.${ENVIRONMENT}.parameters.json" \
    --parameters openAiServiceName="$OPENAI_SERVICE_NAME" \
    --parameters location="$LOCATION" \
    --parameters appName="$APP_NAME" \
    --name "$DEPLOYMENT_NAME" \
    --output table

if [ $? -ne 0 ]; then
    print_error "Infrastructure deployment failed"
    exit 1
fi

# Get function app name from deployment output
FUNCTION_APP_NAME=$(az deployment group show \
    --resource-group "$RESOURCE_GROUP" \
    --name "$DEPLOYMENT_NAME" \
    --query "properties.outputs.functionAppName.value" \
    --output tsv)

print_status "Infrastructure deployed successfully. Function App: $FUNCTION_APP_NAME"

# Build and publish the function app
print_status "Building .NET Function App..."
cd src-dotnet

# Restore dependencies
print_status "Restoring .NET dependencies..."
dotnet restore

# Build the project
print_status "Building the project..."
dotnet build --configuration Release

# Publish the project
print_status "Publishing the project..."
dotnet publish --configuration Release --output ./publish

# Deploy to Azure Functions
print_status "Deploying Function App to Azure..."
cd publish
zip -r ../function-app.zip .
cd ..

az functionapp deployment source config-zip \
    --resource-group "$RESOURCE_GROUP" \
    --name "$FUNCTION_APP_NAME" \
    --src "./function-app.zip"

if [ $? -ne 0 ]; then
    print_error "Function app deployment failed"
    exit 1
fi

# Clean up
rm -f function-app.zip
rm -rf publish

print_status "Deployment completed successfully!"
print_status "Function App URL: https://${FUNCTION_APP_NAME}.azurewebsites.net"

# Test the deployment
print_status "Testing the deployment..."
FUNCTION_URL="https://${FUNCTION_APP_NAME}.azurewebsites.net/api/GetLatestUpdates"

print_status "Waiting for function app to be ready..."
sleep 30

if curl -f -s "$FUNCTION_URL" > /dev/null; then
    print_status "✅ Function app is responding correctly"
else
    print_warning "⚠️  Function app might still be starting up. Please check the Azure portal for status."
fi

print_status "Deployment script completed!"
echo ""
echo "Next steps:"
echo "1. Configure your Azure OpenAI API keys in the Function App settings"
echo "2. Configure Microsoft Graph settings if using SharePoint integration"
echo "3. Test the API endpoints using the provided URLs"
echo "4. Monitor the application using Application Insights"