# Microsoft Sentinel Security Solution for HSO

A focused Microsoft Sentinel security solution designed specifically for [HSO](https://www.hso.com/), the Microsoft partner specializing in Dynamics 365, Power Platform, and Azure solutions. This offering provides essential security monitoring for HSO's client environments and internal operations.

## 🎯 Overview

This solution provides targeted Microsoft Sentinel security capabilities that address:

- **Core D365 Security**: Finance & Operations, Business Central, Sales, Marketing, Customer Service
- **Power Platform Protection**: Power Apps, Power BI, Power Automate, Power Pages security monitoring  
- **Partner-Specific Scenarios**: CSP operations, delegated admin access, multi-tenant environments
- **Integration Security**: Azure-D365 integrations, API access patterns, third-party connectors
- **Essential Compliance**: Core security frameworks without unnecessary complexity

## 🏗️ Architecture

### Solution Design

```mermaid
graph TD
    A[HSO Client Environments] --> B[Microsoft Sentinel]
    B --> C[D365 Security Monitoring]
    B --> D[Power Platform Security]
    B --> E[Partner Operations Security]
    
    C --> F[Finance & Operations]
    C --> G[Business Central]
    C --> H[Sales/Marketing/Service]
    
    D --> I[Power Apps]
    D --> J[Power BI]
    D --> K[Power Automate]
    D --> L[Power Pages]
    
    E --> M[CSP Operations]
    E --> N[Delegated Admin Access]
    E --> O[Multi-tenant Monitoring]
```

### Key Components

- **Essential Analytics Rules**: ~15 focused detection rules for critical D365 and Power Platform threats
- **Targeted Hunting Queries**: Specific queries for partner environments and D365 scenarios
- **Core Workbooks**: 2 essential dashboards for D365 and Power Platform security
- **Automated Response**: Key playbooks for common D365 and Power Platform incidents
- **Partner Security**: Specialized monitoring for CSP and delegated admin scenarios

## 🚀 Quick Start

### Prerequisites

- Azure subscription with Microsoft Sentinel workspace
- Terraform >= 1.5.0
- Azure CLI authenticated
- D365 and/or Power Platform environments to monitor

### Deployment

1. **Clone the repository**
   ```bash
   git clone https://github.com/lukemurraynz/temp.git
   cd temp
   ```

2. **Configure for your environment**
   ```bash
   cd terraform
   cp terraform.tfvars.example terraform.tfvars
   # Edit terraform.tfvars with your Sentinel workspace details
   ```

3. **Deploy the security solution**
   ```bash
   terraform init
   terraform plan
   terraform apply
   ```

## 🔒 Security Coverage

### Dynamics 365 Threats

- **Finance & Operations**: Unauthorized data access, privilege escalation, financial data manipulation
- **Business Central**: Role permission changes, suspicious database access, integration vulnerabilities  
- **Sales/Marketing/Service**: Lead data exfiltration, customer data access anomalies, unauthorized modifications

### Power Platform Threats

- **Power Apps**: Data connector abuse, unauthorized app sharing, environment access violations
- **Power BI**: Report sharing anomalies, data source access violations, workspace privilege escalation
- **Power Automate**: Suspicious flow modifications, unauthorized connector usage, data routing anomalies
- **Power Pages**: External access violations, authentication bypasses, data exposure risks

### Partner-Specific Security

- **CSP Operations**: Tenant access pattern monitoring, administrative action logging, cross-tenant activity tracking
- **Delegated Admin**: Privilege usage monitoring, client environment access tracking, suspicious administrative actions
- **Multi-tenant**: Environment isolation monitoring, cross-tenant data access detection, tenant boundary violations

## 📊 Compliance Framework

### Standards Supported

- **SOCI (System and Organisation Controls Integration)**
- **Essential 8**: Australian Cyber Security Centre guidelines
- **ASD's ISM**: Information Security Manual compliance
- **ISO27001**: International security management standards

See [Compliance Framework](docs/compliance-framework.md) for detailed mappings.

## 📊 What's Included

### 🏗️ Simple Deployment
- **Terraform Modules**: Streamlined deployment for existing Sentinel workspaces
- **Quick Setup**: Minimal configuration required to get started
- **HSO-Focused**: Tailored specifically for HSO's business model and client needs

### 🛡️ Essential Security Components
- **~15 Analytics Rules**: Focused detection for critical D365 and Power Platform threats
- **Targeted Hunting Queries**: Specific to partner environments and common D365 scenarios
- **2 Core Workbooks**: D365 Security Dashboard and Power Platform Monitoring
- **Key Playbooks**: Automated response for high-priority incidents

### 🌍 Partner-Optimized
- **CSP Monitoring**: Cloud Solution Provider operations and tenant management security
- **Multi-tenant Awareness**: Monitoring across multiple client environments
- **Delegated Admin Security**: Tracking and alerting on administrative access patterns
- **Global Applicability**: Suitable for HSO's international client base

### 🔍 Focused Threat Detection
- **D365-Specific**: Threats targeting Finance & Operations, Business Central, and customer engagement apps
- **Power Platform Security**: Comprehensive monitoring of Power Apps, Power BI, Power Automate, and Power Pages
- **Integration Points**: API security, connector monitoring, and third-party integration security
- **Real-time Response**: Fast detection and automated containment for critical threats

## 📚 Documentation

### Core Documentation
- [Deployment Guide](terraform/README.md) - Quick deployment steps and configuration
- [Security Coverage](docs/security-requirements.md) - Detailed threat coverage and detection capabilities
- [HSO Integration Guide](docs/hso-integration.md) - Partner-specific scenarios and best practices

### Technical Components
- [Analytics Rules](terraform/analytics-rules/) - Essential detection rules for D365 and Power Platform
- [Hunting Queries](terraform/hunting-queries/) - Targeted threat hunting for partner environments
- [Security Workbooks](terraform/workbooks/) - Core dashboards for D365 and Power Platform monitoring
- [Response Playbooks](terraform/playbooks/) - Automated incident response for critical scenarios

## 🤝 Support

### Getting Help

1. Review the [Deployment Guide](terraform/README.md) for quick setup
2. Check [Security Coverage](docs/security-requirements.md) for threat detection details
3. Contact HSO's security team for partner-specific guidance

### Contributing

1. Focus on D365 and Power Platform security scenarios relevant to HSO
2. Ensure compatibility with multi-tenant partner environments
3. Test with HSO's client environment patterns
4. Submit pull requests with clear business justification

## 📄 License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## 🏷️ Tags

`microsoft-sentinel` `hso` `dynamics365` `power-platform` `d365` `security` `terraform` `azure` `csp` `partner-security`