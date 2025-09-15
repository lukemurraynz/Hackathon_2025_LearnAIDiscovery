# Deployment Guide

This guide provides comprehensive instructions for deploying the Microsoft Learn AI Discovery system across all components.

## Prerequisites

- Node.js 18+ and npm
- TypeScript 5.0+
- Microsoft Azure subscription (for cloud deployment)
- OpenAI API key (for AI capabilities)
- GitHub account (for source code management)
- Chrome/Edge browser (for extension testing)

## Environment Setup

### 1. Clone and Setup

```bash
git clone <repository-url>
cd microsoft-learn-ai-discovery
npm install
```

### 2. Environment Variables

Create `.env` files in each component directory:

#### Root `.env`:
```env
# API Keys
OPENAI_API_KEY=your_openai_api_key
YOUTUBE_API_KEY=your_youtube_api_key
GITHUB_TOKEN=your_github_token

# Database (optional)
DATABASE_URL=your_database_connection_string

# Deployment
NODE_ENV=production
PORT=3000
```

#### Semantic Kernel `.env`:
```env
OPENAI_API_KEY=your_openai_api_key
AZURE_OPENAI_ENDPOINT=your_azure_openai_endpoint
AZURE_OPENAI_API_KEY=your_azure_openai_key
```

#### MCP Server `.env`:
```env
MCP_SERVER_PORT=3001
CONTENT_API_BASE_URL=https://api.microsoft.com
RATE_LIMIT_REQUESTS_PER_MINUTE=100
```

#### Frontend `.env`:
```env
VITE_API_BASE_URL=http://localhost:3001
VITE_MCP_SERVER_URL=ws://localhost:3001/ws
VITE_ENVIRONMENT=production
```

## Component Deployment

### 1. Semantic Kernel Service

The AI orchestration layer that processes content discovery requests.

```bash
cd src/semantic-kernel
npm install
npm run build
npm start
```

**Docker Deployment:**
```dockerfile
FROM node:18-alpine
WORKDIR /app
COPY package*.json ./
RUN npm ci --only=production
COPY dist ./dist
EXPOSE 3000
CMD ["npm", "start"]
```

**Azure Container Instances:**
```bash
az container create \
  --resource-group myResourceGroup \
  --name semantic-kernel-service \
  --image myregistry.azurecr.io/semantic-kernel:latest \
  --cpu 2 \
  --memory 4 \
  --ports 3000 \
  --environment-variables OPENAI_API_KEY=your_key
```

### 2. MCP Server

The Model Context Protocol server for content aggregation.

```bash
cd src/mcp-server
npm install
npm run build
npm start
```

**Systemd Service (Linux):**
```ini
[Unit]
Description=MCP Server for Microsoft Learn Discovery
After=network.target

[Service]
Type=simple
User=www-data
WorkingDirectory=/opt/microsoft-learn-discovery/src/mcp-server
ExecStart=/usr/bin/node dist/index.js
Restart=always
Environment=NODE_ENV=production
Environment=PORT=3001

[Install]
WantedBy=multi-user.target
```

**Azure App Service:**
```bash
az webapp create \
  --resource-group myResourceGroup \
  --plan myAppServicePlan \
  --name mcp-server-app \
  --runtime "NODE|18-lts"

az webapp deployment source config \
  --name mcp-server-app \
  --resource-group myResourceGroup \
  --repo-url https://github.com/your-repo/microsoft-learn-discovery \
  --branch main \
  --manual-integration
```

### 3. Frontend Application

React-based web application for content exploration.

```bash
cd src/frontend
npm install
npm run build
```

**Static Hosting (Azure Static Web Apps):**
```bash
# Install Azure CLI and Static Web Apps CLI
npm install -g @azure/static-web-apps-cli

# Deploy
swa deploy --app-location src/frontend --output-location dist
```

**GitHub Actions Deployment:**
```yaml
name: Deploy Frontend
on:
  push:
    branches: [main]

jobs:
  build-and-deploy:
    runs-on: ubuntu-latest
    steps:
    - uses: actions/checkout@v3
    - name: Setup Node.js
      uses: actions/setup-node@v3
      with:
        node-version: '18'
    - run: npm ci
      working-directory: src/frontend
    - run: npm run build
      working-directory: src/frontend
    - name: Deploy to Azure Static Web Apps
      uses: Azure/static-web-apps-deploy@v1
      with:
        azure_static_web_apps_api_token: ${{ secrets.AZURE_STATIC_WEB_APPS_API_TOKEN }}
        repo_token: ${{ secrets.GITHUB_TOKEN }}
        action: "upload"
        app_location: "src/frontend"
        output_location: "dist"
```

### 4. Browser Extension

Chrome/Edge extension for in-browser content discovery.

```bash
cd src/browser-extension
npm install
npm run build
```

**Chrome Web Store Deployment:**
1. Zip the `dist` folder
2. Upload to Chrome Developer Dashboard
3. Complete store listing
4. Submit for review

**Manual Installation (Development):**
1. Open Chrome/Edge
2. Navigate to `chrome://extensions/`
3. Enable "Developer mode"
4. Click "Load unpacked"
5. Select the `dist` folder

## Production Deployment Architecture

### Azure Infrastructure

```bash
# Resource Group
az group create --name microsoft-learn-discovery --location eastus

# App Service Plan
az appservice plan create \
  --name discovery-plan \
  --resource-group microsoft-learn-discovery \
  --sku B2 \
  --is-linux

# Container Registry
az acr create \
  --resource-group microsoft-learn-discovery \
  --name discoverregistry \
  --sku Basic

# Key Vault for secrets
az keyvault create \
  --name discovery-keyvault \
  --resource-group microsoft-learn-discovery \
  --location eastus

# Application Insights
az monitor app-insights component create \
  --app discovery-insights \
  --location eastus \
  --resource-group microsoft-learn-discovery
```

### Terraform Infrastructure (Optional)

```hcl
resource "azurerm_resource_group" "main" {
  name     = "microsoft-learn-discovery"
  location = "East US"
}

resource "azurerm_app_service_plan" "main" {
  name                = "discovery-plan"
  location            = azurerm_resource_group.main.location
  resource_group_name = azurerm_resource_group.main.name
  kind                = "Linux"
  reserved            = true

  sku {
    tier = "Basic"
    size = "B2"
  }
}

resource "azurerm_app_service" "mcp_server" {
  name                = "mcp-server-app"
  location            = azurerm_resource_group.main.location
  resource_group_name = azurerm_resource_group.main.name
  app_service_plan_id = azurerm_app_service_plan.main.id

  site_config {
    linux_fx_version = "NODE|18-lts"
  }

  app_settings = {
    "NODE_ENV" = "production"
    "PORT"     = "3001"
  }
}
```

## Security and Performance

### API Security

1. **Rate Limiting:**
```typescript
import rateLimit from 'express-rate-limit';

const limiter = rateLimit({
  windowMs: 15 * 60 * 1000, // 15 minutes
  max: 100 // limit each IP to 100 requests per windowMs
});

app.use('/api/', limiter);
```

2. **Input Validation:**
```typescript
import { body, validationResult } from 'express-validator';

app.post('/api/discover',
  body('mvpName').isLength({ min: 1 }).escape(),
  body('productFilter').optional().isAlpha(),
  (req, res) => {
    const errors = validationResult(req);
    if (!errors.isEmpty()) {
      return res.status(400).json({ errors: errors.array() });
    }
    // Process request
  }
);
```

### Performance Optimization

```typescript
import NodeCache from 'node-cache';

const cache = new NodeCache({ stdTTL: 600 }); // 10 minutes

app.get('/api/content/:id', (req, res) => {
  const cacheKey = `content_${req.params.id}`;
  const cached = cache.get(cacheKey);
  
  if (cached) {
    return res.json(cached);
  }
  
  // Fetch data and cache
  fetchContent(req.params.id).then(data => {
    cache.set(cacheKey, data);
    res.json(data);
  });
});
```

This deployment guide ensures a robust, scalable, and maintainable production environment for the Microsoft Learn AI Discovery system.