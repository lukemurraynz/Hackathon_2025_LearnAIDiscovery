import React, { useState } from 'react';
import {
  Card,
  CardHeader,
  CardPreview,
  Button,
  Input,
  Dropdown,
  Option,
  Checkbox,
  Badge,
  Text,
  Title1,
  Title2,
  Body1,
  Caption1,
  makeStyles,
  tokens,
  shorthands,
} from '@fluentui/react-components';
import {
  SearchRegular,
  BookRegular,
  VideoRegular,
  DocumentRegular,
  AccessibilityRegular,
  TranslateRegular,
  RocketRegular,
} from '@fluentui/react-icons';

const useStyles = makeStyles({
  container: {
    display: 'flex',
    flexDirection: 'column',
    ...shorthands.gap('24px'),
    ...shorthands.padding('24px'),
    maxWidth: '1200px',
    margin: '0 auto',
  },
  hero: {
    textAlign: 'center',
    ...shorthands.padding('32px', '16px'),
    backgroundColor: tokens.colorBrandBackground2,
    ...shorthands.borderRadius(tokens.borderRadiusLarge),
    color: tokens.colorNeutralForegroundOnBrand,
  },
  heroTitle: {
    marginBottom: '16px',
    color: tokens.colorNeutralForegroundOnBrand,
  },
  heroSubtitle: {
    marginBottom: '24px',
    color: tokens.colorNeutralForegroundOnBrand,
  },
  badge: {
    marginBottom: '16px',
  },
  featuresGrid: {
    display: 'grid',
    gridTemplateColumns: 'repeat(auto-fit, minmax(350px, 1fr))',
    ...shorthands.gap('24px'),
  },
  contentSection: {
    display: 'grid',
    gridTemplateColumns: '1fr 2fr',
    ...shorthands.gap('32px'),
    '@media (max-width: 768px)': {
      gridTemplateColumns: '1fr',
    },
  },
  searchForm: {
    display: 'flex',
    flexDirection: 'column',
    ...shorthands.gap('16px'),
    ...shorthands.padding('24px'),
    backgroundColor: tokens.colorNeutralBackground1,
    ...shorthands.borderRadius(tokens.borderRadiusLarge),
    boxShadow: tokens.shadow8,
  },
  checkboxGroup: {
    display: 'flex',
    flexDirection: 'column',
    ...shorthands.gap('8px'),
  },
  enhancedFeatures: {
    ...shorthands.padding('24px'),
    backgroundColor: tokens.colorNeutralBackground2,
    ...shorthands.borderRadius(tokens.borderRadiusLarge),
  },
  featuresList: {
    display: 'flex',
    flexDirection: 'column',
    ...shorthands.gap('12px'),
    marginTop: '16px',
  },
  featureItem: {
    display: 'flex',
    alignItems: 'center',
    ...shorthands.gap('8px'),
  },
  mcpSection: {
    ...shorthands.padding('20px'),
    backgroundColor: tokens.colorBrandBackground,
    ...shorthands.borderRadius(tokens.borderRadiusLarge),
    marginTop: '24px',
  },
  mcpGrid: {
    display: 'grid',
    gridTemplateColumns: 'repeat(auto-fit, minmax(300px, 1fr))',
    ...shorthands.gap('16px'),
    marginTop: '16px',
  },
  backendInfo: {
    ...shorthands.padding('16px'),
    backgroundColor: tokens.colorBrandBackground2,
    ...shorthands.borderRadius(tokens.borderRadiusMedium),
    marginTop: '16px',
  },
});

const HomePage: React.FC = () => {
  const styles = useStyles();
  const [authorName, setAuthorName] = useState('');
  const [productFocus, setProductFocus] = useState('');
  const [language, setLanguage] = useState('english');
  const [accessibilityNeeds, setAccessibilityNeeds] = useState({
    captions: false,
    transcripts: false,
    screenReader: false,
    highContrast: false,
  });

  const handleAccessibilityChange = (key: string, checked: boolean) => {
    setAccessibilityNeeds(prev => ({ ...prev, [key]: checked }));
  };

  return (
    <div className={styles.container}>
      {/* Hero Section */}
      <div className={styles.hero}>
        <Badge size="large" color="important" className={styles.badge}>
          🆕 Enhanced with Microsoft Learn MCP Server integration for real-time official documentation access!
        </Badge>
        <Title1 className={styles.heroTitle}>Microsoft Learn AI Discovery</Title1>
        <Body1 className={styles.heroSubtitle}>
          Intelligent content discovery with accessibility support, powered by C# Semantic Kernel and official Microsoft Learn MCP Server
        </Body1>
      </div>

      {/* Main Content */}
      <div className={styles.contentSection}>
        {/* Search Form */}
        <Card className={styles.searchForm}>
          <CardHeader>
            <Title2>🎯 Content Discovery</Title2>
          </CardHeader>
          
          <Input
            placeholder="e.g., Luke Murray"
            value={authorName}
            onChange={(e) => setAuthorName(e.target.value)}
            contentBefore={<SearchRegular />}
            aria-label="Author/Creator Name"
          />
          
          <Dropdown
            placeholder="All Products"
            value={productFocus}
            onOptionSelect={(_, data) => setProductFocus(data.optionText || '')}
          >
            <Option value="all">All Products</Option>
            <Option value="azure">Azure</Option>
            <Option value="microsoft365">Microsoft 365</Option>
            <Option value="powerplatform">Power Platform</Option>
            <Option value="dynamics">Dynamics 365</Option>
            <Option value="security">Security</Option>
          </Dropdown>

          <Dropdown
            placeholder="Language Preference"
            value={language}
            onOptionSelect={(_, data) => setLanguage(data.optionText || '')}
          >
            <Option value="english">English</Option>
            <Option value="spanish">Spanish</Option>
            <Option value="french">French</Option>
            <Option value="german">German</Option>
            <Option value="japanese">Japanese</Option>
            <Option value="chinese">Chinese (Simplified)</Option>
          </Dropdown>

          <div>
            <Text weight="semibold">Accessibility Needs:</Text>
            <div className={styles.checkboxGroup}>
              <Checkbox
                label="Captions"
                checked={accessibilityNeeds.captions}
                onChange={(_, data) => handleAccessibilityChange('captions', !!data.checked)}
              />
              <Checkbox
                label="Transcripts"
                checked={accessibilityNeeds.transcripts}
                onChange={(_, data) => handleAccessibilityChange('transcripts', !!data.checked)}
              />
              <Checkbox
                label="Screen Reader"
                checked={accessibilityNeeds.screenReader}
                onChange={(_, data) => handleAccessibilityChange('screenReader', !!data.checked)}
              />
              <Checkbox
                label="High Contrast"
                checked={accessibilityNeeds.highContrast}
                onChange={(_, data) => handleAccessibilityChange('highContrast', !!data.checked)}
              />
            </div>
          </div>

          <Button appearance="primary" icon={<SearchRegular />}>
            Discover Content
          </Button>
          
          <Button appearance="secondary" icon={<AccessibilityRegular />}>
            Check Page Accessibility
          </Button>
        </Card>

        {/* Enhanced Features */}
        <div className={styles.enhancedFeatures}>
          <Title2>📚 Enhanced Features</Title2>
          <div className={styles.featuresList}>
            <div className={styles.featureItem}>
              <RocketRegular />
              <Text><strong>Microsoft Learn MCP Server Integration</strong> - Real-time official documentation access</Text>
            </div>
            <div className={styles.featureItem}>
              <SearchRegular />
              <Text><strong>AI-Powered Analysis</strong> - GPT-4 powered content discovery and categorization</Text>
            </div>
            <div className={styles.featureItem}>
              <AccessibilityRegular />
              <Text><strong>WCAG 2.1 AA Compliance</strong> - Full accessibility support and auditing</Text>
            </div>
            <div className={styles.featureItem}>
              <TranslateRegular />
              <Text><strong>14+ Languages</strong> - Multilingual content discovery and cultural adaptation</Text>
            </div>
            <div className={styles.featureItem}>
              <BookRegular />
              <Text><strong>Learning Style Accommodation</strong> - Personalized content for different learning preferences</Text>
            </div>
            <div className={styles.featureItem}>
              <VideoRegular />
              <Text><strong>Real-time Search</strong> - Live search across Microsoft Learn, YouTube, GitHub, and blogs</Text>
            </div>
            <div className={styles.featureItem}>
              <DocumentRegular />
              <Text><strong>Quality Assessment</strong> - Automated content quality and accessibility scoring</Text>
            </div>
            <div className={styles.featureItem}>
              <RocketRegular />
              <Text><strong>Enterprise Integration</strong> - M365 Copilot prompts and Azure deployment ready</Text>
            </div>
          </div>
        </div>
      </div>

      {/* MCP Server Capabilities */}
      <div className={styles.mcpSection}>
        <Title2>🔧 MCP Server Capabilities</Title2>
        <div className={styles.mcpGrid}>
          <Card>
            <CardHeader>
              <Title2>Microsoft Docs Search</Title2>
              <Caption1>POST /api/contentdiscovery/mcp/search</Caption1>
            </CardHeader>
            <CardPreview>
              <Text>Semantic search against official Microsoft Learn documentation with real-time updates.</Text>
            </CardPreview>
          </Card>
          
          <Card>
            <CardHeader>
              <Title2>Microsoft Docs Fetch</Title2>
              <Caption1>POST /api/contentdiscovery/mcp/fetch</Caption1>
            </CardHeader>
            <CardPreview>
              <Text>Fetches and converts Microsoft Learn pages to markdown format for analysis.</Text>
            </CardPreview>
          </Card>
        </div>

        <div className={styles.backendInfo}>
          <Title2>🚀 C# Semantic Kernel Backend</Title2>
          <Text>
            Now powered by official Microsoft Semantic Kernel for .NET with enterprise-grade reliability, performance 
            optimization (~120ms response times), and full TypeScript-to-C# migration completed.
          </Text>
        </div>
      </div>

      {/* Learning Journey Section */}
      <Card className={styles.searchForm}>
        <CardHeader>
          <Title2>🎓 Learning Journey</Title2>
        </CardHeader>
        
        <Input
          placeholder="e.g., Azure DevOps"
          aria-label="Learning Topic"
        />
        
        <Dropdown placeholder="Current Level">
          <Option value="beginner">Beginner</Option>
          <Option value="intermediate">Intermediate</Option>
          <Option value="advanced">Advanced</Option>
          <Option value="expert">Expert</Option>
        </Dropdown>

        <Dropdown placeholder="Learning Style">
          <Option value="visual">Visual</Option>
          <Option value="auditory">Auditory</Option>
          <Option value="kinesthetic">Kinesthetic</Option>
          <Option value="reading">Reading/Writing</Option>
          <Option value="mixed">Mixed</Option>
        </Dropdown>

        <Button appearance="primary" icon={<BookRegular />}>
          Create Learning Journey
        </Button>
      </Card>
    </div>
  );
};

export default HomePage;