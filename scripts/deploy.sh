#!/bin/bash

# Deploy script for Microsoft Learn AI Discovery System
# This script provides utilities for Azure deployment with azd

set -e

# Colors for output
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m' # No Color

# Function to print colored output
print_status() {
    echo -e "${BLUE}[INFO]${NC} $1"
}

print_success() {
    echo -e "${GREEN}[SUCCESS]${NC} $1"
}

print_warning() {
    echo -e "${YELLOW}[WARNING]${NC} $1"
}

print_error() {
    echo -e "${RED}[ERROR]${NC} $1"
}

# Function to check prerequisites
check_prerequisites() {
    print_status "Checking prerequisites..."
    
    # Check if azd is installed
    if ! command -v azd &> /dev/null; then
        print_error "Azure Developer CLI (azd) is not installed"
        print_status "Install from: https://aka.ms/azd-install"
        exit 1
    fi
    
    # Check if az is installed
    if ! command -v az &> /dev/null; then
        print_error "Azure CLI (az) is not installed"
        print_status "Install from: https://docs.microsoft.com/en-us/cli/azure/install-azure-cli"
        exit 1
    fi
    
    # Check if .NET is installed
    if ! command -v dotnet &> /dev/null; then
        print_error ".NET SDK is not installed"
        print_status "Install from: https://dotnet.microsoft.com/download"
        exit 1
    fi
    
    # Check if Node.js is installed
    if ! command -v node &> /dev/null; then
        print_error "Node.js is not installed"
        print_status "Install from: https://nodejs.org/"
        exit 1
    fi
    
    print_success "All prerequisites are installed"
}

# Function to validate environment variables
validate_environment() {
    print_status "Validating environment configuration..."
    
    local env_name=$(azd env get-value AZURE_ENV_NAME 2>/dev/null || echo "")
    local location=$(azd env get-value AZURE_LOCATION 2>/dev/null || echo "")
    local openai_key=$(azd env get-value OPENAI_API_KEY 2>/dev/null || echo "")
    
    if [[ -z "$env_name" ]]; then
        print_error "AZURE_ENV_NAME is not set"
        print_status "Run: azd env set AZURE_ENV_NAME <your-env-name>"
        exit 1
    fi
    
    if [[ -z "$location" ]]; then
        print_error "AZURE_LOCATION is not set"
        print_status "Run: azd env set AZURE_LOCATION <azure-region>"
        exit 1
    fi
    
    if [[ -z "$openai_key" ]]; then
        print_error "OPENAI_API_KEY is not set"
        print_status "Run: azd env set OPENAI_API_KEY <your-openai-api-key>"
        exit 1
    fi
    
    print_success "Environment configuration is valid"
}

# Function to build applications
build_applications() {
    print_status "Building applications..."
    
    # Build .NET backend
    print_status "Building .NET Semantic Kernel backend..."
    cd src/semantic-kernel-dotnet
    dotnet build --configuration Release
    cd ../..
    
    # Build React frontend
    print_status "Building React frontend..."
    cd src/frontend
    npm ci
    npm run build
    cd ../..
    
    print_success "Applications built successfully"
}

# Function to run local tests
run_tests() {
    print_status "Running tests..."
    
    # Test .NET backend
    cd src/semantic-kernel-dotnet
    if [ -f "*.csproj" ]; then
        dotnet test --configuration Release --logger trx --collect:"XPlat Code Coverage"
    fi
    cd ../..
    
    # Test React frontend
    cd src/frontend
    if [ -f "package.json" ] && npm run test --if-present; then
        print_status "Frontend tests completed"
    fi
    cd ../..
    
    print_success "Tests completed"
}

# Function to deploy to Azure
deploy_to_azure() {
    print_status "Deploying to Azure..."
    
    # Run azd up
    azd up --no-prompt
    
    print_success "Deployment completed"
    
    # Get output URLs
    local api_uri=$(azd env get-value API_URI 2>/dev/null || echo "Not available")
    local web_uri=$(azd env get-value WEB_URI 2>/dev/null || echo "Not available")
    
    print_success "Application URLs:"
    echo "  Frontend: $web_uri"
    echo "  API: $api_uri"
    echo "  Health Check: $api_uri/health"
}

# Function to show help
show_help() {
    echo "Usage: ./scripts/deploy.sh [COMMAND]"
    echo ""
    echo "Commands:"
    echo "  check       Check prerequisites and environment"
    echo "  build       Build applications locally"
    echo "  test        Run tests"
    echo "  deploy      Deploy to Azure"
    echo "  full        Run complete deployment (check + build + test + deploy)"
    echo "  status      Show deployment status"
    echo "  logs        Show application logs"
    echo "  clean       Clean up local build artifacts"
    echo "  help        Show this help message"
    echo ""
    echo "Examples:"
    echo "  ./scripts/deploy.sh check"
    echo "  ./scripts/deploy.sh full"
    echo "  ./scripts/deploy.sh deploy"
}

# Function to show deployment status
show_status() {
    print_status "Checking deployment status..."
    
    # Show azd environment info
    azd env list
    
    # Show resource group info if available
    local resource_group=$(azd env get-value AZURE_RESOURCE_GROUP_NAME 2>/dev/null || echo "")
    if [[ -n "$resource_group" ]]; then
        print_status "Resource Group: $resource_group"
        az group show --name "$resource_group" --query "properties.provisioningState" -o tsv 2>/dev/null || echo "Not found"
    fi
}

# Function to show logs
show_logs() {
    print_status "Fetching application logs..."
    
    local resource_group=$(azd env get-value AZURE_RESOURCE_GROUP_NAME 2>/dev/null || echo "")
    if [[ -n "$resource_group" ]]; then
        # Try to get container app logs
        local container_apps=$(az containerapp list --resource-group "$resource_group" --query "[].name" -o tsv 2>/dev/null || echo "")
        if [[ -n "$container_apps" ]]; then
            for app in $container_apps; do
                print_status "Logs for $app:"
                az containerapp logs show --name "$app" --resource-group "$resource_group" --tail 50 2>/dev/null || echo "No logs available"
            done
        else
            print_warning "No container apps found"
        fi
    else
        print_warning "Resource group not found in environment"
    fi
}

# Function to clean build artifacts
clean_build() {
    print_status "Cleaning build artifacts..."
    
    # Clean .NET build
    cd src/semantic-kernel-dotnet
    dotnet clean
    rm -rf bin obj
    cd ../..
    
    # Clean frontend build
    cd src/frontend
    rm -rf dist node_modules/.cache
    cd ../..
    
    print_success "Build artifacts cleaned"
}

# Main script logic
case "$1" in
    "check")
        check_prerequisites
        validate_environment
        ;;
    "build")
        check_prerequisites
        build_applications
        ;;
    "test")
        check_prerequisites
        run_tests
        ;;
    "deploy")
        check_prerequisites
        validate_environment
        deploy_to_azure
        ;;
    "full")
        check_prerequisites
        validate_environment
        build_applications
        run_tests
        deploy_to_azure
        ;;
    "status")
        show_status
        ;;
    "logs")
        show_logs
        ;;
    "clean")
        clean_build
        ;;
    "help"|"--help"|"-h"|"")
        show_help
        ;;
    *)
        print_error "Unknown command: $1"
        show_help
        exit 1
        ;;
esac