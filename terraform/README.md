# HSO Microsoft Sentinel Security Solution

## Quick Deployment Guide

This simplified deployment provides essential security monitoring for HSO's business model focused on Dynamics 365 and Power Platform environments.

## Prerequisites

- Azure subscription with Microsoft Sentinel workspace
- Terraform >= 1.5.0
- Azure CLI authenticated

## Deployment Steps

1. **Configure your environment**
   ```bash
   # Copy and edit the example configuration
   cp terraform.tfvars.example terraform.tfvars
   # Edit terraform.tfvars with your specific values
   ```

2. **Deploy the solution**
   ```bash
   terraform init
   terraform plan
   terraform apply
   ```

## What Gets Deployed

### Analytics Rules (5 total)
- **D365 Finance & Operations**: Suspicious data access detection
- **D365 Business Central**: Role permission change monitoring
- **Power Apps**: Data connector abuse detection
- **Power BI**: Unusual report sharing monitoring
- **CSP Partner Access**: Delegated admin access monitoring

### Hunting Queries (3 total)
- **D365 Cross-Platform Hunt**: Multi-app activity correlation
- **Power Platform Data Flow Hunt**: Data movement pattern analysis
- **Partner Tenant Access Hunt**: Multi-tenant access monitoring

### Security Workbooks (2 total)
- **D365 Security Dashboard**: Unified D365 security monitoring
- **Power Platform Security Dashboard**: Power Platform activity monitoring

### Response Playbooks (3 total)
- **D365 Incident Response**: High-priority D365 security incidents
- **Power Platform Data Protection**: Data exfiltration response
- **Partner Access Alert**: Unusual partner access notifications

## Configuration Options

Enable/disable component categories:
```hcl
enable_d365_rules = true            # D365 analytics rules
enable_power_platform_rules = true # Power Platform analytics rules  
enable_partner_rules = true        # Partner-specific rules
```

## Key Features

- **Simplified Architecture**: Single deployment scenario, streamlined components
- **HSO-Focused**: Tailored for Microsoft partner environments and D365/Power Platform scenarios
- **Essential Coverage**: Core security monitoring without overwhelming complexity
- **Partner-Aware**: Specific monitoring for CSP operations and multi-tenant scenarios

## Post-Deployment

1. **Verify Rules**: Check that analytics rules are enabled and triggering appropriately
2. **Review Workbooks**: Access workbooks through Azure Portal → Sentinel → Workbooks
3. **Test Playbooks**: Validate automated response capabilities
4. **Tune Thresholds**: Adjust detection thresholds based on your environment

## Support

- Review [Security Coverage](../docs/security-requirements.md) for detailed threat detection capabilities
- For HSO-specific guidance, contact the security team
- For technical issues, check Azure Sentinel documentation

---

*This solution is specifically designed for HSO's business model as a Microsoft partner specializing in D365 and Power Platform implementations.*