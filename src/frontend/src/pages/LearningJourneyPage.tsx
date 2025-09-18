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
  Popover,
  PopoverTrigger,
  PopoverSurface,
  tokens
} from '@fluentui/react-components';
import {
  PlayFilled,
  CheckmarkFilled,
  ArrowRightFilled,
  ArrowLeftFilled,
  SpeakerMuteFilled,
  EyeFilled,
  PersonRunningFilled,
  KeyboardFilled,
  InfoFilled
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
  // Enhanced container for visual support with high contrast and improved spacing
  containerVisualEnhanced: {
    padding: tokens.spacingVerticalXXL,
    maxWidth: '1200px',
    margin: '0 auto',
    backgroundColor: tokens.colorNeutralBackground1,
    border: `2px solid ${tokens.colorBrandStroke1}`,
    borderRadius: tokens.borderRadiusLarge,
    boxShadow: tokens.shadow16,
    lineHeight: '1.6',
    fontSize: tokens.fontSizeBase300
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
  // Enhanced form grid for visual support with better spacing and contrast
  formGridVisualEnhanced: {
    display: 'grid',
    gap: tokens.spacingVerticalXL,
    gridTemplateColumns: 'repeat(2, minmax(280px, 1fr))',
    marginBottom: tokens.spacingVerticalXL,
    padding: tokens.spacingVerticalL,
    backgroundColor: tokens.colorNeutralBackground2,
    borderRadius: tokens.borderRadiusLarge,
    border: `2px solid ${tokens.colorBrandStroke1}`
  },
  formField: {
    display: 'flex',
    flexDirection: 'column',
    gap: tokens.spacingVerticalXXS
  },
  // Enhanced form field for visual support with better labels and help text
  formFieldVisualEnhanced: {
    display: 'flex',
    flexDirection: 'column',
    gap: tokens.spacingVerticalS,
    padding: tokens.spacingVerticalM,
    backgroundColor: tokens.colorNeutralBackground1,
    borderRadius: tokens.borderRadiusMedium,
    border: `1px solid ${tokens.colorNeutralStroke2}`
  },
  // Visual form labels with enhanced typography
  visualFormLabel: {
    fontSize: tokens.fontSizeBase300,
    fontWeight: tokens.fontWeightSemibold,
    color: tokens.colorNeutralForeground1,
    lineHeight: '1.5',
    marginBottom: tokens.spacingVerticalXXS
  },
  // Visual form help text
  visualFormHelp: {
    fontSize: tokens.fontSizeBase200,
    color: tokens.colorNeutralForeground3,
    lineHeight: '1.6',
    fontStyle: 'italic'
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
  },
  keyboardShortcutsPopup: {
    padding: tokens.spacingVerticalM,
    minWidth: '300px',
    maxWidth: '350px'
  },
  // Enhanced visual section headers
  visualSectionHeader: {
    fontSize: tokens.fontSizeHero800,
    fontWeight: tokens.fontWeightBold,
    color: tokens.colorBrandForeground1,
    lineHeight: '1.3',
    marginBottom: tokens.spacingVerticalL,
    letterSpacing: '0.02em',
    textAlign: 'center' as const,
    padding: tokens.spacingVerticalM,
    borderBottom: `3px solid ${tokens.colorBrandStroke1}`,
    backgroundColor: tokens.colorNeutralBackground2,
    borderRadius: tokens.borderRadiusMedium
  },
  // Enhanced visual page title
  visualPageTitle: {
    fontSize: tokens.fontSizeHero900,
    fontWeight: tokens.fontWeightBold,
    color: tokens.colorBrandForeground1,
    lineHeight: '1.2',
    marginBottom: tokens.spacingVerticalL,
    textAlign: 'center' as const,
    letterSpacing: '0.02em'
  },
  // Enhanced visual subsection headers
  visualSubsectionHeader: {
    fontSize: tokens.fontSizeBase500,
    fontWeight: tokens.fontWeightSemibold,
    color: tokens.colorNeutralForeground1,
    lineHeight: '1.4',
    marginBottom: tokens.spacingVerticalM,
    marginTop: tokens.spacingVerticalL,
    letterSpacing: '0.01em',
    borderLeft: `4px solid ${tokens.colorBrandStroke1}`,
    paddingLeft: tokens.spacingHorizontalM
  },
  // Enhanced visual descriptions
  visualDescription: {
    fontSize: tokens.fontSizeBase300,
    color: tokens.colorNeutralForeground2,
    lineHeight: '1.7',
    maxWidth: '65ch',
    marginBottom: tokens.spacingVerticalM,
    letterSpacing: '0.01em'
  },
  keyboardShortcut: {
    display: 'flex',
    justifyContent: 'space-between',
    alignItems: 'center',
    padding: `${tokens.spacingVerticalXS} 0`,
    borderBottom: `1px solid ${tokens.colorNeutralStroke2}`,
    '&:last-child': {
      borderBottom: 'none'
    }
  },
  shortcutKey: {
    backgroundColor: tokens.colorNeutralBackground2,
    border: `1px solid ${tokens.colorNeutralStroke1}`,
    borderRadius: tokens.borderRadiusSmall,
    padding: `${tokens.spacingVerticalXXS} ${tokens.spacingHorizontalXS}`,
    fontFamily: 'monospace',
    fontSize: tokens.fontSizeBase200,
    fontWeight: tokens.fontWeightSemibold
  }
});

interface LearningJourneyPageProps {
  onMascotContextChange: (context: 'search' | 'accessibility' | 'journey' | 'general') => void;
  onVisualSupportChange?: (hasVisualSupport: boolean) => void;
}

const LearningJourneyPage: React.FC<LearningJourneyPageProps> = ({ onMascotContextChange, onVisualSupportChange }) => {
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
  
  // Quiz-related state
  const [quizVisible, setQuizVisible] = React.useState(false);
  const [quizLoading, setQuizLoading] = React.useState(false);
  const [currentQuiz, setCurrentQuiz] = React.useState<any>(null);
  const [quizAnswers, setQuizAnswers] = React.useState<Record<string, string>>({});
  const [quizResults, setQuizResults] = React.useState<any>(null);
  const [quizSubmitted, setQuizSubmitted] = React.useState(false);

  // Derived accessibility flags
  const hasHearingSupport = accessibilityNeeds.includes('hearing');
  const hasVisualSupport = accessibilityNeeds.includes('visual');
  const hasMotorSupport = accessibilityNeeds.includes('motor');
  const hasCognitiveSupport = accessibilityNeeds.includes('cognitive');

  // Notify parent component about Visual Support status changes
  React.useEffect(() => {
    if (onVisualSupportChange) {
      onVisualSupportChange(hasVisualSupport);
    }
  }, [hasVisualSupport, onVisualSupportChange]);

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

  // Re-trigger journey creation when language changes if we have a current result
  React.useEffect(() => {
    if (result && topic.trim()) {
      createJourney();
    }
  }, [language]);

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

  // Quiz generation and management functions
  const generateQuiz = async () => {
    if (!result) return;
    
    setQuizLoading(true);
    setQuizVisible(true);
    setCurrentQuiz(null);
    setQuizAnswers({});
    setQuizResults(null);
    setQuizSubmitted(false);
    
    try {
      const currentPhase = result.learningJourney.phases[activePhase];
      const learningObjectives = currentPhase?.learningObjectives?.join('\n') || '';
      
      const response = await axios.post('/api/contentdiscovery/generate-quiz', {
        topic: result.learningJourney.topic,
        phase: currentPhase?.phase || 'Foundation',
        learningObjectives: learningObjectives,
        difficultyRange: currentPhase?.difficultyRange || '100-150',
        questionCount: 5,
        language: language,
        accessibilityNeeds: accessibilityNeeds.join(', ')
      });
      
      if (response.data) {
        setCurrentQuiz(response.data);
        
        // Announce quiz generation for screen readers
        if (hasHearingSupport) {
          speakText(`Quiz generated successfully. ${response.data.questions?.length || 0} questions are ready for you.`);
        }
      } else {
        throw new Error('Failed to generate quiz');
      }
    } catch (error: any) {
      setError(error?.response?.data?.error || error.message || 'Failed to generate quiz');
      setQuizVisible(false);
    } finally {
      setQuizLoading(false);
    }
  };

  const handleQuizAnswer = (questionId: string, answer: string) => {
    setQuizAnswers(prev => ({
      ...prev,
      [questionId]: answer
    }));
  };

  const submitQuiz = async () => {
    if (!currentQuiz) return;
    
    setQuizLoading(true);
    try {
      const response = await axios.post('/api/contentdiscovery/validate-quiz', {
        answersJson: JSON.stringify(quizAnswers),
        quizJson: JSON.stringify(currentQuiz),
        language: language
      });
      
      if (response.data) {
        setQuizResults(response.data);
        setQuizSubmitted(true);
        
        // Announce results for screen readers
        if (hasHearingSupport) {
          const summary = response.data.summary;
          const scoreText = `Quiz completed. Your score is ${summary?.scorePercentage || 0} percent. You got ${summary?.correctAnswers || 0} out of ${summary?.totalQuestions || 0} questions correct.`;
          speakText(scoreText);
        }
      } else {
        throw new Error('Failed to validate quiz');
      }
    } catch (error: any) {
      setError(error?.response?.data?.error || error.message || 'Failed to submit quiz');
    } finally {
      setQuizLoading(false);
    }
  };

  const closeQuiz = () => {
    setQuizVisible(false);
    setCurrentQuiz(null);
    setQuizAnswers({});
    setQuizResults(null);
    setQuizSubmitted(false);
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

  // Filter learning resources relevant to the current phase with better deduplication
  const getPhaseRelevantResources = (phaseIndex: number) => {
    if (!result?.sources) return [];
    
    const currentPhase = result.learningJourney.phases[phaseIndex];
    if (!currentPhase) return [];
    
    // Create a global set of URLs that have been assigned to previous phases
    const usedUrls = new Set<string>();
    for (let i = 0; i < phaseIndex; i++) {
      const previousPhaseResources = getPhaseResourcesInternal(i);
      previousPhaseResources.forEach(source => usedUrls.add(source.url));
    }
    
    const phaseKeywords = [
      currentPhase.phase.toLowerCase(),
      ...currentPhase.contentTypes.map(t => t.toLowerCase()),
      ...currentPhase.learningObjectives.map(obj => obj.toLowerCase().split(' ')).flat()
    ];
    
    // Score resources based on relevance to current phase
    const scoredResources = result.sources
      .filter(source => !usedUrls.has(source.url)) // Exclude already used resources
      .map(source => {
        let relevanceScore = 0;
        const sourceText = `${source.title} ${source.description}`.toLowerCase();
        
        phaseKeywords.forEach(keyword => {
          if (sourceText.includes(keyword)) {
            relevanceScore += 1;
          }
        });
        
        // Phase-specific scoring boost
        const phaseBoost = currentPhase.phase.toLowerCase() === 'foundation' ? 
          (sourceText.includes('fundamental') || sourceText.includes('introduction') || sourceText.includes('basic') ? 3 : 0) :
          currentPhase.phase.toLowerCase() === 'skill building' ?
          (sourceText.includes('tutorial') || sourceText.includes('practical') || sourceText.includes('implementation') ? 3 : 0) :
          (sourceText.includes('advanced') || sourceText.includes('expert') || sourceText.includes('optimization') ? 3 : 0);
        
        relevanceScore += phaseBoost;
        
        // Boost Microsoft Learn sources slightly
        if (source.source.toLowerCase().includes('microsoft learn')) {
          relevanceScore += 0.5;
        }
        
        return { ...source, phaseRelevanceScore: relevanceScore };
      });
    
    // Return top 5-7 most relevant resources for the phase, ensuring uniqueness
    return scoredResources
      .filter(s => s.phaseRelevanceScore > 0)
      .sort((a, b) => b.phaseRelevanceScore - a.phaseRelevanceScore)
      .slice(0, 7);
  };

  // Internal helper for getting phase resources without affecting used URLs tracking
  const getPhaseResourcesInternal = (phaseIndex: number) => {
    if (!result?.sources) return [];
    
    const currentPhase = result.learningJourney.phases[phaseIndex];
    if (!currentPhase) return [];
    
    const phaseKeywords = [
      currentPhase.phase.toLowerCase(),
      ...currentPhase.contentTypes.map(t => t.toLowerCase()),
      ...currentPhase.learningObjectives.map(obj => obj.toLowerCase().split(' ')).flat()
    ];
    
    return result.sources
      .map(source => {
        let relevanceScore = 0;
        const sourceText = `${source.title} ${source.description}`.toLowerCase();
        
        phaseKeywords.forEach(keyword => {
          if (sourceText.includes(keyword)) {
            relevanceScore += 1;
          }
        });
        
        return { ...source, phaseRelevanceScore: relevanceScore };
      })
      .filter(s => s.phaseRelevanceScore > 0)
      .sort((a, b) => b.phaseRelevanceScore - a.phaseRelevanceScore)
      .slice(0, 7);
  };

  // Control sizes for accessibility
  const controlSize = hasMotorSupport ? 'large' : 'medium';

  return (
    <>
      {/* Cognitive focus overlay to reduce distractions */}
      {hasCognitiveSupport && <div aria-hidden="true" className={styles.focusOverlay} />}
      <div
        className={
          hasCognitiveSupport 
            ? `${hasVisualSupport ? styles.containerVisualEnhanced : styles.container} ${styles.focusContainer}`
            : hasVisualSupport 
              ? styles.containerVisualEnhanced 
              : styles.container
        }
        style={hasCognitiveSupport ? { fontSize: tokens.fontSizeBase300, lineHeight: '1.6' } : undefined}
      >
        <div className={hasVisualSupport ? styles.visualPageTitle : undefined}>
          <Title2>🗺️ Learning Journey</Title2>
        </div>
        <div className={hasVisualSupport ? styles.visualDescription : undefined}>
          <Body1>
            Create personalized learning paths based on your preferences and accessibility needs. 
            This uses Microsoft Learn as the primary source via MCP.
          </Body1>
          {hasVisualSupport && (
            <div className={styles.visualFormHelp}>
              Enhanced visual mode is active with improved contrast, larger text, and better spacing for easier reading.
            </div>
          )}
        </div>

        <div className={hasVisualSupport ? styles.formGridVisualEnhanced : styles.formGrid} role="group" aria-labelledby="journey-form-label">
          <div className={hasVisualSupport ? styles.formFieldVisualEnhanced : styles.formField}>
            {hasVisualSupport && <div className={styles.visualFormLabel}>Topic</div>}
            <Label htmlFor="topic">Topic</Label>
            <Input 
              id="topic"
              value={topic} 
              onChange={(e, data) => setTopic(data.value)}
              size={controlSize as any}
              style={hasMotorSupport ? { minHeight: 44 } : undefined}
            />
            {hasVisualSupport && (
              <div className={styles.visualFormHelp}>
                Enter the topic you want to learn about (e.g., "Microsoft Azure", "React Development")
              </div>
            )}
          </div>
          <div className={hasVisualSupport ? styles.formFieldVisualEnhanced : styles.formField}>
            {hasVisualSupport && <div className={styles.visualFormLabel}>Language</div>}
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
            {hasVisualSupport && (
              <div className={styles.visualFormHelp}>
                Select your preferred language for learning content
              </div>
            )}
          </div>
          <div className={hasVisualSupport ? styles.formFieldVisualEnhanced : styles.formField}>
            {hasVisualSupport && <div className={styles.visualFormLabel}>Current Level</div>}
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
            {hasVisualSupport && (
              <div className={styles.visualFormHelp}>
                Choose your current skill level in this topic
              </div>
            )}
          </div>
          <div className={hasVisualSupport ? styles.formFieldVisualEnhanced : styles.formField}>
            {hasVisualSupport && <div className={styles.visualFormLabel}>Target Level</div>}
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
            {hasVisualSupport && (
              <div className={styles.visualFormHelp}>
                Choose your desired skill level to achieve
              </div>
            )}
          </div>
          <div className={hasVisualSupport ? styles.formFieldVisualEnhanced : styles.formField}>
            {hasVisualSupport && <div className={styles.visualFormLabel}>Learning Style</div>}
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
            {hasVisualSupport && (
              <div className={styles.visualFormHelp}>
                Select how you prefer to learn: visual diagrams, audio content, hands-on practice, or reading
              </div>
            )}
          </div>
          <div className={hasVisualSupport ? styles.formFieldVisualEnhanced : styles.formField}>
            {hasVisualSupport && <div className={styles.visualFormLabel}>Time Constraints</div>}
            <Label htmlFor="timeConstraints">Time constraints</Label>
            <Input 
              id="timeConstraints"
              value={timeConstraints} 
              onChange={(e, data) => setTimeConstraints(data.value)}
              size={controlSize as any}
              style={hasMotorSupport ? { minHeight: 44 } : undefined}
            />
            {hasVisualSupport && (
              <div className={styles.visualFormHelp}>
                Specify your time availability (e.g., "2 hours per week", "6 weeks total", "flexible")
              </div>
            )}
          </div>
          {/* Form actions full-row */}
          <div className={styles.fullSpan} style={{ display: 'flex', alignItems: 'center' }}>
            <div style={{ width: '100%' }} />
          </div>
        </div>

        <div style={{ marginBottom: tokens.spacingVerticalM }}>
          {hasVisualSupport && <div className={styles.visualSubsectionHeader}>Accessibility Needs</div>}
          <Label>Accessibility needs</Label>
          {hasVisualSupport && (
            <div className={styles.visualFormHelp} style={{ marginBottom: tokens.spacingVerticalM }}>
              Select the accessibility features you need. This will optimize your learning journey with appropriate content and resources.
            </div>
          )}
          <div style={{ display: 'flex', gap: hasMotorSupport ? tokens.spacingHorizontalXL : tokens.spacingHorizontalL, flexWrap: 'wrap', alignItems: 'center' }}>
            <Checkbox 
              checked={accessibilityNeeds.includes('visual')} 
              onChange={() => toggleAcc('visual')}
              label={hasVisualSupport ? "Visual Support (High Contrast, Large Text)" : "Visual"}
              aria-describedby="acc-visual-desc"
              style={hasMotorSupport ? { transform: 'scale(1.15)', transformOrigin: 'left center' } : undefined}
            />
            <Checkbox 
              checked={accessibilityNeeds.includes('hearing')} 
              onChange={() => toggleAcc('hearing')}
              label={hasVisualSupport ? "Hearing Support (Captions, Transcripts)" : "Hearing"}
              aria-describedby="acc-hearing-desc"
              style={hasMotorSupport ? { transform: 'scale(1.15)', transformOrigin: 'left center' } : undefined}
            />
            <div style={{ display: 'flex', alignItems: 'center', gap: tokens.spacingHorizontalXS }}>
              <Checkbox 
                checked={accessibilityNeeds.includes('motor')} 
                onChange={() => toggleAcc('motor')}
                label={hasVisualSupport ? "Motor Support (Keyboard Navigation, Large Targets)" : "Motor"}
                aria-describedby="acc-motor-desc"
                style={hasMotorSupport ? { transform: 'scale(1.2)', transformOrigin: 'left center' } : undefined}
              />
              {hasMotorSupport && (
                <Popover withArrow positioning="above-start" open>
                  <PopoverTrigger disableButtonEnhancement>
                    <Button 
                      appearance="subtle" 
                      icon={<KeyboardFilled />} 
                      size="small"
                      aria-label="Keyboard shortcuts information"
                      style={{ 
                        padding: tokens.spacingVerticalXXS,
                        minWidth: 'auto',
                        height: 'auto'
                      }}
                    />
                  </PopoverTrigger>
                  <PopoverSurface className={styles.keyboardShortcutsPopup}>
                    <div style={{ marginBottom: tokens.spacingVerticalS }}>
                      <Text weight="semibold" style={{ display: 'flex', alignItems: 'center', gap: tokens.spacingHorizontalXS }}>
                        <KeyboardFilled /> Keyboard Shortcuts
                      </Text>
                    </div>
                    <div className={styles.keyboardShortcut}>
                      <Text size={200}>Navigate to next phase</Text>
                      <Text className={styles.shortcutKey}>Alt + →</Text>
                    </div>
                    <div className={styles.keyboardShortcut}>
                      <Text size={200}>Navigate to previous phase</Text>
                      <Text className={styles.shortcutKey}>Alt + ←</Text>
                    </div>
                    <div className={styles.keyboardShortcut}>
                      <Text size={200}>Mark phase complete</Text>
                      <Text className={styles.shortcutKey}>Alt + Enter</Text>
                    </div>
                    <div style={{ marginTop: tokens.spacingVerticalS, paddingTop: tokens.spacingVerticalS, borderTop: `1px solid ${tokens.colorNeutralStroke2}` }}>
                      <Text size={100} style={{ color: tokens.colorNeutralForeground3, fontStyle: 'italic' }}>
                        These shortcuts are available when learning journey is displayed
                      </Text>
                    </div>
                  </PopoverSurface>
                </Popover>
              )}
            </div>
            <Checkbox 
              checked={accessibilityNeeds.includes('cognitive')} 
              onChange={() => toggleAcc('cognitive')}
              label={hasVisualSupport ? "Cognitive Support (Simplified Layout, Focus Mode)" : "Cognitive"}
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
          disabled={loading || !topic.trim()}
          icon={loading ? <Spinner size="tiny" /> : <PlayFilled />}
          className={hasVisualSupport ? styles.buttonPrimaryEnhanced : styles.buttonPrimary}
          size={controlSize as any}
          aria-label={hasVisualSupport ? "Create personalized learning journey with enhanced visual accessibility" : "Create learning journey"}
        >
          {loading ? 'Creating Learning Journey…' : 'Create Learning Journey'}
        </Button>
        
        {hasVisualSupport && !loading && (
          <div className={styles.visualFormHelp} style={{ marginTop: tokens.spacingVerticalS }}>
            Click to generate a personalized learning path with resources tailored to your accessibility needs and preferences.
          </div>
        )}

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
                      {hasVisualSupport && <div className={styles.visualSectionHeader}>Learning Journey Created</div>}
                      <Title3 style={{ 
                        margin: 0, 
                        color: 'inherit',
                        fontSize: hasVisualSupport ? tokens.fontSizeHero700 : undefined,
                        lineHeight: hasVisualSupport ? '1.3' : undefined
                      }}>
                        📋 {result.learningJourney.topic}
                      </Title3>
                      <Text style={{ 
                        color: 'inherit', 
                        opacity: 0.9,
                        fontSize: hasVisualSupport ? tokens.fontSizeBase300 : undefined,
                        lineHeight: hasVisualSupport ? '1.6' : undefined
                      }}>
                        ⏱️ {result.learningJourney.totalEstimatedTime} • 🎯 Confidence: {result.learningJourney.confidenceLevel}
                      </Text>
                      {hasVisualSupport && (
                        <div className={styles.visualFormHelp} style={{ marginTop: tokens.spacingVerticalS, color: 'inherit', opacity: 0.8 }}>
                          Your personalized learning journey with enhanced visual accessibility features has been generated.
                        </div>
                      )}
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
              {hasVisualSupport && <div className={styles.visualSubsectionHeader}>Your Learning Progress</div>}
              <Title3>📊 Your Progress</Title3>
              {hasVisualSupport && (
                <div className={styles.visualFormHelp} style={{ marginBottom: tokens.spacingVerticalM }}>
                  Track your progress through each phase. Click on phase cards to navigate and mark phases as complete.
                </div>
              )}
              <div style={{ display: 'flex', gap: tokens.spacingHorizontalS, marginBottom: tokens.spacingVerticalM }}>
                {result.learningJourney.phases.map((phase, idx) => (
                  <div key={idx} style={{ flex: 1, textAlign: 'center' as const }}>
                    <ProgressBar 
                      value={completedPhases.includes(idx) ? 1 : idx === activePhase ? 0.5 : 0}
                      color={idx === activePhase ? 'brand' : completedPhases.includes(idx) ? 'success' : undefined}
                      thickness="large"
                      style={{ marginBottom: tokens.spacingVerticalXS }}
                    />
                    <Text size={hasVisualSupport ? 300 : 200} weight={idx === activePhase ? 'semibold' : 'regular'}>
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
                      {hasVisualSupport && <div className={styles.visualSubsectionHeader}>Current Phase</div>}
                      <Title3 style={{ 
                        fontSize: hasVisualSupport ? tokens.fontSizeHero700 : undefined,
                        lineHeight: hasVisualSupport ? '1.3' : undefined 
                      }}>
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
                  <Text weight="bold" style={{ 
                    color: tokens.colorPaletteGreenForeground2, 
                    fontSize: hasVisualSupport ? tokens.fontSizeBase400 : tokens.fontSizeBase200,
                    lineHeight: hasVisualSupport ? '1.5' : undefined
                  }}>
                    ⏱️ Estimated Duration: {result.learningJourney.phases[activePhase].estimatedDuration}
                  </Text>
                  {hasVisualSupport && (
                    <div className={styles.visualFormHelp} style={{ marginTop: tokens.spacingVerticalS }}>
                      This phase focuses on building your skills progressively with carefully selected learning resources.
                    </div>
                  )}
                </CardPreview>

                <CardFooter>
                  <div>
                    {/* Learning Objectives */}
                    <div style={{ marginBottom: tokens.spacingVerticalL }}>
                      {hasVisualSupport && <div className={styles.visualSubsectionHeader}>Learning Objectives</div>}
                      <Title3 style={{ 
                        color: tokens.colorBrandForeground1,
                        fontSize: hasVisualSupport ? tokens.fontSizeBase500 : undefined
                      }}>
                        🎯 Learning Objectives
                      </Title3>
                      {hasVisualSupport && (
                        <div className={styles.visualFormHelp} style={{ marginBottom: tokens.spacingVerticalM }}>
                          These are the key skills and knowledge you'll gain in this phase:
                        </div>
                      )}
                      <div style={{ display: 'grid', gap: hasVisualSupport ? tokens.spacingVerticalM : tokens.spacingVerticalS }}>
                        {result.learningJourney.phases[activePhase].learningObjectives.map((obj, i) => (
                          <Card key={i} style={{ 
                            background: hasVisualSupport ? tokens.colorNeutralBackground2 : tokens.colorNeutralBackground1,
                            padding: hasVisualSupport ? tokens.spacingVerticalL : tokens.spacingVerticalM,
                            borderLeft: hasVisualSupport ? `4px solid ${tokens.colorBrandStroke1}` : `3px solid ${tokens.colorBrandStroke1}`,
                            boxShadow: hasVisualSupport ? tokens.shadow8 : undefined
                          }}>
                            <Text style={{ 
                              fontSize: hasVisualSupport ? tokens.fontSizeBase300 : undefined,
                              lineHeight: hasVisualSupport ? '1.6' : undefined
                            }}>
                              ✅ {obj}
                            </Text>
                          </Card>
                        ))}
                      </div>
                    </div>

                    {/* Supplementary Information - More Compact */}
                    {/* Phase-specific Learning Resources - Inside the phase card */}
                    <div style={{ marginTop: tokens.spacingVerticalL }}>
                      {hasVisualSupport && <div className={styles.visualSubsectionHeader}>Learning Resources</div>}
                      <Title3 style={{ color: tokens.colorBrandForeground1, marginBottom: tokens.spacingVerticalS }}>
                        📖 Learning Resources for {result.learningJourney.phases[activePhase]?.phase} ({getPhaseRelevantResources(activePhase).length})
                      </Title3>
                      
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
                          <Card style={{ padding: tokens.spacingVerticalM, border: `1px dashed ${tokens.colorNeutralStroke2}` }}>
                            <Text style={{ color: tokens.colorNeutralForeground3, fontStyle: 'italic' }}>
                              🔍 No specific resources found for this phase. 
                              <br />
                              Try adjusting your learning preferences or check back later as we continuously expand our content library.
                            </Text>
                          </Card>
                        )}
                        {getPhaseRelevantResources(activePhase).length > 0 && getPhaseRelevantResources(activePhase).length < 5 && (
                          <Card style={{ padding: tokens.spacingVerticalS, background: tokens.colorNeutralBackground2 }}>
                            <Text size={100} style={{ color: tokens.colorNeutralForeground3 }}>
                              💡 We're working to provide at least 5 learning resources per phase. 
                              Current resources ({getPhaseRelevantResources(activePhase).length}) are highly relevant to your selected learning style and phase.
                            </Text>
                          </Card>
                        )}
                      </div>

                      {/* Phase Quiz Section */}
                      <div style={{ marginTop: tokens.spacingVerticalL }}>
                        <Title3 style={{ color: tokens.colorBrandForeground1, marginBottom: tokens.spacingVerticalS }}>
                          🧠 Knowledge Check for {result.learningJourney.phases[activePhase]?.phase}
                        </Title3>
                        <Card style={{ 
                          padding: tokens.spacingVerticalM,
                          background: `linear-gradient(135deg, ${tokens.colorNeutralBackground1} 0%, ${tokens.colorNeutralBackground2} 50%, ${tokens.colorBrandBackground2} 100%)`,
                          color: tokens.colorNeutralForeground1,
                          border: `2px solid ${tokens.colorBrandStroke1}`,
                          boxShadow: `0 4px 12px rgba(0, 0, 0, 0.1)`
                        }}>
                          <CardHeader
                            header={
                              <Text weight="semibold" size={300} style={{ color: tokens.colorNeutralForeground1 }}>
                                📝 Test Your Understanding ({language.toUpperCase()})
                              </Text>
                            }
                            description={
                              <Text size={200} style={{ color: tokens.colorNeutralForeground2, opacity: 0.9 }}>
                                Complete this interactive quiz to validate your learning progress for the {result.learningJourney.phases[activePhase]?.phase} phase.
                              </Text>
                            }
                          />
                          <CardFooter>
                            <div style={{ display: 'flex', gap: tokens.spacingHorizontalM, alignItems: 'center', flexWrap: 'wrap' }}>
                              <Button
                                appearance="subtle"
                                icon={<PlayFilled />}
                                size={controlSize as any}
                                style={{ 
                                  background: 'rgba(255, 255, 255, 0.2)',
                                  color: 'inherit',
                                  border: '1px solid rgba(255, 255, 255, 0.3)'
                                }}
                                onClick={generateQuiz}
                              >
                                Start Quiz
                              </Button>
                              <Text size={100} style={{ color: 'inherit', opacity: 0.8 }}>
                                • Interactive questions • Progress tracking • Multilingual support
                              </Text>
                            </div>
                          </CardFooter>
                        </Card>
                      </div>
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
        
        {/* Quiz Modal/Overlay */}
        {quizVisible && (
          <div style={{
            position: 'fixed',
            top: 0,
            left: 0,
            right: 0,
            bottom: 0,
            backgroundColor: 'rgba(0, 0, 0, 0.7)',
            zIndex: 1000,
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'center',
            padding: tokens.spacingVerticalL
          }}>
            <Card style={{
              maxWidth: '800px',
              maxHeight: '90vh',
              overflow: 'auto',
              padding: tokens.spacingVerticalXL,
              background: tokens.colorNeutralBackground1,
              borderRadius: tokens.borderRadiusLarge,
              boxShadow: tokens.shadow64
            }}>
              {quizLoading ? (
                <div style={{ textAlign: 'center', padding: tokens.spacingVerticalXL }}>
                  <Spinner size="large" />
                  <Title3 style={{ marginTop: tokens.spacingVerticalM }}>
                    {currentQuiz ? 'Validating your answers...' : 'Generating your personalized quiz...'}
                  </Title3>
                  <Text>This may take a moment as we create questions based on Microsoft Learn content.</Text>
                </div>
              ) : currentQuiz && !quizSubmitted ? (
                <div>
                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', marginBottom: tokens.spacingVerticalL }}>
                    <div>
                      <Title2>🧠 {currentQuiz.metadata?.topic} Quiz</Title2>
                      <Text size={300}>
                        Phase: {currentQuiz.metadata?.phase} | Estimated Time: {currentQuiz.metadata?.estimatedTime}
                      </Text>
                    </div>
                    <Button
                      appearance="subtle"
                      onClick={closeQuiz}
                      aria-label="Close quiz"
                    >
                      ✕
                    </Button>
                  </div>
                  
                  {/* Quiz Instructions */}
                  <Card style={{ marginBottom: tokens.spacingVerticalL, padding: tokens.spacingVerticalM, background: tokens.colorNeutralBackground2 }}>
                    <Text weight="semibold">Instructions:</Text>
                    <ul style={{ marginTop: tokens.spacingVerticalS, marginLeft: tokens.spacingHorizontalL }}>
                      {currentQuiz.instructions?.guidelines?.map((guideline: string, index: number) => (
                        <li key={index} style={{ marginBottom: tokens.spacingVerticalXS }}>
                          <Text size={200}>{guideline}</Text>
                        </li>
                      ))}
                    </ul>
                  </Card>
                  
                  {/* Quiz Questions */}
                  <div style={{ marginBottom: tokens.spacingVerticalXL }}>
                    {currentQuiz.questions?.map((question: any, index: number) => (
                      <Card key={question.id} style={{ 
                        marginBottom: tokens.spacingVerticalL, 
                        padding: tokens.spacingVerticalM,
                        border: `1px solid ${tokens.colorNeutralStroke2}`
                      }}>
                        <Title3 style={{ marginBottom: tokens.spacingVerticalM }}>
                          Question {index + 1}: {question.question}
                        </Title3>
                        <div style={{ display: 'flex', flexDirection: 'column', gap: tokens.spacingVerticalS }}>
                          {question.options?.map((option: string, optionIndex: number) => (
                            <label key={optionIndex} style={{ 
                              display: 'flex', 
                              alignItems: 'center', 
                              gap: tokens.spacingHorizontalS,
                              padding: tokens.spacingVerticalS,
                              borderRadius: tokens.borderRadiusMedium,
                              cursor: 'pointer',
                              border: `1px solid ${quizAnswers[question.id] === option ? tokens.colorBrandStroke1 : tokens.colorNeutralStroke2}`,
                              backgroundColor: quizAnswers[question.id] === option ? tokens.colorBrandBackground2 : 'transparent'
                            }}>
                              <input
                                type="radio"
                                name={question.id}
                                value={option}
                                checked={quizAnswers[question.id] === option}
                                onChange={(e) => handleQuizAnswer(question.id, e.target.value)}
                                style={{ 
                                  width: hasMotorSupport ? '20px' : '16px',
                                  height: hasMotorSupport ? '20px' : '16px'
                                }}
                              />
                              <Text>{option}</Text>
                            </label>
                          ))}
                        </div>
                        <div style={{ marginTop: tokens.spacingVerticalS }}>
                          <Badge appearance="outline" size="small">
                            Difficulty: {question.difficulty} | {question.tags?.join(', ')}
                          </Badge>
                        </div>
                      </Card>
                    ))}
                  </div>
                  
                  {/* Submit Button */}
                  <div style={{ display: 'flex', justifyContent: 'center', gap: tokens.spacingHorizontalM }}>
                    <Button
                      appearance="primary"
                      size="large"
                      onClick={submitQuiz}
                      disabled={!currentQuiz.questions?.every((q: any) => quizAnswers[q.id])}
                    >
                      Submit Quiz
                    </Button>
                    <Button
                      appearance="secondary"
                      size="large"
                      onClick={closeQuiz}
                    >
                      Cancel
                    </Button>
                  </div>
                </div>
              ) : quizResults && quizSubmitted ? (
                <div>
                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', marginBottom: tokens.spacingVerticalL }}>
                    <Title2>📊 Quiz Results</Title2>
                    <Button
                      appearance="subtle"
                      onClick={closeQuiz}
                      aria-label="Close results"
                    >
                      ✕
                    </Button>
                  </div>
                  
                  {/* Results Summary */}
                  <Card style={{ 
                    marginBottom: tokens.spacingVerticalL, 
                    padding: tokens.spacingVerticalM,
                    background: quizResults.summary?.passed ? 
                      `linear-gradient(135deg, ${tokens.colorPaletteGreenBackground2}, ${tokens.colorPaletteGreenBackground3})` :
                      `linear-gradient(135deg, ${tokens.colorPaletteYellowBackground2}, ${tokens.colorPaletteYellowBackground3})`,
                    textAlign: 'center'
                  }}>
                    <Title3 style={{ marginBottom: tokens.spacingVerticalS }}>
                      Score: {quizResults.summary?.scorePercentage}%
                    </Title3>
                    <Text size={300}>
                      {quizResults.summary?.correctAnswers} out of {quizResults.summary?.totalQuestions} correct
                    </Text>
                    <div style={{ marginTop: tokens.spacingVerticalM }}>
                      <Badge 
                        appearance={quizResults.summary?.passed ? "filled" : "outline"}
                        color={quizResults.summary?.passed ? "success" : "warning"}
                        size="large"
                      >
                        {quizResults.summary?.passed ? '✅ Passed' : '📚 Review Recommended'}
                      </Badge>
                    </div>
                  </Card>
                  
                  {/* Feedback */}
                  <Card style={{ marginBottom: tokens.spacingVerticalL, padding: tokens.spacingVerticalM }}>
                    <Title3 style={{ marginBottom: tokens.spacingVerticalS }}>📝 Feedback</Title3>
                    <Text style={{ marginBottom: tokens.spacingVerticalM }}>
                      {quizResults.feedback?.overallMessage}
                    </Text>
                    <Text style={{ fontStyle: 'italic' }}>
                      {quizResults.feedback?.encouragement}
                    </Text>
                  </Card>
                  
                  {/* Next Steps */}
                  {quizResults.feedback?.nextSteps && (
                    <Card style={{ marginBottom: tokens.spacingVerticalL, padding: tokens.spacingVerticalM }}>
                      <Title3 style={{ marginBottom: tokens.spacingVerticalS }}>🎯 Next Steps</Title3>
                      <ul style={{ marginLeft: tokens.spacingHorizontalL }}>
                        {quizResults.feedback.nextSteps.map((step: string, index: number) => (
                          <li key={index} style={{ marginBottom: tokens.spacingVerticalXS }}>
                            <Text>{step}</Text>
                          </li>
                        ))}
                      </ul>
                    </Card>
                  )}
                  
                  {/* Action Buttons */}
                  <div style={{ display: 'flex', justifyContent: 'center', gap: tokens.spacingHorizontalM }}>
                    {!quizResults.summary?.passed && (
                      <Button
                        appearance="primary"
                        onClick={() => {
                          setQuizAnswers({});
                          setQuizResults(null);
                          setQuizSubmitted(false);
                        }}
                      >
                        Retake Quiz
                      </Button>
                    )}
                    <Button
                      appearance="secondary"
                      onClick={closeQuiz}
                    >
                      Close
                    </Button>
                  </div>
                </div>
              ) : null}
            </Card>
          </div>
        )}
      </div>
    </>
  );
};

export default LearningJourneyPage;