# Contributing to Azure Updates Solution

Thank you for your interest in contributing to the Azure Updates PowerPoint Generator! This document provides guidelines for contributing to the project.

## 🚀 Getting Started

### Prerequisites

- Python 3.9+
- Azure subscription with OpenAI service
- Microsoft 365 tenant with appropriate permissions
- Git and GitHub account

### Development Setup

1. **Fork and Clone**
   ```bash
   git clone https://github.com/yourusername/temp.git
   cd temp
   ```

2. **Create Virtual Environment**
   ```bash
   python -m venv venv
   source venv/bin/activate  # On Windows: venv\Scripts\activate
   ```

3. **Install Dependencies**
   ```bash
   pip install -r requirements.txt
   pip install -r requirements-dev.txt  # Development dependencies
   ```

4. **Configure Environment**
   ```bash
   cp .env.example .env
   # Edit .env with your configuration
   ```

5. **Run Tests**
   ```bash
   python test_functionality.py
   pytest tests/
   ```

## 📁 Project Structure

```
├── src/                    # Source code
│   ├── parsers/           # RSS and data parsing
│   ├── ai/                # AI content enrichment
│   ├── generators/        # PowerPoint generation
│   └── main.py           # Main orchestrator
├── azure_functions/       # Azure Functions deployment
├── tests/                # Test suite
├── docs/                 # Documentation
├── templates/            # PowerPoint templates
└── examples/             # Usage examples
```

## 🛠️ Development Guidelines

### Code Style

We use Python PEP 8 standards with the following tools:

```bash
# Format code
black src/ tests/

# Check linting
flake8 src/ tests/

# Type checking
mypy src/
```

### Commit Convention

Use conventional commits:

```
feat: add new PowerPoint template system
fix: resolve RSS parsing edge case
docs: update API documentation
test: add unit tests for content enricher
```

### Branch Naming

- `feature/description` - New features
- `bugfix/description` - Bug fixes
- `docs/description` - Documentation updates
- `refactor/description` - Code refactoring

## 🧪 Testing

### Unit Tests

```bash
# Run all tests
pytest

# Run specific test file
pytest tests/test_rss_parser.py

# Run with coverage
pytest --cov=src tests/
```

### Integration Tests

```bash
# Test with mock Azure services
python test_functionality.py

# Test RSS parsing (requires internet)
python demo_rss.py
```

### Performance Tests

```bash
# Load testing
python tests/test_performance.py
```

## 📝 Documentation

### API Documentation

Update docstrings following Google style:

```python
def generate_presentation(updates: List[AzureUpdate]) -> PresentationMetadata:
    """Generate PowerPoint presentation from Azure updates.
    
    Args:
        updates: List of Azure updates to include
        
    Returns:
        Metadata for the generated presentation
        
    Raises:
        ValueError: If updates list is empty
        APIError: If Azure services are unavailable
    """
```

### README Updates

When adding new features, update:
- Feature list
- Usage examples
- Configuration options
- Architecture diagrams

## 🔒 Security Guidelines

### Secrets Management

- Never commit secrets to version control
- Use Azure Key Vault for production
- Use `.env` files for development (gitignored)

### API Security

- Validate all inputs
- Use managed identities where possible
- Implement proper error handling
- Log security events

## 🐛 Bug Reports

When reporting bugs, include:

1. **Environment Information**
   - Python version
   - Operating system
   - Azure service versions

2. **Steps to Reproduce**
   - Exact commands run
   - Input data used
   - Expected vs actual behavior

3. **Error Information**
   - Complete error messages
   - Stack traces
   - Log files

## ✨ Feature Requests

For new features, provide:

1. **Use Case Description**
   - Problem being solved
   - Target audience
   - Success criteria

2. **Proposed Solution**
   - High-level approach
   - Alternative solutions considered
   - Implementation complexity

3. **Impact Assessment**
   - Benefits to users
   - Breaking changes
   - Performance implications

## 🔧 Pull Request Process

1. **Before Submitting**
   - Run all tests locally
   - Update documentation
   - Add/update tests for new code
   - Ensure code follows style guidelines

2. **PR Description Template**
   ```markdown
   ## Description
   Brief description of changes
   
   ## Type of Change
   - [ ] Bug fix
   - [ ] New feature
   - [ ] Breaking change
   - [ ] Documentation update
   
   ## Testing
   - [ ] Unit tests pass
   - [ ] Integration tests pass
   - [ ] Manual testing completed
   
   ## Checklist
   - [ ] Code follows style guidelines
   - [ ] Self-review completed
   - [ ] Documentation updated
   - [ ] No breaking changes (or marked as such)
   ```

3. **Review Process**
   - Code review by maintainers
   - Automated CI/CD checks
   - Integration testing
   - Approval and merge

## 🏗️ Architecture Contributions

### Adding New Components

When adding major components:

1. **Design Document**
   - Architecture overview
   - Integration points
   - Performance considerations
   - Security implications

2. **Implementation Plan**
   - Development phases
   - Testing strategy
   - Rollout plan
   - Rollback procedures

### Template Development

For new PowerPoint templates:

1. **Template Requirements**
   - Microsoft branding compliance
   - Accessibility standards
   - Multi-language support
   - Mobile compatibility

2. **Template Structure**
   ```
   templates/
   ├── template_name/
   │   ├── master.potx
   │   ├── config.json
   │   ├── preview.png
   │   └── README.md
   ```

## 🚀 Deployment Contributions

### Azure Functions

When modifying Azure Functions:

1. Test locally with Azure Functions Core Tools
2. Validate ARM/Bicep templates
3. Test in development environment
4. Document configuration changes

### Infrastructure as Code

For infrastructure changes:

1. Use Bicep templates
2. Include parameter validation
3. Add resource tagging
4. Document cost implications

## 📊 Performance Optimization

### Monitoring Contributions

When adding monitoring:

1. Use Application Insights
2. Add custom metrics for business KPIs
3. Create alerts for critical thresholds
4. Document dashboard configurations

### Performance Improvements

For performance enhancements:

1. Benchmark current performance
2. Implement changes incrementally
3. Measure improvement impact
4. Document optimization techniques

## 🌍 Internationalization

### Multi-language Support

When adding i18n features:

1. Use standard Python localization
2. Support RTL languages
3. Consider cultural differences
4. Test with various locales

## 🤝 Community Guidelines

### Code of Conduct

- Be respectful and inclusive
- Focus on constructive feedback
- Help newcomers get started
- Acknowledge contributions

### Communication Channels

- GitHub Issues for bugs and features
- GitHub Discussions for questions
- Pull Requests for code contributions
- Documentation updates for clarifications

## 📈 Release Process

### Version Management

We follow semantic versioning (semver):

- `MAJOR.MINOR.PATCH`
- Major: Breaking changes
- Minor: New features (backward compatible)
- Patch: Bug fixes

### Release Checklist

1. Update version numbers
2. Update CHANGELOG.md
3. Run full test suite
4. Update documentation
5. Create release notes
6. Tag release in Git
7. Deploy to production
8. Announce release

## 🏆 Recognition

Contributors will be recognized in:

- CONTRIBUTORS.md file
- Release notes
- Project documentation
- Annual contributor highlights

## 📞 Getting Help

If you need help:

1. Check existing documentation
2. Search GitHub Issues
3. Ask in GitHub Discussions
4. Contact maintainers directly

Thank you for contributing to Azure Updates Solution! 🎉