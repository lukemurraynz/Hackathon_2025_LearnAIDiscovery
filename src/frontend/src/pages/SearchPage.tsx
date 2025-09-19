import React, { useMemo, useState } from 'react';
import { 
  Input, 
  Button, 
  Select, 
  Checkbox, 
  Field, 
  Card, 
  CardHeader, 
  CardPreview,
  Text,
  Badge,
  Spinner,
  makeStyles,
  tokens,
  Popover,
  PopoverTrigger,
  PopoverSurface
} from '@fluentui/react-components';
import { Search24Regular, Filter24Regular, SpeakerMuteFilled, KeyboardFilled, InfoFilled } from '@fluentui/react-icons';
import ContentSourcesCard, { ContentSourceItem } from '../components/ContentSourcesCard';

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
  searchForm: {
    marginBottom: tokens.spacingVerticalXL,
    padding: tokens.spacingVerticalXL
  },
  searchFormEnhanced: {
    marginBottom: tokens.spacingVerticalXL,
    padding: `${tokens.spacingVerticalXXL} ${tokens.spacingVerticalXL}`,
    border: `4px solid ${tokens.colorBrandStroke1}`,
    background: `linear-gradient(145deg, ${tokens.colorNeutralBackground1}, ${tokens.colorNeutralBackground2})`,
    boxShadow: tokens.shadow28,
    borderRadius: tokens.borderRadiusLarge,
    '& *': {
      fontSize: tokens.fontSizeBase300,
      lineHeight: '1.6'
    },
    '& label': {
      fontSize: tokens.fontSizeBase400,
      fontWeight: tokens.fontWeightSemibold,
      color: tokens.colorBrandForeground1
    }
  },
  buttonPrimary: {
    marginRight: tokens.spacingHorizontalM
  },
  buttonPrimaryEnhanced: {
    marginRight: tokens.spacingHorizontalM,
    padding: `${tokens.spacingVerticalL} ${tokens.spacingHorizontalXXL}`,
    fontSize: tokens.fontSizeBase400,
    fontWeight: tokens.fontWeightBold,
    boxShadow: tokens.shadow16,
    border: `3px solid ${tokens.colorBrandStroke1}`,
    minHeight: '48px',
    backgroundColor: tokens.colorBrandBackground,
    color: tokens.colorNeutralForegroundOnBrand,
    '&:hover': {
      backgroundColor: tokens.colorBrandBackgroundHover,
      boxShadow: tokens.shadow28,
      transform: 'translateY(-2px)'
    },
    '&:focus': {
      outline: `4px solid ${tokens.colorStrokeFocus2}`,
      outlineOffset: '2px'
    }
  },
  keyboardShortcutsPopup: {
    padding: tokens.spacingVerticalM,
    minWidth: '300px',
    maxWidth: '350px'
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
  },
  // Enhanced visual accessibility styles
  visualHeading: {
    fontSize: '36px',
    fontWeight: 700,
    color: tokens.colorBrandForeground1,
    marginBottom: '12px',
    textShadow: '1px 1px 2px rgba(0,0,0,0.1)',
    lineHeight: '1.4'
  },
  visualSubheading: {
    fontSize: '20px',
    color: tokens.colorNeutralForeground2,
    fontWeight: tokens.fontWeightSemibold,
    lineHeight: '1.5',
    marginBottom: '16px'
  },
  visualCard: {
    border: `3px solid ${tokens.colorBrandStroke1}`,
    backgroundColor: tokens.colorNeutralBackground1,
    borderRadius: tokens.borderRadiusLarge,
    boxShadow: tokens.shadow28,
    padding: tokens.spacingVerticalXXL,
    '& *': {
      fontSize: tokens.fontSizeBase300,
      lineHeight: '1.6'
    }
  },
  visualInput: {
    fontSize: tokens.fontSizeBase300,
    padding: tokens.spacingVerticalL,
    border: `3px solid ${tokens.colorNeutralStroke1}`,
    borderRadius: tokens.borderRadiusMedium,
    ':focus': {
      outline: `3px solid ${tokens.colorStrokeFocus2}`,
      outlineOffset: '2px'
    }
  },
  visualSelect: {
    fontSize: tokens.fontSizeBase300,
    padding: tokens.spacingVerticalL,
    border: `3px solid ${tokens.colorNeutralStroke1}`,
    borderRadius: tokens.borderRadiusMedium,
    minHeight: '48px',
    ':focus': {
      outline: `3px solid ${tokens.colorStrokeFocus2}`,
      outlineOffset: '2px'
    }
  },
  visualCheckbox: {
    '& .fui-Checkbox__indicator': {
      width: '20px',
      height: '20px',
      border: `3px solid ${tokens.colorNeutralStroke1}`
    },
    '& .fui-Checkbox__label': {
      fontSize: tokens.fontSizeBase300,
      fontWeight: tokens.fontWeightSemibold,
      marginLeft: tokens.spacingHorizontalM
    },
    '&:focus-within': {
      outline: `3px solid ${tokens.colorStrokeFocus2}`,
      outlineOffset: '2px',
      borderRadius: tokens.borderRadiusSmall
    }
  },
  visualLabel: {
    fontSize: tokens.fontSizeBase400,
    fontWeight: tokens.fontWeightBold,
    color: tokens.colorBrandForeground1,
    marginBottom: tokens.spacingVerticalS,
    display: 'block'
  },
  visualBadge: {
    fontSize: tokens.fontSizeBase300,
    padding: `${tokens.spacingVerticalS} ${tokens.spacingHorizontalM}`,
    fontWeight: tokens.fontWeightBold,
    border: `2px solid`,
    borderRadius: tokens.borderRadiusMedium
  },
  visualText: {
    fontSize: tokens.fontSizeBase300,
    lineHeight: '1.6',
    color: tokens.colorNeutralForeground1
  }
});

interface SearchPageProps {
  onMascotContextChange: (context: 'search' | 'accessibility' | 'journey' | 'general') => void;
  onVisualSupportChange?: (hasVisualSupport: boolean) => void;
}

const SearchPage: React.FC<SearchPageProps> = ({ onMascotContextChange, onVisualSupportChange }) => {
  const [searchQuery, setSearchQuery] = useState('');
  const [isLoading, setIsLoading] = useState(false);
  const [results, setResults] = useState<any[]>([]);
  const [mvpTable, setMvpTable] = useState<any[]>([]);
  const [authorSources, setAuthorSources] = useState<ContentSourceItem[]>([]);
  const [summary, setSummary] = useState<string>('');
  const [mvpInfo, setMvpInfo] = useState<{ isMvp?: boolean; profileUrl?: string; name?: string } | null>(null);
  const [filters, setFilters] = useState({
    mvpName: '',
    productFilter: '',
    language: 'en',
    accessibilityNeeds: [] as string[]
  });

  const styles = useStyles();

  // Derived accessibility flags
  const hasHearingSupport = filters.accessibilityNeeds.includes('hearing');
  const hasVisualSupport = filters.accessibilityNeeds.includes('visual');
  const hasMotorSupport = filters.accessibilityNeeds.includes('motor');
  const hasCognitiveSupport = filters.accessibilityNeeds.includes('cognitive');

  const speakText = (text: string) => {
    if ('speechSynthesis' in window) {
      const utterance = new SpeechSynthesisUtterance(text);
      utterance.rate = 0.8;
      utterance.pitch = 1;
      speechSynthesis.speak(utterance);
    }
  };

  const toggleAccessibility = (need: string) => {
    setFilters(prev => ({
      ...prev,
      accessibilityNeeds: prev.accessibilityNeeds.includes(need) 
        ? prev.accessibilityNeeds.filter(n => n !== need) 
        : [...prev.accessibilityNeeds, need]
    }));
  };

  // Control sizes for accessibility
  const controlSize = hasMotorSupport ? 'large' : 'medium';

  // Consider backend-tagged items as verifiable MVP content
  const hasVerifiableMvp = React.useMemo(() => {
    const tags = [
      'high-confidence mvp content',
      'mvp product content',
      'mvp product content|upgraded'
    ];
    return authorSources.some(s => typeof s.platform === 'string' && tags.some(t => s.platform!.toLowerCase().includes(t)));
  }, [authorSources]);

  React.useEffect(() => {
    onMascotContextChange('search');
  }, [onMascotContextChange]);

  // Notify parent component about Visual Support status changes
  React.useEffect(() => {
    if (onVisualSupportChange) {
      onVisualSupportChange(hasVisualSupport);
    }
  }, [hasVisualSupport, onVisualSupportChange]);

  const handleSearch = async () => {
    if (!filters.mvpName.trim()) return;

    setIsLoading(true);
    setSummary('');
    try {
      // 1) Validate MVP and harvest profile links (blog, GitHub, YouTube, etc.)
      const authorUrl = `/api/contentdiscovery/author?name=${encodeURIComponent(filters.mvpName)}${filters.productFilter ? `&productFilter=${encodeURIComponent(filters.productFilter)}` : ''}&language=${encodeURIComponent(filters.language)}`;
      const authorRes = await fetch(authorUrl);
      if (!authorRes.ok) throw new Error(`Author lookup failed: ${authorRes.status}`);
      const authorJson = await authorRes.json();
      setMvpInfo(authorJson?.mvp || null);

      // Prefer server-aggregated sources if provided
      const srvSources: ContentSourceItem[] = Array.isArray(authorJson?.sources)
        ? authorJson.sources.map((s: any) => ({
            title: s?.title || 'Untitled',
            url: s?.url,
            type: s?.type,
            platform: s?.source,
            description: s?.description || ''
          })).filter((x: ContentSourceItem) => !!x.url)
        : [];
      setAuthorSources(srvSources);

      // Links array with optional PreviewJson containing Title/Description
  const links = Array.isArray(authorJson?.links) ? authorJson.links : [];
      const authorMapped = links.map((l: any, idx: number) => {
        let title = '';
        let description = '';
        try {
          if (typeof l?.PreviewJson === 'string') {
            const pv = JSON.parse(l.PreviewJson);
            title = pv?.Title || '';
            description = pv?.Description || '';
          }
        } catch {}

        const resolvedTitle = title || l?.Url || 'Untitled';
        const typeFromPlatform = (l?.Platform || '').toString();
        // Normalize type display a bit
        const type = (l?.Type === 'code' ? 'Code' : l?.Type === 'video' ? 'Video' : l?.Type === 'blog' ? 'Blog' : (typeFromPlatform || 'Community')) as string;

        return {
          id: idx + 1,
          title: resolvedTitle,
          type,
          accessibilityScore: 70,
          language: filters.language || 'en',
          url: l?.Url,
          hasTranscripts: false,
          hasCaptions: false,
          description: description || ''
        };
      });

      // Informative summary line about MVP
      if (authorJson?.mvp?.isMvp) {
        setSummary(`MVP profile validated for ${authorJson?.mvp?.name}.`);
      } else if (authorJson?.mvp?.isMvp === false) {
        setSummary(`No MVP profile match returned for ${filters.mvpName}.`);
      } else {
        setSummary(`Performed MVP directory lookup for ${filters.mvpName}.`);
      }

  // 2) Also call chat to augment with Learn/community sources discovered by SK
      const productFocus = filters.productFilter && filters.productFilter !== "" ? filters.productFilter : "All Microsoft Products";
      const message = `Find high-quality content authored by ${filters.mvpName} about ${productFocus}. For MVP authors, prioritize verified MVP-authored content and create a structured table with content details. Include accessibility considerations.`;
      const payload = {
        message,
        preferences: {
          language: filters.language || 'en',
          culturalContext: 'global',
          accessibilityNeeds: filters.accessibilityNeeds || [],
          learningStyle: 'mixed',
          experienceLevel: 'intermediate',
          productFilter: productFocus // Add product filter to preferences
        }
      };

      const res = await fetch(`/api/contentdiscovery/chat`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(payload)
      });
      const json = res.ok ? await res.json() : null;

      // Handle strict MVP table if present
      if (Array.isArray(json?.mvpContentTable)) {
        setMvpTable(json.mvpContentTable);
      } else {
        setMvpTable([]);
      }

      // Fallback: generic sources for non-MVP flows
      const sources = Array.isArray(json?.sources) ? json.sources : [];
      const chatMapped = sources.map((it: any, idx: number) => ({
        id: authorMapped.length + idx + 1,
        title: it.title || 'Untitled',
        type: (it.type || 'Documentation'),
        accessibilityScore: Array.isArray(it.accessibilityFeatures) ? 90 : 70,
        language: filters.language || 'en',
        url: it.url,
        hasTranscripts: false,
        hasCaptions: false,
        description: it.description || ''
      }));
      // Merge by URL (author links first)
      const byUrl = new Map<string, any>();
      for (const item of [...authorMapped, ...chatMapped]) {
        if (item?.url && !byUrl.has(item.url)) byUrl.set(item.url, item);
      }
      setResults(Array.from(byUrl.values()));
      if (json && typeof json?.response === 'string' && json.response) {
        setSummary(prev => prev ? `${prev}\n\n${json.response}` : json.response);
      }
    } catch (error) {
      console.error('Chat error:', error);
      setResults([]);
      setSummary('');
    } finally {
      setIsLoading(false);
    }
  };

  // Keyboard shortcuts to support motor impairments
  React.useEffect(() => {
    if (!hasMotorSupport) return;
    const handler = (e: KeyboardEvent) => {
      // Ctrl+Enter: trigger search
      if (e.ctrlKey && (e.key === 'Enter' || e.key === 'Return')) {
        e.preventDefault();
        if (filters.mvpName.trim()) {
          handleSearch();
        }
      }
      // Ctrl+1: focus MVP name input
      if (e.ctrlKey && e.key === '1') {
        e.preventDefault();
        const input = document.querySelector('input[placeholder*="Luke Murray"]') as HTMLInputElement;
        if (input) input.focus();
      }
    };
    window.addEventListener('keydown', handler);
    return () => window.removeEventListener('keydown', handler);
  }, [hasMotorSupport, filters.mvpName]);

  // Re-trigger search when language changes if we have results
  React.useEffect(() => {
    if (results.length > 0 && filters.mvpName.trim()) {
      handleSearch();
    }
  }, [filters.language]);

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
        <div style={{ marginBottom: tokens.spacingVerticalXL }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
            <div>
              <h2 className={hasVisualSupport ? styles.visualHeading : ''} style={!hasVisualSupport ? { 
                fontSize: '28px', 
                fontWeight: 600, 
                color: '#323130',
                marginBottom: '8px'
              } : undefined}>
                🎯 Content Discovery
              </h2>
              <Text className={hasVisualSupport ? styles.visualSubheading : ''} style={!hasVisualSupport ? { 
                fontSize: '16px', 
                color: '#605e5c' 
              } : undefined}>
                Find Microsoft Learn content from MVPs and experts with accessibility in mind
              </Text>
            </div>
            {hasHearingSupport && (
              <Button 
                appearance="subtle"
                icon={<SpeakerMuteFilled />}
                onClick={() => speakText('Content Discovery page. Find Microsoft Learn content from MVPs and experts with accessibility in mind.')}
                size={controlSize as any}
                className={hasVisualSupport ? styles.buttonPrimaryEnhanced : ''}
              >
                Speak
              </Button>
            )}
          </div>
        </div>

        {/* Search Form */}
        <Card className={hasVisualSupport ? styles.searchFormEnhanced : styles.searchForm}>
          <div style={{ display: 'grid', gap: hasMotorSupport ? tokens.spacingVerticalL : '16px' }}>
            <Field 
              label={
                <span className={hasVisualSupport ? styles.visualLabel : ''}>
                  MVP/Author Name (Required)
                </span>
              } 
              required
            >
              <Input
                value={filters.mvpName}
                onChange={(_, data) => setFilters(prev => ({ ...prev, mvpName: data.value }))}
                placeholder="e.g., Luke Murray"
                contentBefore={<Search24Regular />}
                size={controlSize as any}
                className={hasVisualSupport ? styles.visualInput : ''}
                style={hasMotorSupport ? { minHeight: 44 } : undefined}
                aria-describedby="mvp-name-help"
              />
              {hasVisualSupport && (
                <Text id="mvp-name-help" className={styles.visualText} style={{ marginTop: '8px', fontSize: tokens.fontSizeBase200 }}>
                  Enter the name of a Microsoft MVP or community expert to discover their content
                </Text>
              )}
            </Field>

            <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: hasMotorSupport ? tokens.spacingHorizontalL : '16px' }}>
              <Field 
                label={
                  <span className={hasVisualSupport ? styles.visualLabel : ''}>
                    Product Focus
                  </span>
                }
              >
                <Select 
                  value={filters.productFilter}
                  onChange={(_e, data) => setFilters(prev => ({ ...prev, productFilter: (data as any).value ?? '' }))}
                  size={controlSize as any}
                  className={hasVisualSupport ? styles.visualSelect : ''}
                  aria-describedby="product-filter-help"
                >
                  <option value="">All Products</option>
                  <option value="Azure">Azure</option>
                  <option value="Microsoft 365">Microsoft 365</option>
                  <option value="Power Platform">Power Platform</option>
                  <option value="Visual Studio">Visual Studio</option>
                  <option value="Teams">Teams</option>
                  <option value="SharePoint">SharePoint</option>
                </Select>
                {hasVisualSupport && (
                  <Text id="product-filter-help" className={styles.visualText} style={{ marginTop: '8px', fontSize: tokens.fontSizeBase200 }}>
                    Filter content by specific Microsoft product or service
                  </Text>
                )}
              </Field>

              <Field 
                label={
                  <span className={hasVisualSupport ? styles.visualLabel : ''}>
                    Language Preference
                  </span>
                }
              >
                <Select 
                  value={filters.language}
                  onChange={(_e, data) => setFilters(prev => ({ ...prev, language: (data as any).value ?? 'en' }))}
                  size={controlSize as any}
                  className={hasVisualSupport ? styles.visualSelect : ''}
                  aria-describedby="language-help"
                >
                <option value="en">English</option>
                <option value="es">Spanish</option>
                <option value="fr">French</option>
                <option value="de">German</option>
                <option value="ja">Japanese</option>
                <option value="pt">Portuguese</option>
                <option value="zh">Chinese (Simplified)</option>
                <option value="hi">Hindi</option>
              </Select>
              {hasVisualSupport && (
                <Text id="language-help" className={styles.visualText} style={{ marginTop: '8px', fontSize: tokens.fontSizeBase200 }}>
                  Content will be prioritized in your preferred language
                </Text>
              )}
            </Field>
          </div>

          <Field 
            label={
              <span className={hasVisualSupport ? styles.visualLabel : ''}>
                Accessibility Requirements
              </span>
            }
          >
            {hasVisualSupport && (
              <Text className={styles.visualText} style={{ marginBottom: tokens.spacingVerticalM, display: 'block' }}>
                Select accessibility features to enhance your content discovery experience:
              </Text>
            )}
            <div style={{ 
              display: 'flex', 
              flexWrap: 'wrap', 
              gap: hasMotorSupport ? tokens.spacingHorizontalL : hasVisualSupport ? tokens.spacingHorizontalL : '12px', 
              marginTop: '8px' 
            }}>
              {[
                { 
                  value: 'visual', 
                  label: 'Visual Support', 
                  description: 'High contrast, larger text, visual indicators',
                  icon: '👁️'
                },
                { 
                  value: 'hearing', 
                  label: 'Hearing Support', 
                  description: 'Text-to-speech, captions, transcripts',
                  icon: '🔊'
                },
                { 
                  value: 'motor', 
                  label: 'Motor Support', 
                  description: 'Larger controls, keyboard navigation',
                  icon: '⌨️'
                },
                { 
                  value: 'cognitive', 
                  label: 'Cognitive Support', 
                  description: 'Simplified layout, focus mode',
                  icon: '🧠'
                }
              ].map(item => (
                item.value === 'motor' ? (
                  <div key={item.value} style={{ display: 'flex', alignItems: 'center', gap: tokens.spacingHorizontalXS }}>
                    <div className={hasVisualSupport ? styles.visualCheckbox : ''}>
                      <Checkbox
                        label={
                          hasVisualSupport ? 
                            <span style={{ display: 'flex', alignItems: 'center', gap: '8px' }}>
                              <span>{item.icon}</span>
                              <span>{item.label}</span>
                            </span> : 
                            item.label
                        }
                        checked={filters.accessibilityNeeds.includes(item.value)}
                        onChange={() => toggleAccessibility(item.value)}
                        style={hasMotorSupport ? { transform: 'scale(1.2)', transformOrigin: 'left center' } : undefined}
                        aria-describedby={`acc-${item.value}-desc`}
                      />
                    </div>
                    {hasVisualSupport && (
                      <Text style={{ 
                        fontSize: tokens.fontSizeBase200, 
                        color: tokens.colorNeutralForeground3,
                        maxWidth: '200px',
                        marginTop: '4px'
                      }}>
                        {item.description}
                      </Text>
                    )}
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
                            <Text size={200}>Start content discovery</Text>
                            <Text className={styles.shortcutKey}>Ctrl + Enter</Text>
                          </div>
                          <div className={styles.keyboardShortcut}>
                            <Text size={200}>Focus MVP name input</Text>
                            <Text className={styles.shortcutKey}>Ctrl + 1</Text>
                          </div>
                          <div style={{ marginTop: tokens.spacingVerticalS, paddingTop: tokens.spacingVerticalS, borderTop: `1px solid ${tokens.colorNeutralStroke2}` }}>
                            <Text size={100} style={{ color: tokens.colorNeutralForeground3, fontStyle: 'italic' }}>
                              These shortcuts are available when motor support is enabled
                            </Text>
                          </div>
                        </PopoverSurface>
                      </Popover>
                    )}
                  </div>
                ) : (
                  <div key={item.value} style={{ display: 'flex', flexDirection: 'column', gap: '4px' }}>
                    <div className={hasVisualSupport ? styles.visualCheckbox : ''}>
                      <Checkbox
                        label={
                          hasVisualSupport ? 
                            <span style={{ display: 'flex', alignItems: 'center', gap: '8px' }}>
                              <span>{item.icon}</span>
                              <span>{item.label}</span>
                            </span> : 
                            item.label
                        }
                        checked={filters.accessibilityNeeds.includes(item.value)}
                        onChange={() => toggleAccessibility(item.value)}
                        style={hasMotorSupport ? { transform: 'scale(1.2)', transformOrigin: 'left center' } : undefined}
                        aria-describedby={`acc-${item.value}-desc`}
                      />
                    </div>
                    {hasVisualSupport && (
                      <Text style={{ 
                        fontSize: tokens.fontSizeBase200, 
                        color: tokens.colorNeutralForeground3,
                        maxWidth: '200px',
                        marginLeft: hasVisualSupport ? '28px' : '0',
                        lineHeight: '1.4'
                      }}>
                        {item.description}
                      </Text>
                    )}
                  </div>
                )
              ))}
            </div>
            
            {/* Enhanced descriptions for screen readers and visual users */}
            <div style={{ position: 'absolute', left: -10000, width: 1, height: 1, overflow: 'hidden' }}>
              <span id="acc-visual-desc">Adjusts contrast, sizes, and highlights to improve visibility of key elements. Increases font sizes, adds visual borders, and enhances color contrast throughout the interface.</span>
              <span id="acc-hearing-desc">Enables text-to-speech for summaries and content descriptions. Adds audio playback buttons for important content.</span>
              <span id="acc-motor-desc">Increases control sizes and spacing for easier interaction. Keyboard shortcuts: Ctrl+Enter to search, Ctrl+1 to focus MVP name input. All controls are enlarged for easier targeting.</span>
              <span id="acc-cognitive-desc">Simplifies layout, increases font and line-height, and reduces distractions. Adds focus overlays and clearer visual hierarchy.</span>
            </div>
          </Field>

            <div style={{ display: 'flex', gap: tokens.spacingHorizontalM, alignItems: 'center', justifyContent: 'flex-start' }}>
              <Button 
                appearance="primary"
                onClick={handleSearch}
                disabled={!filters.mvpName.trim() || isLoading}
                icon={isLoading ? <Spinner size="tiny" /> : <Search24Regular />}
                className={hasVisualSupport ? styles.buttonPrimaryEnhanced : styles.buttonPrimary}
                size={controlSize as any}
                aria-describedby="search-button-help"
              >
                {isLoading ? 'Discovering Content...' : 'Discover Content'}
              </Button>
              
              {hasVisualSupport && (
                <Text id="search-button-help" className={styles.visualText} style={{ fontSize: tokens.fontSizeBase200 }}>
                  Click to find content from the specified MVP across Microsoft Learn and community sources
                </Text>
              )}
            </div>
          </div>
        </Card>

      {/* Enhanced MVP Verification */}
      {mvpInfo && (
        <Card 
          className={hasVisualSupport ? styles.visualCard : ''}
          style={{ 
            marginBottom: '12px', 
            padding: hasVisualSupport ? tokens.spacingVerticalXL : '12px', 
            borderLeft: mvpInfo.isMvp 
              ? hasVisualSupport 
                ? '6px solid #107C10' 
                : '4px solid #107C10' 
              : hasVisualSupport 
                ? '6px solid #605e5c' 
                : '4px solid #605e5c' 
          }}
        >
          <div style={{ display: 'flex', alignItems: 'center', gap: hasVisualSupport ? '12px' : '8px' }}>
            <Badge 
              appearance={mvpInfo.isMvp ? 'filled' : 'outline'} 
              color={mvpInfo.isMvp ? 'success' : 'warning'}
              className={hasVisualSupport ? styles.visualBadge : ''}
              style={hasVisualSupport ? {
                borderColor: mvpInfo.isMvp ? '#107C10' : '#D83B01'
              } : undefined}
            >
              {mvpInfo.isMvp ? '✅ MVP Verified' : '⚠️ MVP Not Found'}
            </Badge>
            <Text 
              size={hasVisualSupport ? 400 : 300}
              className={hasVisualSupport ? styles.visualText : ''}
              weight="semibold"
            >
              {mvpInfo.name || filters.mvpName}
            </Text>
            {mvpInfo.profileUrl && (
              <a 
                href={mvpInfo.profileUrl} 
                target="_blank" 
                rel="noopener noreferrer" 
                style={{ 
                  marginLeft: 'auto',
                  fontSize: hasVisualSupport ? tokens.fontSizeBase300 : 'inherit',
                  fontWeight: hasVisualSupport ? tokens.fontWeightSemibold : 'normal',
                  textDecoration: 'underline',
                  color: tokens.colorBrandForeground1
                }}
                aria-label={`View MVP profile for ${mvpInfo.name || filters.mvpName} in new tab`}
              >
                View MVP Profile →
              </a>
            )}
          </div>
          {hasVisualSupport && mvpInfo.isMvp && (
            <Text className={styles.visualText} style={{ marginTop: tokens.spacingVerticalS, fontStyle: 'italic' }}>
              This author has been verified as a Microsoft Most Valuable Professional (MVP) with expertise in Microsoft technologies.
            </Text>
          )}
        </Card>
      )}

      {/* Author Social Content */}
      {authorSources.length > 0 && (
        <ContentSourcesCard title="📣 From the author's profile links" items={authorSources} />
      )}

      {/* Summary Section (from author + LLM) */}
      {summary && (
        <Card style={{ marginBottom: '16px', padding: '16px' }}>
          <Text size={300}>
            {summary}
          </Text>
        </Card>
      )}

      {/* Strict MVP Table Results Section */}
      {mvpTable.length > 0 && (
        <Card className={hasVisualSupport ? styles.visualCard : ''} style={{ marginBottom: '24px' }}>
          <div style={{ marginBottom: '16px' }}>
            <h3 className={hasVisualSupport ? styles.visualHeading : ''} style={!hasVisualSupport ? { 
              fontSize: '20px', 
              fontWeight: 600, 
              marginBottom: '16px', 
              color: '#323130' 
            } : undefined}>
              🏆 MVP-Authored Microsoft Product Content ({mvpTable.length} found)
            </h3>
            {hasVisualSupport && (
              <Text className={styles.visualText} style={{ marginBottom: '16px' }}>
                Verified content created by the Microsoft MVP, organized by product and content type for easy discovery.
              </Text>
            )}
          </div>
          <div style={{ 
            overflowX: 'auto',
            border: hasVisualSupport ? `3px solid ${tokens.colorBrandStroke1}` : '1px solid #e1dfdd',
            borderRadius: tokens.borderRadiusMedium,
            backgroundColor: tokens.colorNeutralBackground1
          }}>
            <table style={{ 
              width: '100%', 
              borderCollapse: 'collapse',
              fontSize: hasVisualSupport ? tokens.fontSizeBase300 : 'inherit',
              lineHeight: hasVisualSupport ? '1.6' : 'normal'
            }}>
              <thead>
                <tr style={{ 
                  background: hasVisualSupport ? tokens.colorBrandBackground : '#f3f2f1',
                  color: hasVisualSupport ? tokens.colorNeutralForegroundOnBrand : 'inherit'
                }}>
                  <th style={{ 
                    padding: hasVisualSupport ? '16px 12px' : '12px 8px', 
                    textAlign: 'left',
                    fontWeight: tokens.fontWeightBold,
                    borderBottom: hasVisualSupport ? `2px solid ${tokens.colorBrandStroke1}` : '2px solid #d1cfcd',
                    fontSize: hasVisualSupport ? tokens.fontSizeBase300 : 'inherit'
                  }}>Content Type</th>
                  <th style={{ 
                    padding: hasVisualSupport ? '16px 12px' : '12px 8px', 
                    textAlign: 'left',
                    fontWeight: tokens.fontWeightBold,
                    borderBottom: hasVisualSupport ? `2px solid ${tokens.colorBrandStroke1}` : '2px solid #d1cfcd',
                    fontSize: hasVisualSupport ? tokens.fontSizeBase300 : 'inherit'
                  }}>Product Type</th>
                  <th style={{ 
                    padding: hasVisualSupport ? '16px 12px' : '12px 8px', 
                    textAlign: 'left',
                    fontWeight: tokens.fontWeightBold,
                    borderBottom: hasVisualSupport ? `2px solid ${tokens.colorBrandStroke1}` : '2px solid #d1cfcd',
                    fontSize: hasVisualSupport ? tokens.fontSizeBase300 : 'inherit'
                  }}>Learn Taxonomy</th>
                  <th style={{ 
                    padding: hasVisualSupport ? '16px 12px' : '12px 8px', 
                    textAlign: 'left',
                    fontWeight: tokens.fontWeightBold,
                    borderBottom: hasVisualSupport ? `2px solid ${tokens.colorBrandStroke1}` : '2px solid #d1cfcd',
                    fontSize: hasVisualSupport ? tokens.fontSizeBase300 : 'inherit'
                  }}>Link</th>
                  <th style={{ 
                    padding: hasVisualSupport ? '16px 12px' : '12px 8px', 
                    textAlign: 'left',
                    fontWeight: tokens.fontWeightBold,
                    borderBottom: hasVisualSupport ? `2px solid ${tokens.colorBrandStroke1}` : '2px solid #d1cfcd',
                    fontSize: hasVisualSupport ? tokens.fontSizeBase300 : 'inherit'
                  }}>Author</th>
                  <th style={{ 
                    padding: hasVisualSupport ? '16px 12px' : '12px 8px', 
                    textAlign: 'left',
                    fontWeight: tokens.fontWeightBold,
                    borderBottom: hasVisualSupport ? `2px solid ${tokens.colorBrandStroke1}` : '2px solid #d1cfcd',
                    fontSize: hasVisualSupport ? tokens.fontSizeBase300 : 'inherit'
                  }}>Published</th>
                  <th style={{ 
                    padding: hasVisualSupport ? '16px 12px' : '12px 8px', 
                    textAlign: 'left',
                    fontWeight: tokens.fontWeightBold,
                    borderBottom: hasVisualSupport ? `2px solid ${tokens.colorBrandStroke1}` : '2px solid #d1cfcd',
                    fontSize: hasVisualSupport ? tokens.fontSizeBase300 : 'inherit'
                  }}>Popularity</th>
                  <th style={{ 
                    padding: hasVisualSupport ? '16px 12px' : '12px 8px', 
                    textAlign: 'left',
                    fontWeight: tokens.fontWeightBold,
                    borderBottom: hasVisualSupport ? `2px solid ${tokens.colorBrandStroke1}` : '2px solid #d1cfcd',
                    fontSize: hasVisualSupport ? tokens.fontSizeBase300 : 'inherit'
                  }}>Content Level</th>
                  <th style={{ 
                    padding: hasVisualSupport ? '16px 12px' : '12px 8px', 
                    textAlign: 'left',
                    fontWeight: tokens.fontWeightBold,
                    borderBottom: hasVisualSupport ? `2px solid ${tokens.colorBrandStroke1}` : '2px solid #d1cfcd',
                    fontSize: hasVisualSupport ? tokens.fontSizeBase300 : 'inherit'
                  }}>Points</th>
                  <th style={{ 
                    padding: hasVisualSupport ? '16px 12px' : '12px 8px', 
                    textAlign: 'left',
                    fontWeight: tokens.fontWeightBold,
                    borderBottom: hasVisualSupport ? `2px solid ${tokens.colorBrandStroke1}` : '2px solid #d1cfcd',
                    fontSize: hasVisualSupport ? tokens.fontSizeBase300 : 'inherit'
                  }}>Summary</th>
                </tr>
              </thead>
              <tbody>
                {mvpTable.map((item, idx) => (
                  <tr key={idx} style={{ 
                    borderBottom: hasVisualSupport ? `2px solid ${tokens.colorNeutralStroke2}` : '1px solid #e1dfdd',
                    backgroundColor: idx % 2 === 0 ? 
                      (hasVisualSupport ? tokens.colorNeutralBackground2 : '#fafafa') : 
                      'transparent'
                  }}>
                    <td style={{ 
                      padding: hasVisualSupport ? '12px' : '8px',
                      fontSize: hasVisualSupport ? tokens.fontSizeBase300 : 'inherit',
                      verticalAlign: 'top'
                    }}>
                      <Badge appearance="outline" style={{ 
                        fontSize: hasVisualSupport ? tokens.fontSizeBase200 : 'inherit' 
                      }}>
                        {item.contentType || 'N/A'}
                      </Badge>
                    </td>
                    <td style={{ 
                      padding: hasVisualSupport ? '12px' : '8px',
                      fontSize: hasVisualSupport ? tokens.fontSizeBase300 : 'inherit',
                      verticalAlign: 'top',
                      fontWeight: tokens.fontWeightSemibold,
                      color: tokens.colorBrandForeground1
                    }}>
                      {item.productType || 'N/A'}
                    </td>
                    <td style={{ 
                      padding: hasVisualSupport ? '12px' : '8px',
                      fontSize: hasVisualSupport ? tokens.fontSizeBase300 : 'inherit',
                      verticalAlign: 'top',
                      maxWidth: '200px'
                    }}>
                      <Text weight="semibold" style={{ 
                        color: tokens.colorNeutralForeground1,
                        fontSize: hasVisualSupport ? tokens.fontSizeBase300 : 'inherit'
                      }}>
                        {item.learnTaxonomy || item.summary || 'N/A'}
                      </Text>
                    </td>
                    <td style={{ 
                      padding: hasVisualSupport ? '12px' : '8px',
                      fontSize: hasVisualSupport ? tokens.fontSizeBase300 : 'inherit',
                      verticalAlign: 'top'
                    }}>
                      {item.url ? (
                        <a 
                          href={item.url} 
                          target="_blank" 
                          rel="noopener noreferrer"
                          style={{ 
                            color: tokens.colorBrandForeground1,
                            textDecoration: 'underline',
                            fontSize: hasVisualSupport ? tokens.fontSizeBase300 : 'inherit',
                            fontWeight: hasVisualSupport ? tokens.fontWeightSemibold : 'normal'
                          }}
                          aria-label={`View content: ${item.learnTaxonomy || 'MVP content'}`}
                        >
                          View Content
                        </a>
                      ) : (
                        <Text style={{ 
                          color: tokens.colorNeutralForeground3,
                          fontSize: hasVisualSupport ? tokens.fontSizeBase300 : 'inherit'
                        }}>
                          No URL
                        </Text>
                      )}
                    </td>
                    <td style={{ 
                      padding: hasVisualSupport ? '12px' : '8px',
                      fontSize: hasVisualSupport ? tokens.fontSizeBase300 : 'inherit',
                      verticalAlign: 'top'
                    }}>
                      {item.author || 'N/A'}
                    </td>
                    <td style={{ 
                      padding: hasVisualSupport ? '12px' : '8px',
                      fontSize: hasVisualSupport ? tokens.fontSizeBase300 : 'inherit',
                      verticalAlign: 'top'
                    }}>
                      {item.publishedDate || 'N/A'}
                    </td>
                    <td style={{ 
                      padding: hasVisualSupport ? '12px' : '8px',
                      fontSize: hasVisualSupport ? tokens.fontSizeBase300 : 'inherit',
                      verticalAlign: 'top'
                    }}>
                      {item.popularity || 'N/A'}
                    </td>
                    <td style={{ 
                      padding: hasVisualSupport ? '12px' : '8px',
                      fontSize: hasVisualSupport ? tokens.fontSizeBase300 : 'inherit',
                      verticalAlign: 'top'
                    }}>
                      <Badge 
                        appearance="filled" 
                        color={
                          (item.points >= 250) ? 'danger' : 
                          (item.points >= 200) ? 'warning' : 
                          (item.points >= 150) ? 'brand' : 'success'
                        }
                        style={{ 
                          fontSize: hasVisualSupport ? tokens.fontSizeBase200 : 'inherit' 
                        }}
                      >
                        {item.contentLevel || 'Beginner'}
                      </Badge>
                    </td>
                    <td style={{ 
                      padding: hasVisualSupport ? '12px' : '8px',
                      fontSize: hasVisualSupport ? tokens.fontSizeBase300 : 'inherit',
                      verticalAlign: 'top',
                      fontWeight: tokens.fontWeightBold,
                      color: tokens.colorBrandForeground1
                    }}>
                      {item.points || 100}
                    </td>
                    <td style={{ 
                      padding: hasVisualSupport ? '12px' : '8px',
                      fontSize: hasVisualSupport ? tokens.fontSizeBase300 : 'inherit',
                      verticalAlign: 'top',
                      maxWidth: '320px'
                    }}>
                      <Text style={{ color: tokens.colorNeutralForeground2 }}>
                        {item.summary || '—'}
                      </Text>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          {hasHearingSupport && mvpTable.length > 0 && (
            <div style={{ marginTop: '16px' }}>
              <Button 
                appearance="subtle"
                icon={<SpeakerMuteFilled />}
                onClick={() => speakText(`MVP content table contains ${mvpTable.length} items covering various Microsoft products and content types.`)}
                size={controlSize as any}
                className={hasVisualSupport ? styles.buttonPrimaryEnhanced : ''}
              >
                Read Table Summary
              </Button>
            </div>
          )}
        </Card>
      )}
      {/* No MVP content found message (only when neither strict table nor backend verifiable tags exist) */}
      {mvpTable && mvpTable.length === 0 && mvpInfo?.isMvp && !hasVerifiableMvp && (
        <Card 
          className={hasVisualSupport ? styles.visualCard : ''}
          style={{ 
            marginBottom: '16px', 
            padding: hasVisualSupport ? tokens.spacingVerticalXL : '16px', 
            background: hasVisualSupport ? 'linear-gradient(145deg, #fffbe6, #fff8d1)' : '#fffbe6', 
            border: hasVisualSupport ? `3px solid #f8d568` : '1px solid #f8d568',
            borderRadius: tokens.borderRadiusMedium
          }}
        >
          <div style={{ display: 'flex', alignItems: 'center', gap: '12px' }}>
            <Text 
              size={hasVisualSupport ? 400 : 300} 
              style={{ 
                color: '#8a6d3b',
                fontSize: hasVisualSupport ? tokens.fontSizeBase400 : 'inherit',
                fontWeight: hasVisualSupport ? tokens.fontWeightSemibold : 'normal'
              }}
            >
              ⚠️ No verifiable MVP-authored Microsoft Product content found for the specified criteria.
            </Text>
          </div>
          {hasVisualSupport && (
            <Text style={{ 
              marginTop: '8px',
              color: '#8a6d3b',
              fontSize: tokens.fontSizeBase300,
              fontStyle: 'italic'
            }}>
              Try adjusting the product filter or checking the MVP's profile links below for community content.
            </Text>
          )}
          {hasHearingSupport && (
            <Button 
              appearance="subtle"
              icon={<SpeakerMuteFilled />}
              onClick={() => speakText('No verifiable MVP-authored Microsoft Product content found for the specified criteria. Try adjusting the product filter or checking community content below.')}
              style={{ marginTop: '8px' }}
              size={controlSize as any}
            >
              Read Message
            </Button>
          )}
        </Card>
      )}
      {/* Fallback: generic results for non-MVP flows */}
      {results.length > 0 && mvpTable.length === 0 && (
        <div>
          <h3 style={{ fontSize: '20px', fontWeight: 600, marginBottom: '16px' }}>
            📊 Results ({results.length} found)
          </h3>
          <div style={{ display: 'grid', gap: '16px' }}>
            {results.map(result => (
              <Card key={result.id} style={{ padding: '20px' }}>
                <CardHeader
                  header={
                    <div>
                      <Text weight="semibold" size={400}>
                        {result.title}
                      </Text>
                      <div style={{ display: 'flex', gap: '8px', marginTop: '8px' }}>
                        <Badge appearance="outline">{result.type}</Badge>
                        <Badge appearance="outline">
                          {result.language.toUpperCase()}
                        </Badge>
                        <Badge 
                          appearance={result.accessibilityScore >= 90 ? 'filled' : 'outline'}
                          color={result.accessibilityScore >= 90 ? 'success' : 
                                result.accessibilityScore >= 70 ? 'warning' : 'danger'}
                        >
                          ♿ {result.accessibilityScore}%
                        </Badge>
                      </div>
                    </div>
                  }
                  description={
                    <div style={{ marginTop: '12px' }}>
                      <Text size={300} style={{ color: '#605e5c' }}>{result.description}</Text>
                      {result.url && (
                        <div style={{ marginTop: '8px' }}>
                          <a href={result.url} target="_blank" rel="noopener noreferrer">
                            {result.url.includes('microsoft.com') ? 'Open on Microsoft Learn' : 'Open source'}
                          </a>
                        </div>
                      )}
                      <div style={{ display: 'flex', gap: '12px', marginTop: '8px', fontSize: '12px' }}>
                        {result.hasCaptions && <span>📹 Captions Available</span>}
                        {result.hasTranscripts && <span>📝 Transcripts Available</span>}
                      </div>
                    </div>
                  }
                />
              </Card>
            ))}
          </div>
        </div>
      )}
      </div>
    </>
  );
};

export default SearchPage;