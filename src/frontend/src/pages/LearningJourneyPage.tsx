import React from 'react';
import axios from 'axios';
import {
  FluentProvider,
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
  formGrid: {
    display: 'grid',
    gap: tokens.spacingVerticalM,
    gridTemplateColumns: '1fr 1fr',
    marginBottom: tokens.spacingVerticalL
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
    border: `2px dashed ${tokens.colorBrandBorder2}`
  },
  progressSectionEnhanced: {
    marginBottom: tokens.spacingVerticalL,
    padding: tokens.spacingVerticalL,
    borderRadius: tokens.borderRadiusLarge,
    border: `2px dashed ${tokens.colorBrandBorder2}`,
    background: tokens.colorNeutralBackground2,
    boxShadow: tokens.shadow8
  },
  phaseCard: {
    marginBottom: tokens.spacingVerticalL,
    border: `2px solid ${tokens.colorBrandBorder2}`,
    borderRadius: tokens.borderRadiusLarge,
    padding: tokens.spacingVerticalXL
  },
  phaseCardEnhanced: {
    marginBottom: tokens.spacingVerticalL,
    border: `3px solid ${tokens.colorBrandBorder2}`,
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
    background: tokens.colorPaletteOrangeBorder2,
    color: tokens.colorPaletteOrangeForeground2
  },
  accessibilityBadge: {
    margin: tokens.spacingHorizontalXS,
    background: tokens.colorPalettePurpleBackground3,
    color: tokens.colorPalettePurpleForeground3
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

  const [topic, setTopic] = React.useState('Azure OpenAI + Semantic Kernel');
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

  const hasHearingSupport = accessibilityNeeds.includes('hearing');
  const hasVisualSupport = accessibilityNeeds.includes('visual');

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

  return (
    <FluentProvider theme={webLightTheme}>
      <div className={styles.container}>
        <Title2>🗺️ Learning Journey</Title2>
        <Body1>Create personalized learning paths based on your preferences and accessibility needs. This uses Microsoft Learn as the primary source via MCP.</Body1>

        <div className={styles.formGrid}>
          <div>
            <Label htmlFor="topic">Topic</Label>
            <Input 
              id="topic"
              value={topic} 
              onChange={(e, data) => setTopic(data.value)} 
            />
          </div>
          <div>
            <Label htmlFor="language">Language</Label>
            <Input 
              id="language"
              value={language} 
              onChange={(e, data) => setLanguage(data.value)} 
            />
          </div>
          <div>
            <Label htmlFor="currentLevel">Current level</Label>
            <Dropdown 
              id="currentLevel"
              value={currentLevel}
              selectedOptions={[currentLevel]}
              onOptionSelect={(e, data) => setCurrentLevel(data.optionValue as any)}
            >
              <Option value="beginner">Beginner</Option>
              <Option value="intermediate">Intermediate</Option>
              <Option value="advanced">Advanced</Option>
            </Dropdown>
          </div>
          <div>
            <Label htmlFor="targetLevel">Target level</Label>
            <Dropdown 
              id="targetLevel"
              value={targetLevel}
              selectedOptions={[targetLevel]}
              onOptionSelect={(e, data) => setTargetLevel(data.optionValue as any)}
            >
              <Option value="intermediate">Intermediate</Option>
              <Option value="advanced">Advanced</Option>
            </Dropdown>
          </div>
          <div>
            <Label htmlFor="learningStyle">Learning style</Label>
            <Dropdown 
              id="learningStyle"
              value={learningStyle}
              selectedOptions={[learningStyle]}
              onOptionSelect={(e, data) => setLearningStyle(data.optionValue || 'mixed')}
            >
              <Option value="mixed">Mixed</Option>
              <Option value="visual">Visual</Option>
              <Option value="auditory">Auditory</Option>
              <Option value="kinesthetic">Kinesthetic</Option>
              <Option value="reading">Reading/Writing</Option>
            </Dropdown>
          </div>
          <div>
            <Label htmlFor="timeConstraints">Time constraints</Label>
            <Input 
              id="timeConstraints"
              value={timeConstraints} 
              onChange={(e, data) => setTimeConstraints(data.value)} 
            />
          </div>
        </div>

        <div style={{ marginBottom: tokens.spacingVerticalM }}>
          <Label>Accessibility needs</Label>
          <div style={{ display: 'flex', gap: tokens.spacingHorizontalL }}>
            <Checkbox 
              checked={accessibilityNeeds.includes('visual')} 
              onChange={() => toggleAcc('visual')}
              label="Visual"
            />
            <Checkbox 
              checked={accessibilityNeeds.includes('hearing')} 
              onChange={() => toggleAcc('hearing')}
              label="Hearing"
            />
            <Checkbox 
              checked={accessibilityNeeds.includes('motor')} 
              onChange={() => toggleAcc('motor')}
              label="Motor"
            />
            <Checkbox 
              checked={accessibilityNeeds.includes('cognitive')} 
              onChange={() => toggleAcc('cognitive')}
              label="Cognitive"
            />
          </div>
        </div>

        <Button 
          appearance="primary" 
          onClick={createJourney} 
          disabled={loading}
          icon={loading ? <Spinner size="tiny" /> : <PlayFilled />}
          className={hasVisualSupport ? styles.buttonPrimaryEnhanced : styles.buttonPrimary}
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
                            borderLeft: hasVisualSupport ? `4px solid ${tokens.colorBrandBorder2}` : `3px solid ${tokens.colorBrandBorder1}`
                          }}>
                            <Text>✅ {obj}</Text>
                          </Card>
                        ))}
                      </div>
                    </div>

                    {/* Content Types */}
                    <div style={{ marginBottom: tokens.spacingVerticalL }}>
                      <Title3 style={{ color: tokens.colorBrandForeground1 }}>📚 Content Types</Title3>
                      <div style={{ display: 'flex', flexWrap: 'wrap', gap: tokens.spacingHorizontalS }}>
                        {result.learningJourney.phases[activePhase].contentTypes.map((type, i) => (
                          <Badge key={i} appearance="filled" className={styles.contentTypesBadge}>
                            {type}
                          </Badge>
                        ))}
                      </div>
                    </div>

                    {/* Assessment Methods */}
                    <div style={{ marginBottom: tokens.spacingVerticalL }}>
                      <Title3 style={{ color: tokens.colorBrandForeground1 }}>📝 Assessment Methods</Title3>
                      <div style={{ display: 'flex', flexWrap: 'wrap', gap: tokens.spacingHorizontalS }}>
                        {result.learningJourney.phases[activePhase].assessmentMethods.map((method, i) => (
                          <Badge key={i} appearance="filled" className={styles.assessmentBadge}>
                            {method}
                          </Badge>
                        ))}
                      </div>
                    </div>

                    {/* Accessibility Features */}
                    {result.learningJourney.phases[activePhase].accessibilityFeatures.length > 0 && (
                      <div style={{ marginBottom: tokens.spacingVerticalL }}>
                        <Title3 style={{ color: tokens.colorBrandForeground1 }}>♿ Accessibility Features</Title3>
                        <div style={{ display: 'flex', flexWrap: 'wrap', gap: tokens.spacingVerticalXS }}>
                          {result.learningJourney.phases[activePhase].accessibilityFeatures.map((feature, i) => (
                            <Badge key={i} appearance="filled" className={styles.accessibilityBadge}>
                              {feature}
                            </Badge>
                          ))}
                        </div>
                      </div>
                    )}

                    {/* Action Buttons */}
                    <div style={{ display: 'flex', gap: tokens.spacingHorizontalM, marginTop: tokens.spacingVerticalL, flexWrap: 'wrap' }}>
                      <Button
                        appearance="primary"
                        icon={<CheckmarkFilled />}
                        onClick={() => markPhaseCompleted(activePhase)}
                        disabled={completedPhases.includes(activePhase)}
                        className={hasVisualSupport ? styles.buttonPrimaryEnhanced : styles.buttonPrimary}
                      >
                        {completedPhases.includes(activePhase) ? '✅ Completed' : '✅ Mark as Completed'}
                      </Button>

                      {activePhase > 0 && (
                        <Button
                          appearance="secondary"
                          icon={<ArrowLeftFilled />}
                          onClick={() => setActivePhase(activePhase - 1)}
                          className={hasVisualSupport ? styles.buttonPrimaryEnhanced : styles.buttonPrimary}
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
              <div style={{ display: 'flex', gap: tokens.spacingHorizontalS, flexWrap: 'wrap' }}>
                {result.learningJourney.phases.map((phase, idx) => (
                  <Button
                    key={idx}
                    appearance={idx === activePhase ? 'primary' : completedPhases.includes(idx) ? 'subtle' : 'secondary'}
                    onClick={() => setActivePhase(idx)}
                    style={{
                      background: idx === activePhase ? tokens.colorBrandBackground : completedPhases.includes(idx) ? tokens.colorPaletteGreenBackground3 : undefined,
                      border: hasVisualSupport ? '2px solid' : '1px solid',
                      borderColor: idx === activePhase ? tokens.colorBrandBorder2 : completedPhases.includes(idx) ? tokens.colorPaletteGreenBorder2 : tokens.colorNeutralStroke2
                    }}
                  >
                    {getPhaseIcon(phase.phase)} {phase.phase}
                  </Button>
                ))}
              </div>
            </div>

            {/* Sources Section */}
            <div style={{ marginBottom: tokens.spacingVerticalL }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: tokens.spacingVerticalM }}>
                <Title3>📖 Learning Resources</Title3>
                <Button
                  appearance={showSources ? 'primary' : 'secondary'}
                  icon={<BookInformationFilled />}
                  onClick={() => setShowSources(!showSources)}
                >
                  {showSources ? 'Hide Resources' : 'Show Resources'} ({result.sources.length})
                </Button>
              </div>
              
              {showSources && (
                <div style={{ display: 'grid', gap: tokens.spacingVerticalM, gridTemplateColumns: 'repeat(auto-fit, minmax(300px, 1fr))' }}>
                  {result.sources.map((source, i) => (
                    <Card key={i} className={hasVisualSupport ? styles.resourceCardEnhanced : styles.resourceCard}>
                      <CardHeader
                        header={<Text weight="semibold" style={{ color: tokens.colorBrandForeground1 }}>📚 {source.title}</Text>}
                        description={<Text size={200}>{source.description}</Text>}
                      />
                      <CardFooter>
                        <div style={{ display: 'flex', gap: tokens.spacingHorizontalS, alignItems: 'center' }}>
                          <Button 
                            as="a"
                            href={source.url} 
                            target="_blank" 
                            rel="noreferrer"
                            appearance="primary"
                            icon={<PlayFilled />}
                            className={hasVisualSupport ? styles.buttonPrimaryEnhanced : styles.buttonPrimary}
                          >
                            Start Learning
                          </Button>
                          {hasHearingSupport && (
                            <Button 
                              appearance="subtle"
                              icon={<SpeakerMuteFilled />}
                              onClick={() => speakText(`${source.title}. ${source.description}`)}
                            />
                          )}
                          <Badge appearance="outline">
                            {source.source}
                          </Badge>
                        </div>
                      </CardFooter>
                    </Card>
                  ))}
                </div>
              )}
            </div>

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
    </FluentProvider>
  );
};

export default LearningJourneyPage;