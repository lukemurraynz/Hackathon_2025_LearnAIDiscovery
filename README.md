# Microsoft Sentinel HSO Offering

A comprehensive Microsoft Sentinel offering designed for Hosted Service Organizations (HSO) with support for Dynamics 365 and Entra ID security monitoring.

## Overview

This offering provides two deployment scenarios:
1. **Existing Sentinel Instance** - Enhance an existing Microsoft Sentinel deployment
2. **New Sentinel Instance** - Deploy a complete new Microsoft Sentinel environment

## Features

- ✅ Terraform deployment using Azure Verified Modules
- ✅ Dynamics 365 and Entra ID threat detection
- ✅ RBAC and access management
- ✅ JML (Joiners, Movers, Leavers) workflows
- ✅ STRIDE threat modeling framework
- ✅ Compliance frameworks (SOCI, Essential 8, ISM, ISO27001)
- ✅ OWASP security controls
- ✅ Automated playbooks and hunting queries
- ✅ Security workbooks and dashboards

## Quick Start

### Prerequisites

- Azure subscription with appropriate permissions
- Terraform >= 1.5.0
- Azure CLI configured
- PowerShell (for some automation scripts)

### Deployment

1. **New Sentinel Instance**
   ```bash
   cd terraform/scenarios/new-sentinel
   terraform init
   terraform plan
   terraform apply
   ```

2. **Existing Sentinel Instance**
   ```bash
   cd terraform/scenarios/existing-sentinel
   terraform init
   terraform plan
   terraform apply
   ```

## Architecture

```
Microsoft Sentinel HSO Offering
├── Data Connectors (Entra ID, D365, Azure Activity)
├── Analytics Rules (Custom threat detection)
├── Hunting Queries (Proactive threat hunting)
├── Workbooks (Security dashboards)
├── Playbooks (Automated response)
├── RBAC (Role-based access control)
└── Compliance (Framework adherence)
```

## Directory Structure

```
.
├── terraform/
│   ├── modules/           # Reusable Terraform modules
│   ├── scenarios/         # Deployment scenarios
│   └── examples/          # Example configurations
├── security/
│   ├── analytics-rules/   # Sentinel analytics rules
│   ├── hunting-queries/   # KQL hunting queries
│   ├── workbooks/         # Security workbooks
│   └── playbooks/         # Logic Apps playbooks
├── compliance/
│   ├── frameworks/        # Compliance frameworks
│   └── assessments/       # Security assessments
├── governance/
│   ├── rbac/             # RBAC configurations
│   ├── jml/              # Joiners, Movers, Leavers
│   └── access-reviews/   # Access review workflows
└── docs/                 # Documentation
```

## Contributing

Please see [CONTRIBUTING.md](docs/CONTRIBUTING.md) for guidelines on contributing to this project.

## License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.