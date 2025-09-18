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
    padding: tokens.spacingVerticalXL,
    border: `3px solid ${tokens.colorBrandStroke1}`,
    background: `linear-gradient(145deg, ${tokens.colorNeutralBackground1}, ${tokens.colorNeutralBackground2})`,
    boxShadow: tokens.shadow16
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
  }
});

interface SearchPageProps {
  onMascotContextChange: (context: 'search' | 'accessibility' | 'journey' | 'general') => void;
  onSearchQuery?: (query: string) => void;
  onContentChange?: (content: string) => void;
}

const SearchPage: React.FC<SearchPageProps> = ({ onMascotContextChange, onSearchQuery, onContentChange }) => {
  const [searchQuery, setSearchQuery] = useState('');
  const [isLoading, setIsLoading] = useState(false);
  const [results, setResults] = useState<any[]>([]);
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

  React.useEffect(() => {
    onMascotContextChange('search');
  }, [onMascotContextChange]);

  const handleSearch = async () => {
    if (!filters.mvpName.trim()) return;

    // Notify agentic mascot about search query
    onSearchQuery?.(filters.mvpName);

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

      // Notify agentic mascot about content update
      const contentDescription = srvSources.map(s => `${s.title}: ${s.description}`).join('\n').substring(0, 500);
      onContentChange?.(contentDescription);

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
        setSummary(`No MVP profile match returned for ${filters.mvpName}. Showing community links when available.`);
      } else {
        setSummary(`Performed MVP directory lookup for ${filters.mvpName}.`);
      }

  // 2) Also call chat to augment with Learn/community sources discovered by SK
      const message = `Find high-quality content authored by ${filters.mvpName}${filters.productFilter ? ` about ${filters.productFilter}` : ''}. Prefer official sources and include accessibility considerations.`;
      const payload = {
        message,
        preferences: {
          language: filters.language || 'en',
          culturalContext: 'global',
          accessibilityNeeds: filters.accessibilityNeeds || [],
          learningStyle: 'mixed',
          experienceLevel: 'intermediate'
        }
      };

      const res = await fetch(`/api/contentdiscovery/chat`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(payload)
      });
      const json = res.ok ? await res.json() : null;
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
        className={hasCognitiveSupport ? `${styles.container} ${styles.focusContainer}` : styles.container}
        style={hasCognitiveSupport ? { fontSize: tokens.fontSizeBase300, lineHeight: '1.6' } : undefined}
      >
        <div style={{ marginBottom: tokens.spacingVerticalXL }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
            <div>
              <h2 style={{ 
                fontSize: hasVisualSupport ? '32px' : '28px', 
                fontWeight: 600, 
                color: hasVisualSupport ? tokens.colorBrandForeground1 : '#323130',
                marginBottom: '8px'
              }}>
                🎯 Content Discovery
              </h2>
              <Text style={{ 
                fontSize: hasVisualSupport ? '18px' : '16px', 
                color: '#605e5c' 
              }}>
                Find Microsoft Learn content from MVPs and experts with accessibility in mind
              </Text>
            </div>
            {hasHearingSupport && (
              <Button 
                appearance="subtle"
                icon={<SpeakerMuteFilled />}
                onClick={() => speakText('Content Discovery page. Find Microsoft Learn content from MVPs and experts with accessibility in mind.')}
                size={controlSize as any}
              >
                Speak
              </Button>
            )}
          </div>
        </div>

        {/* Search Form */}
        <Card className={hasVisualSupport ? styles.searchFormEnhanced : styles.searchForm}>
          <div style={{ display: 'grid', gap: hasMotorSupport ? tokens.spacingVerticalL : '16px' }}>
            <Field label="MVP/Author Name" required>
              <Input
                value={filters.mvpName}
                onChange={(_, data) => setFilters(prev => ({ ...prev, mvpName: data.value }))}
                placeholder="e.g., Luke Murray"
                contentBefore={<Search24Regular />}
                size={controlSize as any}
                style={hasMotorSupport ? { minHeight: 44 } : undefined}
              />
            </Field>

            <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: hasMotorSupport ? tokens.spacingHorizontalL : '16px' }}>
              <Field label="Product Focus">
                <Select 
                  value={filters.productFilter}
                  onChange={(_e, data) => setFilters(prev => ({ ...prev, productFilter: (data as any).value ?? '' }))}
                  size={controlSize as any}
                >
                  <option value="">All Products</option>
                  <option value="Azure">Azure</option>
                  <option value="Microsoft 365">Microsoft 365</option>
                  <option value="Power Platform">Power Platform</option>
                  <option value="Visual Studio">Visual Studio</option>
                  <option value="Teams">Teams</option>
                  <option value="SharePoint">SharePoint</option>
                </Select>
              </Field>

              <Field label="Language Preference">
                <Select 
                  value={filters.language}
                  onChange={(_e, data) => setFilters(prev => ({ ...prev, language: (data as any).value ?? 'en' }))}
                  size={controlSize as any}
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
            </Field>
          </div>

          <Field label="Accessibility Requirements">
            <div style={{ 
              display: 'flex', 
              flexWrap: 'wrap', 
              gap: hasMotorSupport ? tokens.spacingHorizontalL : '12px', 
              marginTop: '8px' 
            }}>
              {[
                { value: 'visual', label: 'Visual Support', description: 'High contrast, larger text, visual indicators' },
                { value: 'hearing', label: 'Hearing Support', description: 'Text-to-speech, captions, transcripts' },
                { value: 'motor', label: 'Motor Support', description: 'Larger controls, keyboard navigation' },
                { value: 'cognitive', label: 'Cognitive Support', description: 'Simplified layout, focus mode' }
              ].map(item => (
                item.value === 'motor' ? (
                  <div key={item.value} style={{ display: 'flex', alignItems: 'center', gap: tokens.spacingHorizontalXS }}>
                    <Checkbox
                      label={item.label}
                      checked={filters.accessibilityNeeds.includes(item.value)}
                      onChange={() => toggleAccessibility(item.value)}
                      style={hasMotorSupport ? { transform: 'scale(1.2)', transformOrigin: 'left center' } : undefined}
                      aria-describedby={`acc-${item.value}-desc`}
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
                  <Checkbox
                    key={item.value}
                    label={item.label}
                    checked={filters.accessibilityNeeds.includes(item.value)}
                    onChange={() => toggleAccessibility(item.value)}
                    style={hasMotorSupport ? { transform: 'scale(1.2)', transformOrigin: 'left center' } : undefined}
                    aria-describedby={`acc-${item.value}-desc`}
                  />
                )
              ))}
            </div>
            
            {/* Hidden descriptions for screen readers */}
            <div style={{ position: 'absolute', left: -10000, width: 1, height: 1, overflow: 'hidden' }}>
              <span id="acc-visual-desc">Adjusts contrast, sizes, and highlights to improve visibility of key elements.</span>
              <span id="acc-hearing-desc">Enables text-to-speech for summaries and content descriptions.</span>
              <span id="acc-motor-desc">Increases control sizes and spacing for easier interaction. Keyboard shortcuts: Ctrl+Enter to search, Ctrl+1 to focus MVP name input.</span>
              <span id="acc-cognitive-desc">Simplifies layout, increases font and line-height, and reduces distractions.</span>
            </div>
          </Field>

            <Button 
              appearance="primary"
              onClick={handleSearch}
              disabled={!filters.mvpName.trim() || isLoading}
              icon={isLoading ? <Spinner size="tiny" /> : <Search24Regular />}
              style={{ justifySelf: 'start' }}
              className={hasVisualSupport ? styles.buttonPrimaryEnhanced : styles.buttonPrimary}
              size={controlSize as any}
            >
              {isLoading ? 'Discovering Content...' : 'Discover Content'}
            </Button>
          </div>
        </Card>

      {/* MVP Verification */}
      {mvpInfo && (
        <Card style={{ marginBottom: '12px', padding: '12px', borderLeft: mvpInfo.isMvp ? '4px solid #107C10' : '4px solid #605e5c' }}>
          <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
            <Badge appearance={mvpInfo.isMvp ? 'filled' : 'outline'} color={mvpInfo.isMvp ? 'success' : 'warning'}>
              {mvpInfo.isMvp ? 'MVP Verified' : 'MVP Not Found'}
            </Badge>
            <Text size={300}>
              {mvpInfo.name || filters.mvpName}
            </Text>
            {mvpInfo.profileUrl && (
              <a href={mvpInfo.profileUrl} target="_blank" rel="noopener noreferrer" style={{ marginLeft: 'auto' }}>
                View MVP Profile
              </a>
            )}
          </div>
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

      {/* Results Section (sources) */}
      {results.length > 0 && (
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