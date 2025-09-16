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
  Textarea,
} from '@fluentui/react-components';
import {
  SearchRegular,
  BookRegular,
  VideoRegular,
  DocumentRegular,
  AccessibilityRegular,
  TranslateRegular,
  RocketRegular,
  SendRegular,
  BrainCircuitRegular,
} from '@fluentui/react-icons';
import { LearnMascot } from '../components/LearnMascot';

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
    position: 'relative',
  },
  heroTitle: {
    marginBottom: '16px',
    color: tokens.colorNeutralForegroundOnBrand,
  },
  heroSubtitle: {
    fontSize: '18px',
    opacity: 0.9,
  },
  contentSection: {
    display: 'grid',
    gridTemplateColumns: '1fr 1fr',
    ...shorthands.gap('24px'),
    '@media (max-width: 768px)': {
      gridTemplateColumns: '1fr',
    },
  },
  chatInterface: {
    display: 'flex',
    flexDirection: 'column',
    ...shorthands.gap('16px'),
    ...shorthands.padding('24px'),
  },
  chatForm: {
    display: 'flex',
    flexDirection: 'column',
    ...shorthands.gap('16px'),
  },
  chatInput: {
    minHeight: '100px',
  },
  preferencesSection: {
    display: 'flex',
    flexDirection: 'column',
    ...shorthands.gap('12px'),
  },
  checkboxGroup: {
    display: 'flex',
    flexDirection: 'column',
    ...shorthands.gap('8px'),
    marginTop: '8px',
  },
  exampleQueries: {
    display: 'flex',
    flexDirection: 'column',
    ...shorthands.gap('8px'),
  },
  exampleQuery: {
    ...shorthands.padding('8px', '12px'),
    backgroundColor: tokens.colorNeutralBackground3,
    ...shorthands.borderRadius(tokens.borderRadiusMedium),
    cursor: 'pointer',
    fontSize: '14px',
    '&:hover': {
      backgroundColor: tokens.colorNeutralBackground2,
    },
  },
  responseArea: {
    ...shorthands.padding('16px'),
    backgroundColor: tokens.colorNeutralBackground1,
    ...shorthands.borderRadius(tokens.borderRadiusMedium),
    minHeight: '200px',
    whiteSpace: 'pre-wrap',
  },
  mascotContainer: {
    position: 'absolute',
    top: '16px',
    right: '16px',
  },
});

export const HomePage: React.FC = () => {
  const styles = useStyles();
  
  // Simplified state for chat interface
  const [message, setMessage] = useState('');
  const [response, setResponse] = useState('');
  const [isLoading, setIsLoading] = useState(false);
  
  // User preferences
  const [language, setLanguage] = useState('en');
  const [culturalContext, setCulturalContext] = useState('global');
  const [learningStyle, setLearningStyle] = useState('mixed');
  const [experienceLevel, setExperienceLevel] = useState('intermediate');
  const [accessibilityNeeds, setAccessibilityNeeds] = useState({
    captions: false,
    transcripts: false,
    screenReader: false,
    highContrast: false,
  });

  const handleAccessibilityChange = (need: keyof typeof accessibilityNeeds, checked: boolean) => {
    setAccessibilityNeeds(prev => ({
      ...prev,
      [need]: checked
    }));
  };

  const handleSendMessage = async () => {
    if (!message.trim()) return;
    
    setIsLoading(true);
    try {
      const preferences = {
        language,
        culturalContext,
        learningStyle,
        experienceLevel,
        accessibilityNeeds: Object.entries(accessibilityNeeds)
          .filter(([_, checked]) => checked)
          .map(([need, _]) => need)
      };

      const response = await fetch(`/api/contentdiscovery/chat`, {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
        },
        body: JSON.stringify({
          message,
          preferences
        }),
      });

      const data = await response.json();
      
      if (data.success) {
        setResponse(data.response);
      } else {
        setResponse(`Error: ${data.error}`);
      }
    } catch (error) {
      setResponse(`Error: ${error instanceof Error ? error.message : 'Unknown error'}`);
    }
    setIsLoading(false);
  };

  const exampleQueries = [
    "How do I get started with Azure DevOps for my team?",
    "Explain containerization concepts for beginners",
    "What are the best practices for Microsoft 365 security?",
    "How do I create accessible Power BI dashboards?",
    "Show me learning resources for TypeScript development"
  ];

  const handleExampleClick = (query: string) => {
    setMessage(query);
  };

  return (
    <div className={styles.container}>
      {/* Hero Section */}
      <div className={styles.hero}>
        <div className={styles.mascotContainer}>
          <LearnMascot 
            message="Ask me anything about Microsoft technologies! I'll help you find the best learning resources."
            showSpeechBubble={true}
          />
        </div>
        <Title1 className={styles.heroTitle}>
          Microsoft Learn AI Knowledge Discovery
        </Title1>
        <Text className={styles.heroSubtitle}>
          🤖 Intelligent learning guidance • 🌍 Cultural adaptation • ♿ Accessibility-first • 🔄 MCP Enhanced
        </Text>
        <Badge appearance="filled" color="important" style={{ marginTop: '16px' }}>
          🆕 Powered by Semantic Kernel with Microsoft Learn MCP Server
        </Badge>
      </div>

      {/* Main Content */}
      <div className={styles.contentSection}>
        {/* Chat Interface */}
        <Card className={styles.chatInterface}>
          <CardHeader>
            <Title2>
              <BrainCircuitRegular style={{ marginRight: '8px' }} />
              Knowledge Discovery Chat
            </Title2>
          </CardHeader>
          
          <div className={styles.chatForm}>
            <Textarea
              className={styles.chatInput}
              placeholder="Ask me anything about Microsoft technologies, development practices, or learning paths. I'll provide culturally adapted explanations and suggest the best resources..."
              value={message}
              onChange={(e) => setMessage(e.target.value)}
              aria-label="Knowledge discovery question"
              resize="vertical"
            />
            
            <Button
              appearance="primary"
              icon={<SendRegular />}
              onClick={handleSendMessage}
              disabled={isLoading || !message.trim()}
            >
              {isLoading ? 'Discovering...' : 'Discover Knowledge'}
            </Button>
          </div>

          {response && (
            <div className={styles.responseArea}>
              <Text weight="semibold" style={{ marginBottom: '12px', display: 'block' }}>
                💡 AI Response:
              </Text>
              {response}
            </div>
          )}

          <div className={styles.exampleQueries}>
            <Text weight="semibold">💭 Example Questions:</Text>
            {exampleQueries.map((query, index) => (
              <div
                key={index}
                className={styles.exampleQuery}
                onClick={() => handleExampleClick(query)}
              >
                {query}
              </div>
            ))}
          </div>
        </Card>

        {/* User Preferences */}
        <Card className={styles.preferencesSection}>
          <CardHeader>
            <Title2>
              <TranslateRegular style={{ marginRight: '8px' }} />
              Learning Preferences
            </Title2>
          </CardHeader>
          
          <div style={{ display: 'flex', flexDirection: 'column', gap: '16px' }}>
            <div>
              <Text weight="semibold">Language & Culture:</Text>
              <Dropdown
                placeholder="Language"
                value={language}
                onOptionSelect={(_, data) => setLanguage(data.optionValue || '')}
                style={{ marginTop: '8px' }}
              >
                <Option value="en">English</Option>
                <Option value="es">Spanish</Option>
                <Option value="fr">French</Option>
                <Option value="de">German</Option>
                <Option value="ja">Japanese</Option>
                <Option value="zh">Chinese (Simplified)</Option>
                <Option value="hi">Hindi</Option>
                <Option value="ar">Arabic</Option>
                <Option value="ko">Korean</Option>
                <Option value="it">Italian</Option>
                <Option value="nl">Dutch</Option>
                <Option value="ru">Russian</Option>
                <Option value="pl">Polish</Option>
                <Option value="pt">Portuguese</Option>
              </Dropdown>
              
              <Dropdown
                placeholder="Cultural Context"
                value={culturalContext}
                onOptionSelect={(_, data) => setCulturalContext(data.optionValue || '')}
                style={{ marginTop: '8px' }}
              >
                <Option value="global">Global</Option>
                <Option value="enterprise">Enterprise</Option>
                <Option value="academic">Academic</Option>
                <Option value="startup">Startup</Option>
                <Option value="government">Government</Option>
              </Dropdown>
            </div>

            <div>
              <Text weight="semibold">Learning Style:</Text>
              <Dropdown
                placeholder="Learning Style"
                value={learningStyle}
                onOptionSelect={(_, data) => setLearningStyle(data.optionValue || '')}
                style={{ marginTop: '8px' }}
              >
                <Option value="visual">Visual</Option>
                <Option value="auditory">Auditory</Option>
                <Option value="kinesthetic">Kinesthetic</Option>
                <Option value="reading">Reading/Writing</Option>
                <Option value="mixed">Mixed</Option>
              </Dropdown>
            </div>

            <div>
              <Text weight="semibold">Experience Level:</Text>
              <Dropdown
                placeholder="Experience Level"
                value={experienceLevel}
                onOptionSelect={(_, data) => setExperienceLevel(data.optionValue || '')}
                style={{ marginTop: '8px' }}
              >
                <Option value="beginner">Beginner</Option>
                <Option value="intermediate">Intermediate</Option>
                <Option value="advanced">Advanced</Option>
                <Option value="expert">Expert</Option>
              </Dropdown>
            </div>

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
          </div>
        </Card>
      </div>

      {/* Enhanced Features */}
      <Card style={{ marginTop: '24px', padding: '24px' }}>
        <Title2>✨ Key Features</Title2>
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(200px, 1fr))', gap: '16px', marginTop: '16px' }}>
          <div style={{ display: 'flex', alignItems: 'center', gap: '8px' }}>
            <BrainCircuitRegular />
            <Text>AI-Powered Discovery</Text>
          </div>
          <div style={{ display: 'flex', alignItems: 'center', gap: '8px' }}>
            <AccessibilityRegular />
            <Text>WCAG 2.1 AA Compliant</Text>
          </div>
          <div style={{ display: 'flex', alignItems: 'center', gap: '8px' }}>
            <TranslateRegular />
            <Text>14+ Languages</Text>
          </div>
          <div style={{ display: 'flex', alignItems: 'center', gap: '8px' }}>
            <DocumentRegular />
            <Text>MCP Server Integration</Text>
          </div>
          <div style={{ display: 'flex', alignItems: 'center', gap: '8px' }}>
            <BookRegular />
            <Text>Learning Style Adaptation</Text>
          </div>
          <div style={{ display: 'flex', alignItems: 'center', gap: '8px' }}>
            <RocketRegular />
            <Text>Enterprise Ready</Text>
          </div>
        </div>
      </Card>
    </div>
  );
};