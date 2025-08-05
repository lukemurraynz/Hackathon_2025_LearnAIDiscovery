# Microsoft Sentinel HSO Offering

A comprehensive Microsoft Sentinel security offering designed for Hosted Service Organizations (HSO) with dual deployment scenarios and specialized focus on Entra ID and Dynamics 365 Business Applications attack vectors.

## 🎯 Overview

This offering provides a complete Microsoft Sentinel security solution that supports:

- **Scenario 1**: Integration with existing Microsoft Sentinel instances
- **Scenario 2**: New Microsoft Sentinel instance deployment
- Comprehensive coverage of Entra ID and Dynamics 365 attack vectors
- APAC compliance requirements (SOCI, Essential 8, ASD's ISM, ISO27001)
- Enterprise-grade RBAC and governance frameworks

## 🏗️ Architecture

### Deployment Scenarios

```mermaid
graph TD
    A[HSO Client] --> B{Deployment Choice}
    B -->|Existing Instance| C[Scenario 1: Extend Existing Sentinel]
    B -->|New Instance| D[Scenario 2: Deploy New Sentinel]
    
    C --> E[Configure Analytics Rules]
    D --> E
    E --> F[Deploy Hunting Queries]
    F --> G[Setup Workbooks]
    G --> H[Configure Playbooks]
    H --> I[Implement RBAC]
    I --> J[Setup JML Processes]
    J --> K[Enable Compliance Controls]
```

### Key Components

- **Analytics Rules**: Pre-configured detection rules for Entra ID and D365 threats
- **Hunting Queries**: Proactive threat hunting capabilities
- **Security Workbooks**: Comprehensive dashboards and reporting
- **Automated Playbooks**: Response automation for common attack scenarios
- **RBAC Framework**: Role-based access control with JML support
- **Compliance Controls**: SOCI, Essential 8, ISM, and ISO27001 alignment

## 🚀 Quick Start

### Prerequisites

- Azure subscription with appropriate permissions
- Terraform >= 1.5.0
- Azure CLI authenticated
- Microsoft Sentinel workspace (for Scenario 1) or permissions to create one

### Deployment

1. **Clone the repository**
   ```bash
   git clone https://github.com/lukemurraynz/temp.git
   cd temp
   ```

2. **Choose your deployment scenario**
   ```bash
   # For existing Sentinel instance
   cd terraform/scenarios/existing-deployment
   
   # For new Sentinel instance
   cd terraform/scenarios/new-deployment
   ```

3. **Configure variables**
   ```bash
   cp terraform.tfvars.example terraform.tfvars
   # Edit terraform.tfvars with your configuration
   ```

4. **Deploy**
   ```bash
   terraform init
   terraform plan
   terraform apply
   ```

## 📋 Value-Based Delivery (VBD)

This offering is structured as a comprehensive VBD package that includes:

- **Assessment Phase**: Current state analysis and gap identification
- **Design Phase**: Customized security architecture design
- **Implementation Phase**: Terraform-automated deployment
- **Operationalization Phase**: Training, documentation, and handover
- **Continuous Improvement**: Regular reviews and updates

See [Value-Based Delivery Guide](docs/value-based-delivery.md) for detailed information.

## 🔒 Security Features

### Threat Coverage

- **Entra ID Attack Vectors**
  - Privileged account compromise
  - Suspicious sign-in activities
  - MFA bypass attempts
  - Token manipulation
  - Identity federation attacks

- **Dynamics 365 Attack Vectors**
  - Data exfiltration attempts
  - Privilege escalation
  - Unauthorized access patterns
  - Business logic manipulation
  - Integration point vulnerabilities

### STRIDE Framework Implementation

Our security design follows the STRIDE framework:
- **S**poofing: Identity verification and authentication controls
- **T**ampering: Data integrity and audit controls
- **R**epudiation: Comprehensive logging and audit trails
- **I**nformation Disclosure: Data classification and access controls
- **D**enial of Service: Availability monitoring and controls
- **E**levation of Privilege: Privilege management and monitoring

## 📊 Compliance Framework

### Standards Supported

- **SOCI (System and Organisation Controls Integration)**
- **Essential 8**: Australian Cyber Security Centre guidelines
- **ASD's ISM**: Information Security Manual compliance
- **ISO27001**: International security management standards

See [Compliance Framework](docs/compliance-framework.md) for detailed mappings.

## 🔧 Components

### Terraform Modules

- [`sentinel-new/`](terraform/modules/sentinel-new/): Deploy new Sentinel instance
- [`sentinel-existing/`](terraform/modules/sentinel-existing/): Integrate with existing instance
- [`analytics-rules/`](terraform/shared/analytics-rules/): Security detection rules
- [`hunting-queries/`](terraform/shared/hunting-queries/): Threat hunting queries
- [`workbooks/`](terraform/shared/workbooks/): Security dashboards
- [`playbooks/`](terraform/shared/playbooks/): Automated response workflows

### Security & Governance

- [`rbac/`](security/rbac/): Role-based access control configurations
- [`jml-processes/`](security/jml-processes/): Joiners, Movers, Leavers workflows
- [`access-reviews/`](security/access-reviews/): Regular access review processes
- [`threat-models/`](security/threat-models/): STRIDE-based threat models

## 📚 Documentation

- [Value-Based Delivery Guide](docs/value-based-delivery.md)
- [Threat Modeling Framework](docs/threat-modeling.md)
- [Security Requirements](docs/security-requirements.md)
- [Onboarding Checklist](docs/onboarding-checklist.md)
- [Compliance Framework](docs/compliance-framework.md)

## 🤝 Support & Contribution

### Getting Help

1. Review the [Onboarding Checklist](docs/onboarding-checklist.md)
2. Check existing documentation
3. Contact the HSO security team

### Contributing

1. Follow security development practices
2. Ensure compliance with established frameworks
3. Update relevant documentation
4. Submit pull requests for review

## 📄 License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## 🏷️ Tags

`microsoft-sentinel` `security` `hso` `entra-id` `dynamics365` `terraform` `azure` `compliance` `soci` `essential8` `iso27001` `threat-hunting` `analytics-rules`