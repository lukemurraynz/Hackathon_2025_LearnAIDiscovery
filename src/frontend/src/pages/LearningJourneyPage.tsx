import React from 'react';
import axios from 'axios';
import {
  webLightTheme,
  webDarkTheme,
  makeStyles,
  Body1,
  Title2,
  Title3,
  Title1,
  Input,
  Label,
  Button,
  Card,
  CardHeader,
  CardPreview,
  CardFooter,
  Text,
  Badge,
  ProgressBar,
  Checkbox,
  Dropdown,
  Option,
  Switch,
  Textarea,
  MessageBar,
  MessageBarBody,
  MessageBarTitle,
  Divider,
  Link,
  Spinner,
  tokens
} from '@fluentui/react-components';
import {
  PlayFilled,
  CheckmarkFilled,
  ArrowRightFilled,
  ArrowLeftFilled,
  SpeakerMuteFilled,
  BookInformationFilled,
  EyeFilled,
  PersonRunningFilled
} from '@fluentui/react-icons';

type Phase = {
  phase: string;
  difficultyRange: string;
  estimatedDuration: string;
  learningObjectives: string[];
  contentTypes: string[];
  assessmentMethods: string[];
  accessibilityFeatures: string[];
};

type LearningJourneyPlan = {
  topic: string;
  totalEstimatedTime: string;
  phases: Phase[];
  prerequisites: string[];
  nextSteps: string[];
  confidenceLevel: string;
};

type LearningJourneyResponse = {
  learningJourney: LearningJourneyPlan;
  sources: Array<{
    title: string;
    url: string;
    description: string;
    source: string;
  }>;
};

const useStyles = makeStyles({
  container: {
    padding: tokens.spacingVerticalXXL,
    maxWidth: '1200px',
    margin: '0 auto'
  },
  // When cognitive support is enabled, we elevate the main content above an overlay
  focusContainer: {
    position: 'relative',
    zIndex: 1001,
    outline: `3px solid ${tokens.colorBrandStroke1}`,
    borderRadius: tokens.borderRadiusLarge,
    boxShadow: tokens.shadow16,
    backgroundColor: tokens.colorNeutralBackground1
  },
  // Full-screen dimming overlay to reduce distractions
  focusOverlay: {
    position: 'fixed',
    top: 0,
    left: 0,
    right: 0,
    bottom: 0,
    backgroundColor: 'rgba(0, 0, 0, 0.55)',
    zIndex: 1000
  },
  formGrid: {
    display: 'grid',
    gap: tokens.spacingVerticalM,
    gridTemplateColumns: 'repeat(2, minmax(260px, 1fr))',
    marginBottom: tokens.spacingVerticalL
  },
  formField: {
    display: 'flex',
    flexDirection: 'column',
    gap: tokens.spacingVerticalXXS
  },
  fullSpan: {
    gridColumn: '1 / -1'
  },
  journeyOverview: {
    background: `linear-gradient(135deg, ${tokens.colorBrandBackground2}, ${tokens.colorBrandBackground})`,
    padding: tokens.spacingVerticalXL,
    borderRadius: tokens.borderRadiusLarge,
    marginBottom: tokens.spacingVerticalL,
    color: tokens.colorNeutralForegroundOnBrand
  },
  journeyOverviewEnhanced: {
    background: `linear-gradient(135deg, ${tokens.colorBrandBackground2}, ${tokens.colorBrandBackground})`,
    padding: tokens.spacingVerticalXL,
    borderRadius: tokens.borderRadiusLarge,
    marginBottom: tokens.spacingVerticalL,
    color: tokens.colorNeutralForegroundOnBrand,
    border: `3px solid ${tokens.colorPaletteYellowBorder1}`,
    boxShadow: tokens.shadow16
  },
  progressSection: {
    marginBottom: tokens.spacingVerticalL,
    padding: tokens.spacingVerticalL,
    borderRadius: tokens.borderRadiusLarge,
    border: `2px dashed ${tokens.colorBrandStroke1}`
  },
  progressSectionEnhanced: {
    marginBottom: tokens.spacingVerticalL,
    padding: tokens.spacingVerticalL,
    borderRadius: tokens.borderRadiusLarge,
    border: `2px dashed ${tokens.colorBrandStroke1}`,
    background: tokens.colorNeutralBackground2,
    boxShadow: tokens.shadow8
  },
  phaseCard: {
    marginBottom: tokens.spacingVerticalL,
    border: `2px solid ${tokens.colorBrandStroke1}`,
    borderRadius: tokens.borderRadiusLarge,
    padding: tokens.spacingVerticalXL
  },
  phaseCardEnhanced: {
    marginBottom: tokens.spacingVerticalL,
    border: `3px solid ${tokens.colorBrandStroke1}`,
    borderRadius: tokens.borderRadiusLarge,
    padding: tokens.spacingVerticalXL,
    background: `linear-gradient(145deg, ${tokens.colorNeutralBackground1}, ${tokens.colorNeutralBackground2})`,
    boxShadow: tokens.shadow16
  },
  contentTypesBadge: {
    margin: tokens.spacingHorizontalXS,
    background: tokens.colorPaletteGreenBackground3,
    color: tokens.colorPaletteGreenForeground3
  },
  assessmentBadge: {
    margin: tokens.spacingHorizontalXS,
    background: tokens.colorPaletteDarkOrangeBorder2,
    color: tokens.colorPaletteDarkOrangeForeground2
  },
  accessibilityBadge: {
    margin: tokens.spacingHorizontalXS,
    background: tokens.colorPalettePurpleBackground2,
    color: tokens.colorPalettePurpleForeground2
  },
  buttonPrimary: {
    marginRight: tokens.spacingHorizontalM
  },
  buttonPrimaryEnhanced: {
    marginRight: tokens.spacingHorizontalM,
    padding: `${tokens.spacingVerticalM} ${tokens.spacingHorizontalXL}`,
    fontSize: tokens.fontSizeBase300,
    fontWeight: tokens.fontWeightSemibold,
    boxShadow: tokens.shadow8
  },
  resourceCard: {
    marginBottom: tokens.spacingVerticalM,
    border: `1px solid ${tokens.colorNeutralStroke2}`,
    borderRadius: tokens.borderRadiusLarge
  },
  resourceCardEnhanced: {
    marginBottom: tokens.spacingVerticalM,
    border: `2px solid ${tokens.colorNeutralStroke2}`,
    borderRadius: tokens.borderRadiusLarge,
    background: `linear-gradient(135deg, ${tokens.colorNeutralBackground1}, ${tokens.colorNeutralBackground2})`,
    boxShadow: tokens.shadow8
  },
  completionCard: {
    background: `linear-gradient(135deg, ${tokens.colorPaletteGreenBackground2}, ${tokens.colorPaletteGreenBackground3})`,
    color: tokens.colorPaletteGreenForeground1,
    padding: tokens.spacingVerticalXL,
    borderRadius: tokens.borderRadiusLarge,
    textAlign: 'center' as const,
    marginBottom: tokens.spacingVerticalL
  }
});

interface LearningJourneyPageProps {
  onMascotContextChange: (context: 'search' | 'accessibility' | 'journey' | 'general') => void;
}

const LearningJourneyPage: React.FC<LearningJourneyPageProps> = ({ onMascotContextChange }) => {
  const styles = useStyles();
  
  React.useEffect(() => {
    onMascotContextChange('journey');
  }, [onMascotContextChange]);

  const [topic, setTopic] = React.useState('Microsoft Azure');
  const [currentLevel, setCurrentLevel] = React.useState<'beginner'|'intermediate'|'advanced'>('beginner');
  const [targetLevel, setTargetLevel] = React.useState<'intermediate'|'advanced'>('advanced');
  const [learningStyle, setLearningStyle] = React.useState('mixed');
  const [language, setLanguage] = React.useState('en');
  const [timeConstraints, setTimeConstraints] = React.useState('6 weeks');
  const [accessibilityNeeds, setAccessibilityNeeds] = React.useState<string[]>([]);
  const [loading, setLoading] = React.useState(false);
  const [error, setError] = React.useState<string | null>(null);
  const [result, setResult] = React.useState<LearningJourneyResponse | null>(null);
  const [activePhase, setActivePhase] = React.useState(0);
  const [completedPhases, setCompletedPhases] = React.useState<number[]>([]);
  const [showSources, setShowSources] = React.useState(false);

  // Derived accessibility flags
  const hasHearingSupport = accessibilityNeeds.includes('hearing');
  const hasVisualSupport = accessibilityNeeds.includes('visual');
  const hasMotorSupport = accessibilityNeeds.includes('motor');
  const hasCognitiveSupport = accessibilityNeeds.includes('cognitive');

  const toggleAcc = (need: string) => {
    setAccessibilityNeeds((prev) => prev.includes(need) ? prev.filter(n => n !== need) : [...prev, need]);
  };

  const createJourney = async () => {
    setLoading(true);
    setError(null);
    setResult(null);
    setActivePhase(0);
    setCompletedPhases([]);
    try {
      const res = await axios.post('/api/contentdiscovery/learning-journey', {
        topic,
        currentLevel,
        targetLevel,
        learningStyle,
        language,
        accessibilityNeeds,
        timeConstraints
      });
      if (res.data?.success) {
        setResult(res.data.result as LearningJourneyResponse);
      } else {
        setError(res.data?.error ?? 'Unknown error');
      }
    } catch (e: any) {
      setError(e?.response?.data?.error ?? e.message ?? 'Request failed');
    } finally {
      setLoading(false);
    }
  };

  const markPhaseCompleted = (phaseIndex: number) => {
    if (!completedPhases.includes(phaseIndex)) {
      setCompletedPhases(prev => [...prev, phaseIndex]);
    }
    // Auto-advance to next phase if available
    if (result && phaseIndex < result.learningJourney.phases.length - 1) {
      setActivePhase(phaseIndex + 1);
    }
  };

  const speakText = (text: string) => {
    if ('speechSynthesis' in window) {
      const utterance = new SpeechSynthesisUtterance(text);
      utterance.rate = 0.8;
      utterance.pitch = 1;
      speechSynthesis.speak(utterance);
    }
  };

  // Keyboard shortcuts to support motor impairments (optional but helpful)
  React.useEffect(() => {
    if (!result || !hasMotorSupport) return;
    const handler = (e: KeyboardEvent) => {
      // Alt+Right: next phase
      if (e.altKey && e.key === 'ArrowRight') {
        e.preventDefault();
        setActivePhase((prev) => (result && prev < result.learningJourney.phases.length - 1 ? prev + 1 : prev));
      }
      // Alt+Left: previous phase
      if (e.altKey && e.key === 'ArrowLeft') {
        e.preventDefault();
        setActivePhase((prev) => (prev > 0 ? prev - 1 : prev));
      }
      // Alt+Enter: mark current phase completed
      if (e.altKey && (e.key === 'Enter' || e.key === 'Return')) {
        e.preventDefault();
        markPhaseCompleted(activePhase);
      }
    };
    window.addEventListener('keydown', handler);
    return () => window.removeEventListener('keydown', handler);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [result, hasMotorSupport, activePhase]);

  const getPhaseIcon = (phase: string) => {
    switch (phase.toLowerCase()) {
      case 'foundation': return '🏗️';
      case 'skill building': return '⚡';
      case 'mastery': return '🎯';
      default: return '📚';
    }
  };

  const getPhaseColor = (phaseIndex: number) => {
    if (completedPhases.includes(phaseIndex)) return tokens.colorPaletteGreenBackground3;
    if (phaseIndex === activePhase) return tokens.colorBrandBackground;
    return tokens.colorNeutralBackground3;
  };

  // Filter learning resources relevant to the current phase
  const getPhaseRelevantResources = (phaseIndex: number) => {
    if (!result?.sources) return [];
    
    const currentPhase = result.learningJourney.phases[phaseIndex];
    if (!currentPhase) return [];
    
    const phaseKeywords = [
      currentPhase.phase.toLowerCase(),
      ...currentPhase.contentTypes.map(t => t.toLowerCase()),
      ...currentPhase.learningObjectives.map(obj => obj.toLowerCase().split(' ')).flat()
    ];
    
    // Score resources based on relevance to current phase
    const scoredResources = result.sources.map(source => {
      let relevanceScore = 0;
      const sourceText = `${source.title} ${source.description}`.toLowerCase();
      
      phaseKeywords.forEach(keyword => {
        if (sourceText.includes(keyword)) {
          relevanceScore += 1;
        }
      });
      
      // Boost Microsoft Learn sources slightly
      if (source.source.toLowerCase().includes('microsoft learn')) {
        relevanceScore += 0.5;
      }
      
      return { ...source, phaseRelevanceScore: relevanceScore };
    });
    
    // Return top 3 most relevant resources for the phase
    return scoredResources
      .filter(s => s.phaseRelevanceScore > 0)
      .sort((a, b) => b.phaseRelevanceScore - a.phaseRelevanceScore)
      .slice(0, 3);
  };

  // Control sizes for accessibility
  const controlSize = hasMotorSupport ? 'large' : 'medium';

  return (
    <>
      {/* Cognitive focus overlay to reduce distractions */}
      {hasCognitiveSupport && <div aria-hidden="true" className={styles.focusOverlay} />}
      <div
        className={hasCognitiveSupport ? `${styles.container} ${styles.focusContainer}` : styles.container}
        style={hasCognitiveSupport ? { fontSize: tokens.fontSizeBase300, lineHeight: '1.6' } : undefined}
      >
        <Title2>🗺️ Learning Journey</Title2>
        <Body1>Create personalized learning paths based on your preferences and accessibility needs. This uses Microsoft Learn as the primary source via MCP.</Body1>

        <div className={styles.formGrid} role="group" aria-labelledby="journey-form-label">
          <div className={styles.formField}>
            <Label htmlFor="topic">Topic</Label>
            <Input 
              id="topic"
              value={topic} 
              onChange={(e, data) => setTopic(data.value)}
              size={controlSize as any}
              style={hasMotorSupport ? { minHeight: 44 } : undefined}
            />
          </div>
          <div className={styles.formField}>
            <Label htmlFor="language">Language</Label>
            <Dropdown 
              id="language"
              value={language}
              selectedOptions={[language]}
              onOptionSelect={(e, data) => setLanguage(data.optionValue || 'en')}
              size={controlSize as any}
            >
              <Option value="en">English</Option>
              <Option value="es">Spanish</Option>
              <Option value="fr">French</Option>
              <Option value="de">German</Option>
              <Option value="ja">Japanese</Option>
              <Option value="pt">Portuguese</Option>
              <Option value="zh">Chinese (Simplified)</Option>
              <Option value="hi">Hindi</Option>
            </Dropdown>
          </div>
          <div className={styles.formField}>
            <Label htmlFor="currentLevel">Current level</Label>
            <Dropdown 
              id="currentLevel"
              value={currentLevel}
              selectedOptions={[currentLevel]}
              onOptionSelect={(e, data) => setCurrentLevel(data.optionValue as any)}
              size={controlSize as any}
            >
              <Option value="beginner">Beginner</Option>
              <Option value="intermediate">Intermediate</Option>
              <Option value="advanced">Advanced</Option>
            </Dropdown>
          </div>
          <div className={styles.formField}>
            <Label htmlFor="targetLevel">Target level</Label>
            <Dropdown 
              id="targetLevel"
              value={targetLevel}
              selectedOptions={[targetLevel]}
              onOptionSelect={(e, data) => setTargetLevel(data.optionValue as any)}
              size={controlSize as any}
            >
              <Option value="intermediate">Intermediate</Option>
              <Option value="advanced">Advanced</Option>
            </Dropdown>
          </div>
          <div className={styles.formField}>
            <Label htmlFor="learningStyle">Learning style</Label>
            <Dropdown 
              id="learningStyle"
              value={learningStyle}
              selectedOptions={[learningStyle]}
              onOptionSelect={(e, data) => setLearningStyle(data.optionValue || 'mixed')}
              size={controlSize as any}
            >
              <Option value="mixed">Mixed</Option>
              <Option value="visual">Visual</Option>
              <Option value="auditory">Auditory</Option>
              <Option value="kinesthetic">Kinesthetic</Option>
              <Option value="reading">Reading/Writing</Option>
            </Dropdown>
          </div>
          <div className={styles.formField}>
            <Label htmlFor="timeConstraints">Time constraints</Label>
            <Input 
              id="timeConstraints"
              value={timeConstraints} 
              onChange={(e, data) => setTimeConstraints(data.value)}
              size={controlSize as any}
              style={hasMotorSupport ? { minHeight: 44 } : undefined}
            />
          </div>
          {/* Form actions full-row */}
          <div className={styles.fullSpan} style={{ display: 'flex', alignItems: 'center' }}>
            <div style={{ width: '100%' }} />
          </div>
        </div>

        <div style={{ marginBottom: tokens.spacingVerticalM }}>
          <Label>Accessibility needs</Label>
          <div style={{ display: 'flex', gap: hasMotorSupport ? tokens.spacingHorizontalXL : tokens.spacingHorizontalL, flexWrap: 'wrap', alignItems: 'center' }}>
            <Checkbox 
              checked={accessibilityNeeds.includes('visual')} 
              onChange={() => toggleAcc('visual')}
              label="Visual"
              aria-describedby="acc-visual-desc"
              style={hasMotorSupport ? { transform: 'scale(1.15)', transformOrigin: 'left center' } : undefined}
            />
            <Checkbox 
              checked={accessibilityNeeds.includes('hearing')} 
              onChange={() => toggleAcc('hearing')}
              label="Hearing"
              aria-describedby="acc-hearing-desc"
              style={hasMotorSupport ? { transform: 'scale(1.15)', transformOrigin: 'left center' } : undefined}
            />
            <Checkbox 
              checked={accessibilityNeeds.includes('motor')} 
              onChange={() => toggleAcc('motor')}
              label="Motor"
              aria-describedby="acc-motor-desc"
              style={hasMotorSupport ? { transform: 'scale(1.2)', transformOrigin: 'left center' } : undefined}
            />
            <Checkbox 
              checked={accessibilityNeeds.includes('cognitive')} 
              onChange={() => toggleAcc('cognitive')}
              label="Cognitive"
              aria-describedby="acc-cognitive-desc"
              style={hasMotorSupport ? { transform: 'scale(1.2)', transformOrigin: 'left center' } : undefined}
            />
          </div>
          {/* Hidden descriptions for screen readers */}
          <div style={{ position: 'absolute', left: -10000, width: 1, height: 1, overflow: 'hidden' }}>
            <span id="acc-visual-desc">Adjusts contrast, sizes, and highlights to improve visibility of key elements.</span>
            <span id="acc-hearing-desc">Enables text-to-speech for summaries and resources.</span>
            <span id="acc-motor-desc">Increases control sizes and spacing. Keyboard shortcuts: Alt+Left/Right to navigate phases, Alt+Enter to mark complete.</span>
            <span id="acc-cognitive-desc">Simplifies layout, increases font and line-height, and collapses non-essential sections.</span>
          </div>
        </div>

        <Button 
          appearance="primary" 
          onClick={createJourney} 
          disabled={loading}
          icon={loading ? <Spinner size="tiny" /> : <PlayFilled />}
          className={hasVisualSupport ? styles.buttonPrimaryEnhanced : styles.buttonPrimary}
          size={controlSize as any}
        >
          {loading ? 'Creating…' : 'Create learning journey'}
        </Button>

        {error && (
          <MessageBar intent="error" style={{ marginTop: tokens.spacingVerticalM }}>
            <MessageBarBody>{error}</MessageBarBody>
          </MessageBar>
        )}

        {result && (
          <div style={{ marginTop: tokens.spacingVerticalL }}>
            {/* Journey Overview */}
            <Card className={hasVisualSupport ? styles.journeyOverviewEnhanced : styles.journeyOverview}>
              <CardHeader
                header={
                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                    <div>
                      <Title3 style={{ margin: 0, color: 'inherit' }}>📋 {result.learningJourney.topic}</Title3>
                      <Text style={{ color: 'inherit', opacity: 0.9 }}>
                        ⏱️ {result.learningJourney.totalEstimatedTime} • 🎯 Confidence: {result.learningJourney.confidenceLevel}
                      </Text>
                    </div>
                    {hasHearingSupport && (
                      <Button 
                        appearance="subtle"
                        icon={<SpeakerMuteFilled />}
                        onClick={() => speakText(`Learning journey for ${result.learningJourney.topic}. Duration: ${result.learningJourney.totalEstimatedTime}. Confidence level: ${result.learningJourney.confidenceLevel}`)}
                        style={{ color: 'inherit' }}
                        size={controlSize as any}
                      >
                        Speak
                      </Button>
                    )}
                  </div>
                }
              />
            </Card>

            {/* Progress Bar */}
            <div className={hasVisualSupport ? styles.progressSectionEnhanced : styles.progressSection}>
              <Title3>📊 Your Progress</Title3>
              <div style={{ display: 'flex', gap: tokens.spacingHorizontalS, marginBottom: tokens.spacingVerticalM }}>
                {result.learningJourney.phases.map((phase, idx) => (
                  <div key={idx} style={{ flex: 1, textAlign: 'center' as const }}>
                    <ProgressBar 
                      value={completedPhases.includes(idx) ? 1 : idx === activePhase ? 0.5 : 0}
                      color={idx === activePhase ? 'brand' : completedPhases.includes(idx) ? 'success' : undefined}
                      thickness="large"
                      style={{ marginBottom: tokens.spacingVerticalXS }}
                    />
                    <Text size={200} weight={idx === activePhase ? 'semibold' : 'regular'}>
                      {getPhaseIcon(phase.phase)} {phase.phase}
                    </Text>
                  </div>
                ))}
              </div>
              <Text style={{ textAlign: 'center' as const, display: 'block' }}>
                {completedPhases.length} of {result.learningJourney.phases.length} phases completed
              </Text>
            </div>

            {/* Prerequisites */}
            {completedPhases.length === 0 && result.learningJourney.prerequisites.length > 0 && (
              <MessageBar intent="info" style={{ marginBottom: tokens.spacingVerticalL }}>
                <MessageBarTitle>📋 Prerequisites</MessageBarTitle>
                <MessageBarBody>
                  <ul style={{ margin: 0 }}>
                    {result.learningJourney.prerequisites.map((p, i) => (
                      <li key={i}>{p}</li>
                    ))}
                  </ul>
                </MessageBarBody>
              </MessageBar>
            )}

            {/* Active Phase */}
            {result.learningJourney.phases[activePhase] && (
              <Card className={hasVisualSupport ? styles.phaseCardEnhanced : styles.phaseCard}>
                <CardHeader
                  header={
                    <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                      <Title3>
                        {getPhaseIcon(result.learningJourney.phases[activePhase].phase)} 
                        {result.learningJourney.phases[activePhase].phase} 
                        ({result.learningJourney.phases[activePhase].difficultyRange})
                      </Title3>
                      {hasHearingSupport && (
                        <Button 
                          appearance="primary"
                          icon={<SpeakerMuteFilled />}
                          onClick={() => speakText(`${result.learningJourney.phases[activePhase].phase} phase. ${result.learningJourney.phases[activePhase].learningObjectives.join('. ')}`)}
                          size={controlSize as any}
                        >
                          Speak
                        </Button>
                      )}
                    </div>
                  }
                />
                
                <CardPreview>
                  <Text weight="bold" style={{ color: tokens.colorPaletteGreenForeground2, fontSize: hasVisualSupport ? tokens.fontSizeBase300 : tokens.fontSizeBase200 }}>
                    ⏱️ Estimated Duration: {result.learningJourney.phases[activePhase].estimatedDuration}
                  </Text>
                </CardPreview>

                <CardFooter>
                  <div>
                    {/* Learning Objectives */}
                    <div style={{ marginBottom: tokens.spacingVerticalL }}>
                      <Title3 style={{ color: tokens.colorBrandForeground1 }}>🎯 Learning Objectives</Title3>
                      <div style={{ display: 'grid', gap: tokens.spacingVerticalS }}>
                        {result.learningJourney.phases[activePhase].learningObjectives.map((obj, i) => (
                          <Card key={i} style={{ 
                            background: hasVisualSupport ? tokens.colorNeutralBackground2 : tokens.colorNeutralBackground1,
                            padding: tokens.spacingVerticalM,
                            borderLeft: hasVisualSupport ? `4px solid ${tokens.colorBrandStroke1}` : `3px solid ${tokens.colorBrandStroke1}`
                          }}>
                            <Text>✅ {obj}</Text>
                          </Card>
                        ))}
                      </div>
                    </div>

                    {/* Supplementary Information - More Compact */}
                    {!hasCognitiveSupport && (
                      <div style={{ marginBottom: tokens.spacingVerticalM }}>
                        <details style={{ 
                          border: `1px solid ${tokens.colorNeutralStroke2}`, 
                          borderRadius: tokens.borderRadiusMedium,
                          padding: tokens.spacingVerticalS 
                        }}>
                          <summary style={{ 
                            cursor: 'pointer', 
                            fontWeight: tokens.fontWeightSemibold,
                            color: tokens.colorBrandForeground1,
                            marginBottom: tokens.spacingVerticalXS
                          }}>
                            📚 Content Types & Assessment Details
                          </summary>
                          <div style={{ display: 'grid', gap: tokens.spacingVerticalS, marginTop: tokens.spacingVerticalS }}>
                            {/* Content Types */}
                            <div>
                              <Text size={200} weight="semibold" style={{ color: tokens.colorBrandForeground1 }}>Content Types:</Text>
                              <div style={{ display: 'flex', flexWrap: 'wrap', gap: tokens.spacingHorizontalXS, marginTop: tokens.spacingVerticalXXS }}>
                                {result.learningJourney.phases[activePhase].contentTypes.map((type, i) => (
                                  <Badge key={i} appearance="tint" size="small" className={styles.contentTypesBadge}>
                                    {type}
                                  </Badge>
                                ))}
                              </div>
                            </div>

                            {/* Assessment Methods */}
                            <div>
                              <Text size={200} weight="semibold" style={{ color: tokens.colorBrandForeground1 }}>Assessment Methods:</Text>
                              <div style={{ display: 'flex', flexWrap: 'wrap', gap: tokens.spacingHorizontalXS, marginTop: tokens.spacingVerticalXXS }}>
                                {result.learningJourney.phases[activePhase].assessmentMethods.map((method, i) => (
                                  <Badge key={i} appearance="tint" size="small" className={styles.assessmentBadge}>
                                    {method}
                                  </Badge>
                                ))}
                              </div>
                            </div>

                            {/* Accessibility Features */}
                            {result.learningJourney.phases[activePhase].accessibilityFeatures.length > 0 && (
                              <div>
                                <Text size={200} weight="semibold" style={{ color: tokens.colorBrandForeground1 }}>Accessibility Features:</Text>
                                <div style={{ display: 'flex', flexWrap: 'wrap', gap: tokens.spacingHorizontalXS, marginTop: tokens.spacingVerticalXXS }}>
                                  {result.learningJourney.phases[activePhase].accessibilityFeatures.map((feature, i) => (
                                    <Badge key={i} appearance="tint" size="small" className={styles.accessibilityBadge}>
                                      {feature}
                                    </Badge>
                                  ))}
                                </div>
                              </div>
                            )}
                          </div>
                        </details>
                      </div>
                    )}

                    {/* Phase-specific Learning Resources - Inside the phase card */}
                    <div style={{ marginTop: tokens.spacingVerticalL }}>
                      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: tokens.spacingVerticalS }}>
                        <Title3 style={{ color: tokens.colorBrandForeground1 }}>📖 Learning Resources for {result.learningJourney.phases[activePhase]?.phase}</Title3>
                        <Button
                          appearance={showSources ? 'primary' : 'secondary'}
                          icon={<BookInformationFilled />}
                          onClick={() => setShowSources(!showSources)}
                          size="small"
                        >
                          {showSources ? 'Hide' : 'Show'} ({getPhaseRelevantResources(activePhase).length})
                        </Button>
                      </div>
                      
                      {showSources && (
                        <div style={{ display: 'grid', gap: tokens.spacingVerticalS, gridTemplateColumns: 'repeat(auto-fit, minmax(280px, 1fr))', marginBottom: tokens.spacingVerticalM }}>
                          {getPhaseRelevantResources(activePhase).map((source, i) => (
                            <Card key={i} className={hasVisualSupport ? styles.resourceCardEnhanced : styles.resourceCard} style={{ padding: tokens.spacingVerticalS }}>
                              <CardHeader
                                header={<Text weight="semibold" size={200} style={{ color: tokens.colorBrandForeground1 }}>📚 {source.title}</Text>}
                                description={<Text size={100} style={{ lineHeight: '1.3' }}>{source.description}</Text>}
                              />
                              <CardFooter>
                                <div style={{ display: 'flex', gap: tokens.spacingHorizontalXS, alignItems: 'center', flexWrap: 'wrap' }}>
                                  <Button 
                                    as="a"
                                    href={source.url} 
                                    target="_blank" 
                                    rel="noreferrer"
                                    appearance="primary"
                                    icon={<PlayFilled />}
                                    size="small"
                                  >
                                    Learn
                                  </Button>
                                  {hasHearingSupport && (
                                    <Button 
                                      appearance="subtle"
                                      icon={<SpeakerMuteFilled />}
                                      onClick={() => speakText(`${source.title}. ${source.description}`)}
                                      size="small"
                                    />
                                  )}
                                  <Badge appearance="outline" size="small">
                                    {source.source}
                                  </Badge>
                                </div>
                              </CardFooter>
                            </Card>
                          ))}
                          {getPhaseRelevantResources(activePhase).length === 0 && (
                            <Text style={{ color: tokens.colorNeutralForeground3, fontStyle: 'italic' }}>
                              No specific resources found for this phase. Check the complete resources list below.
                            </Text>
                          )}
                        </div>
                      )}
                    </div>

                    {/* Action Buttons */}
                    <div style={{ display: 'flex', gap: hasMotorSupport ? tokens.spacingHorizontalXL : tokens.spacingHorizontalM, marginTop: tokens.spacingVerticalL, flexWrap: 'wrap' }}>
                      <Button
                        appearance="primary"
                        icon={<CheckmarkFilled />}
                        onClick={() => markPhaseCompleted(activePhase)}
                        disabled={completedPhases.includes(activePhase)}
                        className={hasVisualSupport ? styles.buttonPrimaryEnhanced : styles.buttonPrimary}
                        size={controlSize as any}
                      >
                        {completedPhases.includes(activePhase) ? '✅ Completed' : '✅ Mark as Completed'}
                      </Button>

                      {activePhase > 0 && (
                        <Button
                          appearance="secondary"
                          icon={<ArrowLeftFilled />}
                          onClick={() => setActivePhase(activePhase - 1)}
                          className={hasVisualSupport ? styles.buttonPrimaryEnhanced : styles.buttonPrimary}
                          size={controlSize as any}
                        >
                          Previous Phase
                        </Button>
                      )}

                      {activePhase < result.learningJourney.phases.length - 1 && (
                        <Button
                          appearance="secondary"
                          icon={<ArrowRightFilled />}
                          onClick={() => setActivePhase(activePhase + 1)}
                          className={hasVisualSupport ? styles.buttonPrimaryEnhanced : styles.buttonPrimary}
                          size={controlSize as any}
                        >
                          Next Phase
                        </Button>
                      )}
                    </div>
                  </div>
                </CardFooter>
              </Card>
            )}

            {/* Phase Navigation */}
            <div style={{ marginBottom: tokens.spacingVerticalL }}>
              <Title3>🧭 Navigate Phases</Title3>
              <div style={{ display: 'flex', gap: hasMotorSupport ? tokens.spacingHorizontalM : tokens.spacingHorizontalS, flexWrap: 'wrap' }}>
                {result.learningJourney.phases.map((phase, idx) => (
                  <Button
                    key={idx}
                    appearance={idx === activePhase ? 'primary' : completedPhases.includes(idx) ? 'subtle' : 'secondary'}
                    onClick={() => setActivePhase(idx)}
                    style={{
                      background: idx === activePhase ? tokens.colorBrandBackground : completedPhases.includes(idx) ? tokens.colorPaletteGreenBackground3 : undefined,
                      border: hasVisualSupport ? '2px solid' : '1px solid',
                      borderColor: idx === activePhase ? tokens.colorBrandStroke1 : completedPhases.includes(idx) ? tokens.colorPaletteGreenBorder2 : tokens.colorNeutralStroke2
                    }}
                    size={controlSize as any}
                  >
                    {getPhaseIcon(phase.phase)} {phase.phase}
                  </Button>
                ))}
              </div>
            </div>

            {/* Complete Learning Resources (Fallback) */}
            <details style={{ marginBottom: tokens.spacingVerticalL }}>
              <summary style={{ 
                cursor: 'pointer', 
                marginBottom: tokens.spacingVerticalM,
                fontSize: tokens.fontSizeBase300,
                fontWeight: tokens.fontWeightSemibold,
                color: tokens.colorBrandForeground1 
              }}>
                📚 All Learning Resources ({result.sources.length} total)
              </summary>
              
              <div style={{ display: 'grid', gap: tokens.spacingVerticalS, gridTemplateColumns: 'repeat(auto-fit, minmax(300px, 1fr))' }}>
                {result.sources.map((source, i) => (
                  <Card key={i} className={hasVisualSupport ? styles.resourceCardEnhanced : styles.resourceCard} style={{ padding: tokens.spacingVerticalS }}>
                    <CardHeader
                      header={<Text weight="semibold" size={200} style={{ color: tokens.colorBrandForeground1 }}>📚 {source.title}</Text>}
                      description={<Text size={100} style={{ lineHeight: '1.3' }}>{source.description}</Text>}
                    />
                    <CardFooter>
                      <div style={{ display: 'flex', gap: tokens.spacingHorizontalXS, alignItems: 'center', flexWrap: 'wrap' }}>
                        <Button 
                          as="a"
                          href={source.url} 
                          target="_blank" 
                          rel="noreferrer"
                          appearance="primary"
                          icon={<PlayFilled />}
                          size="small"
                        >
                          Start Learning
                        </Button>
                        {hasHearingSupport && (
                          <Button 
                            appearance="subtle"
                            icon={<SpeakerMuteFilled />}
                            onClick={() => speakText(`${source.title}. ${source.description}`)}
                            size="small"
                          />
                        )}
                        <Badge appearance="outline" size="small">
                          {source.source}
                        </Badge>
                      </div>
                    </CardFooter>
                  </Card>
                ))}
              </div>
            </details>

            {/* Completion */}
            {completedPhases.length === result.learningJourney.phases.length && (
              <Card className={styles.completionCard}>
                <CardHeader
                  header={<Title1 style={{ color: 'inherit' }}>🎉 Congratulations!</Title1>}
                  description={
                    <Text style={{ color: 'inherit', fontSize: tokens.fontSizeBase300 }}>
                      You've completed your learning journey for {result.learningJourney.topic}!
                    </Text>
                  }
                />
                {result.learningJourney.nextSteps.length > 0 && (
                  <CardFooter>
                    <div>
                      <Title3 style={{ color: 'inherit' }}>🚀 Next Steps</Title3>
                      <ul style={{ textAlign: 'left' as const, maxWidth: '600px', margin: '0 auto', color: 'inherit' }}>
                        {result.learningJourney.nextSteps.map((step, i) => (
                          <li key={i} style={{ marginBottom: tokens.spacingVerticalS }}>{step}</li>
                        ))}
                      </ul>
                    </div>
                  </CardFooter>
                )}
              </Card>
            )}
          </div>
        )}
      </div>
    </>
  );
};

export default LearningJourneyPage;