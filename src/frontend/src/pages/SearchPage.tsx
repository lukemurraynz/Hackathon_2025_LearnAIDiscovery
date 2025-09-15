import React, { useState } from 'react';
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

interface SearchPageProps {
  onClippyContextChange: (context: 'search' | 'accessibility' | 'journey' | 'general') => void;
}

const SearchPage: React.FC<SearchPageProps> = ({ onClippyContextChange }) => {
  const [searchQuery, setSearchQuery] = useState('');
  const [isLoading, setIsLoading] = useState(false);
  const [results, setResults] = useState<any[]>([]);
  const [filters, setFilters] = useState({
    mvpName: '',
    productFilter: '',
    language: 'en',
    accessibilityNeeds: [] as string[]
  });

  React.useEffect(() => {
    onClippyContextChange('search');
  }, [onClippyContextChange]);

  const handleSearch = async () => {
    if (!filters.mvpName.trim()) {
      return;
    }

    setIsLoading(true);
    
    try {
      // Simulate API call
      await new Promise(resolve => setTimeout(resolve, 2000));
      
      // Mock results
      const mockResults = [
        {
          id: 1,
          title: `${filters.mvpName}'s Azure Security Best Practices`,
          type: 'Video',
          accessibilityScore: 95,
          language: filters.language,
          url: 'https://learn.microsoft.com/example1',
          hasTranscripts: true,
          hasCaptions: true,
          description: 'Comprehensive guide to Azure security with hands-on examples'
        },
        {
          id: 2,
          title: `${filters.mvpName}'s PowerShell Automation Guide`,
          type: 'Documentation',
          accessibilityScore: 88,
          language: filters.language,
          url: 'https://learn.microsoft.com/example2',
          hasTranscripts: false,
          hasCaptions: false,
          description: 'Learn automation techniques with PowerShell scripting'
        }
      ];
      
      setResults(mockResults);
    } catch (error) {
      console.error('Search error:', error);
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
                onSelectionChange={(_, data) => setFilters(prev => ({ ...prev, productFilter: data.selectedOptions[0] || '' }))}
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
                onSelectionChange={(_, data) => setFilters(prev => ({ ...prev, language: data.selectedOptions[0] || 'en' }))}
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

      {/* Results Section */}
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
                        <Badge appearance="outline">
                          {result.type}
                        </Badge>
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
                      <Text size={300} style={{ color: '#605e5c' }}>
                        {result.description}
                      </Text>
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