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
  Spinner
} from '@fluentui/react-components';
import { Search24Regular, Filter24Regular } from '@fluentui/react-icons';
import ContentSourcesCard, { ContentSourceItem } from '../components/ContentSourcesCard';

interface SearchPageProps {
  onMascotContextChange: (context: 'search' | 'accessibility' | 'journey' | 'general') => void;
}

const SearchPage: React.FC<SearchPageProps> = ({ onMascotContextChange }) => {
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

  React.useEffect(() => {
    onMascotContextChange('search');
  }, [onMascotContextChange]);

  const handleSearch = async () => {
    if (!filters.mvpName.trim()) return;

    setIsLoading(true);
    setSummary('');
    try {
      // 1) Validate MVP and harvest profile links (blog, GitHub, YouTube, etc.)
      const authorRes = await fetch(`/api/contentdiscovery/author?name=${encodeURIComponent(filters.mvpName)}`);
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
        setSummary(`MVP profile validated for ${authorJson?.mvp?.name}. Harvested profile links below.`);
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

  const handleAccessibilityChange = (value: string, checked: boolean) => {
    setFilters(prev => ({
      ...prev,
      accessibilityNeeds: checked 
        ? [...prev.accessibilityNeeds, value]
        : prev.accessibilityNeeds.filter(need => need !== value)
    }));
  };

  return (
    <div style={{ padding: '24px', maxWidth: '1200px', margin: '0 auto' }}>
      <div style={{ marginBottom: '32px' }}>
        <h2 style={{ 
          fontSize: '28px', 
          fontWeight: 600, 
          color: '#323130',
          marginBottom: '8px'
        }}>
          🎯 Content Discovery
        </h2>
        <Text style={{ fontSize: '16px', color: '#605e5c' }}>
          Find Microsoft Learn content from MVPs and experts with accessibility in mind
        </Text>
      </div>

      {/* Search Form */}
      <Card style={{ marginBottom: '24px', padding: '24px' }}>
        <div style={{ display: 'grid', gap: '16px' }}>
          <Field label="MVP/Author Name" required>
            <Input
              value={filters.mvpName}
              onChange={(_, data) => setFilters(prev => ({ ...prev, mvpName: data.value }))}
              placeholder="e.g., Luke Murray"
              contentBefore={<Search24Regular />}
            />
          </Field>

          <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: '16px' }}>
            <Field label="Product Focus">
              <Select 
                value={filters.productFilter}
                onChange={(_e, data) => setFilters(prev => ({ ...prev, productFilter: (data as any).value ?? '' }))}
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
            <div style={{ display: 'flex', flexWrap: 'wrap', gap: '12px', marginTop: '8px' }}>
              {[
                { value: 'captions', label: 'Captions' },
                { value: 'transcripts', label: 'Transcripts' },
                { value: 'screenReader', label: 'Screen Reader Compatible' },
                { value: 'highContrast', label: 'High Contrast Support' }
              ].map(item => (
                <Checkbox
                  key={item.value}
                  label={item.label}
                  checked={filters.accessibilityNeeds.includes(item.value)}
                  onChange={(_, data) => handleAccessibilityChange(item.value, !!data.checked)}
                />
              ))}
            </div>
          </Field>

          <Button 
            appearance="primary"
            onClick={handleSearch}
            disabled={!filters.mvpName.trim() || isLoading}
            icon={isLoading ? <Spinner size="tiny" /> : <Search24Regular />}
            style={{ justifySelf: 'start' }}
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
  );
};

export default SearchPage;