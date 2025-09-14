#Requires -Version 7.0

<#
.SYNOPSIS
    Azure Updates Function App Deployment Script
    
.DESCRIPTION
    This script deploys the Azure Functions app with all required infrastructure using Bicep templates.
    
.PARAMETER Environment
    Target environment (dev or prod). Default: dev
    
.PARAMETER Location
    Azure location for resources. Default: "East US"
    
.PARAMETER ResourceGroup
    Azure resource group name (required)
    
.PARAMETER SubscriptionId
    Azure subscription ID (required)
    
.PARAMETER OpenAiServiceName
    Azure OpenAI service name (required)
    
.PARAMETER AppName
    Application name prefix. Default: "azure-updates-generator"
    
.PARAMETER Help
    Show help information
    
.EXAMPLE
    .\deploy.ps1 -ResourceGroup "rg-azure-updates" -SubscriptionId "12345678-1234-1234-1234-123456789012" -OpenAiServiceName "my-openai-service"
    
.EXAMPLE
    .\deploy.ps1 -Environment "prod" -ResourceGroup "rg-azure-updates-prod" -SubscriptionId "12345678-1234-1234-1234-123456789012" -OpenAiServiceName "my-openai-service" -Location "West US 2"
#>

param(
    [Parameter(Mandatory = $false)]
    [ValidateSet("dev", "prod")]
    [string]$Environment = "dev",
    
    [Parameter(Mandatory = $false)]
    [string]$Location = "East US",
    
    [Parameter(Mandatory = $true)]
    [string]$ResourceGroup,
    
    [Parameter(Mandatory = $true)]
    [string]$SubscriptionId,
    
    [Parameter(Mandatory = $true)]
    [string]$OpenAiServiceName,
    
    [Parameter(Mandatory = $false)]
    [string]$AppName = "azure-updates-generator",
    
    [Parameter(Mandatory = $false)]
    [switch]$Help
)

# Show help if requested
if ($Help) {
    Get-Help $MyInvocation.MyCommand.Path -Detailed
    exit 0
}

# Colors for output
$Colors = @{
    Info    = "Green"
    Warning = "Yellow"
    Error   = "Red"
}

function Write-Status {
    param([string]$Message, [string]$Type = "Info")
    Write-Host "[$(Get-Date -Format 'HH:mm:ss')] " -NoNewline -ForegroundColor Gray
    Write-Host "[$Type] " -NoNewline -ForegroundColor $Colors[$Type]
    Write-Host $Message
}

function Test-Prerequisites {
    Write-Status "Checking prerequisites..." "Info"
    
    # Check Azure CLI
    if (-not (Get-Command az -ErrorAction SilentlyContinue)) {
        Write-Status "Azure CLI is not installed. Please install it first." "Error"
        Write-Status "Download from: https://docs.microsoft.com/en-us/cli/azure/install-azure-cli" "Info"
        exit 1
    }
    
    # Check .NET SDK
    if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
        Write-Status ".NET SDK is not installed. Please install .NET 8.0 SDK first." "Error"
        Write-Status "Download from: https://dotnet.microsoft.com/download" "Info"
        exit 1
    }
    
    # Check .NET version
    $dotnetVersion = dotnet --version
    if ($dotnetVersion -notmatch "^8\.") {
        Write-Status "Detected .NET version: $dotnetVersion" "Warning"
        Write-Status "This application requires .NET 8.0 SDK" "Warning"
    }
    
    Write-Status "Prerequisites check completed" "Info"
}

function Connect-ToAzure {
    Write-Status "Checking Azure login status..." "Info"
    
    try {
        $currentAccount = az account show --output json 2>$null | ConvertFrom-Json
        if (-not $currentAccount) {
            Write-Status "Logging in to Azure..." "Info"
            az login
            if ($LASTEXITCODE -ne 0) {
                Write-Status "Azure login failed" "Error"
                exit 1
            }
        }
        else {
            Write-Status "Already logged in as: $($currentAccount.user.name)" "Info"
        }
    }
    catch {
        Write-Status "Logging in to Azure..." "Info"
        az login
        if ($LASTEXITCODE -ne 0) {
            Write-Status "Azure login failed" "Error"
            exit 1
        }
    }
    
    Write-Status "Setting Azure subscription to: $SubscriptionId" "Info"
    az account set --subscription $SubscriptionId
    if ($LASTEXITCODE -ne 0) {
        Write-Status "Failed to set subscription" "Error"
        exit 1
    }
}

function Initialize-ResourceGroup {
    Write-Status "Checking if resource group exists..." "Info"
    
    $rg = az group show --name $ResourceGroup --output json 2>$null | ConvertFrom-Json
    if (-not $rg) {
        Write-Status "Creating resource group: $ResourceGroup" "Info"
        az group create --name $ResourceGroup --location $Location --output table
        if ($LASTEXITCODE -ne 0) {
            Write-Status "Failed to create resource group" "Error"
            exit 1
        }
    }
    else {
        Write-Status "Resource group $ResourceGroup already exists in $($rg.location)" "Info"
    }
}

function Test-OpenAiService {
    Write-Status "Verifying Azure OpenAI service..." "Info"
    
    $openAiService = az cognitiveservices account show --name $OpenAiServiceName --resource-group $ResourceGroup --output json 2>$null | ConvertFrom-Json
    if (-not $openAiService) {
        Write-Status "Azure OpenAI service '$OpenAiServiceName' not found in resource group '$ResourceGroup'" "Error"
        Write-Status "Please create the Azure OpenAI service first or use an existing one" "Warning"
        Write-Status "You can create one using:" "Info"
        Write-Host "  az cognitiveservices account create --name $OpenAiServiceName --resource-group $ResourceGroup --kind OpenAI --sku S0 --location '$Location'" -ForegroundColor Gray
        exit 1
    }
    
    Write-Status "Azure OpenAI service verified: $($openAiService.properties.endpoint)" "Info"
}

function Deploy-Infrastructure {
    Write-Status "Deploying infrastructure using Bicep..." "Info"
    
    $deploymentName = "$AppName-$Environment-$(Get-Date -Format 'yyyyMMddHHmmss')"
    $templateFile = "./infrastructure/main.bicep"
    $parametersFile = "./infrastructure/main.$Environment.parameters.json"
    
    if (-not (Test-Path $templateFile)) {
        Write-Status "Bicep template not found: $templateFile" "Error"
        exit 1
    }
    
    if (-not (Test-Path $parametersFile)) {
        Write-Status "Parameters file not found: $parametersFile" "Error"
        exit 1
    }
    
    Write-Status "Deployment name: $deploymentName" "Info"
    Write-Status "Template: $templateFile" "Info"
    Write-Status "Parameters: $parametersFile" "Info"
    
    az deployment group create `
        --resource-group $ResourceGroup `
        --template-file $templateFile `
        --parameters $parametersFile `
        --parameters openAiServiceName=$OpenAiServiceName `
        --parameters location=$Location `
        --parameters appName=$AppName `
        --name $deploymentName `
        --output table
    
    if ($LASTEXITCODE -ne 0) {
        Write-Status "Infrastructure deployment failed" "Error"
        exit 1
    }
    
    # Get function app name from deployment output
    $functionAppName = az deployment group show `
        --resource-group $ResourceGroup `
        --name $deploymentName `
        --query "properties.outputs.functionAppName.value" `
        --output tsv
    
    Write-Status "Infrastructure deployed successfully. Function App: $functionAppName" "Info"
    return $functionAppName
}

function Build-FunctionApp {
    Write-Status "Building .NET Function App..." "Info"
    
    $originalLocation = Get-Location
    try {
        Set-Location "src-dotnet"
        
        # Restore dependencies
        Write-Status "Restoring .NET dependencies..." "Info"
        dotnet restore
        if ($LASTEXITCODE -ne 0) {
            Write-Status "Failed to restore dependencies" "Error"
            exit 1
        }
        
        # Build the project
        Write-Status "Building the project..." "Info"
        dotnet build --configuration Release
        if ($LASTEXITCODE -ne 0) {
            Write-Status "Build failed" "Error"
            exit 1
        }
        
        # Publish the project
        Write-Status "Publishing the project..." "Info"
        if (Test-Path "./publish") {
            Remove-Item "./publish" -Recurse -Force
        }
        dotnet publish --configuration Release --output "./publish"
        if ($LASTEXITCODE -ne 0) {
            Write-Status "Publish failed" "Error"
            exit 1
        }
        
        return Resolve-Path "./publish"
    }
    finally {
        Set-Location $originalLocation
    }
}

function Deploy-FunctionApp {
    param([string]$FunctionAppName, [string]$PublishPath)
    
    Write-Status "Deploying Function App to Azure..." "Info"
    
    $originalLocation = Get-Location
    try {
        Set-Location $PublishPath
        
        # Create deployment package
        $zipFile = "../function-app.zip"
        if (Test-Path $zipFile) {
            Remove-Item $zipFile -Force
        }
        
        Write-Status "Creating deployment package..." "Info"
        Compress-Archive -Path ".\*" -DestinationPath $zipFile -Force
        
        Set-Location ".."
        
        # Deploy to Azure Functions
        Write-Status "Uploading to Azure Functions..." "Info"
        az functionapp deployment source config-zip `
            --resource-group $ResourceGroup `
            --name $FunctionAppName `
            --src "./function-app.zip"
        
        if ($LASTEXITCODE -ne 0) {
            Write-Status "Function app deployment failed" "Error"
            exit 1
        }
        
        # Clean up
        if (Test-Path "./function-app.zip") {
            Remove-Item "./function-app.zip" -Force
        }
    }
    finally {
        Set-Location $originalLocation
    }
}

function Test-Deployment {
    param([string]$FunctionAppName)
    
    Write-Status "Testing the deployment..." "Info"
    $functionUrl = "https://$FunctionAppName.azurewebsites.net/api/GetLatestUpdates"
    
    Write-Status "Waiting for function app to be ready..." "Info"
    Start-Sleep -Seconds 30
    
    try {
        $response = Invoke-WebRequest -Uri $functionUrl -Method Get -TimeoutSec 30 -ErrorAction Stop
        if ($response.StatusCode -eq 200) {
            Write-Status "✅ Function app is responding correctly" "Info"
        }
        else {
            Write-Status "⚠️ Function app returned status code: $($response.StatusCode)" "Warning"
        }
    }
    catch {
        Write-Status "⚠️ Function app might still be starting up. Please check the Azure portal for status." "Warning"
        Write-Status "Test URL: $functionUrl" "Info"
    }
}

# Main execution
try {
    Write-Status "Starting deployment with the following configuration:" "Info"
    Write-Host "  Environment: $Environment" -ForegroundColor Cyan
    Write-Host "  Location: $Location" -ForegroundColor Cyan
    Write-Host "  Resource Group: $ResourceGroup" -ForegroundColor Cyan
    Write-Host "  Subscription: $SubscriptionId" -ForegroundColor Cyan
    Write-Host "  OpenAI Service: $OpenAiServiceName" -ForegroundColor Cyan
    Write-Host "  App Name: $AppName" -ForegroundColor Cyan
    Write-Host ""
    
    Test-Prerequisites
    Connect-ToAzure
    Initialize-ResourceGroup
    Test-OpenAiService
    
    $functionAppName = Deploy-Infrastructure
    $publishPath = Build-FunctionApp
    Deploy-FunctionApp -FunctionAppName $functionAppName -PublishPath $publishPath
    
    Write-Status "Deployment completed successfully!" "Info"
    Write-Status "Function App URL: https://$functionAppName.azurewebsites.net" "Info"
    
    Test-Deployment -FunctionAppName $functionAppName
    
    Write-Status "Deployment script completed!" "Info"
    Write-Host ""
    Write-Host "Next steps:" -ForegroundColor Yellow
    Write-Host "1. Configure your Azure OpenAI API keys in the Function App settings" -ForegroundColor Gray
    Write-Host "2. Configure Microsoft Graph settings if using SharePoint integration" -ForegroundColor Gray
    Write-Host "3. Test the API endpoints using the provided URLs" -ForegroundColor Gray
    Write-Host "4. Monitor the application using Application Insights" -ForegroundColor Gray
}
catch {
    Write-Status "Deployment failed: $($_.Exception.Message)" "Error"
    exit 1
}