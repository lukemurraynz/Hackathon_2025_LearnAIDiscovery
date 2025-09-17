import React from 'react';
import axios from 'axios';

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

interface LearningJourneyPageProps {
  onMascotContextChange: (context: 'search' | 'accessibility' | 'journey' | 'general') => void;
}

const LearningJourneyPage: React.FC<LearningJourneyPageProps> = ({ onMascotContextChange }) => {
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

  const toggleAcc = (need: string) => {
    setAccessibilityNeeds((prev) => prev.includes(need) ? prev.filter(n => n !== need) : [...prev, need]);
  };

  const createJourney = async () => {
    setLoading(true);
    setError(null);
    setResult(null);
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

  return (
    <div style={{ padding: '24px', maxWidth: '1200px', margin: '0 auto' }}>
      <h2>🗺️ Learning Journey</h2>
      <p>Create personalized learning paths based on your preferences and accessibility needs. This uses Microsoft Learn as the primary source via MCP.</p>

      <div style={{ display: 'grid', gap: 12, gridTemplateColumns: '1fr 1fr' }}>
        <label style={{ display: 'flex', flexDirection: 'column' }}>
          <span>Topic</span>
          <input aria-label="Topic" value={topic} onChange={e => setTopic(e.target.value)} />
        </label>
        <label style={{ display: 'flex', flexDirection: 'column' }}>
          <span>Language</span>
          <input aria-label="Language" value={language} onChange={e => setLanguage(e.target.value)} />
        </label>
        <label style={{ display: 'flex', flexDirection: 'column' }}>
          <span>Current level</span>
          <select aria-label="Current level" value={currentLevel} onChange={e => setCurrentLevel(e.target.value as any)}>
            <option value="beginner">Beginner</option>
            <option value="intermediate">Intermediate</option>
            <option value="advanced">Advanced</option>
          </select>
        </label>
        <label style={{ display: 'flex', flexDirection: 'column' }}>
          <span>Target level</span>
          <select aria-label="Target level" value={targetLevel} onChange={e => setTargetLevel(e.target.value as any)}>
            <option value="intermediate">Intermediate</option>
            <option value="advanced">Advanced</option>
          </select>
        </label>
        <label style={{ display: 'flex', flexDirection: 'column' }}>
          <span>Learning style</span>
          <select aria-label="Learning style" value={learningStyle} onChange={e => setLearningStyle(e.target.value)}>
            <option value="mixed">Mixed</option>
            <option value="visual">Visual</option>
            <option value="auditory">Auditory</option>
            <option value="kinesthetic">Kinesthetic</option>
            <option value="reading">Reading/Writing</option>
          </select>
        </label>
        <label style={{ display: 'flex', flexDirection: 'column' }}>
          <span>Time constraints</span>
          <input aria-label="Time constraints" value={timeConstraints} onChange={e => setTimeConstraints(e.target.value)} />
        </label>
      </div>

      <fieldset style={{ marginTop: 12 }}>
        <legend>Accessibility needs</legend>
        <label style={{ marginRight: 12 }}>
          <input type="checkbox" checked={accessibilityNeeds.includes('visual')} onChange={() => toggleAcc('visual')} /> Visual
        </label>
        <label style={{ marginRight: 12 }}>
          <input type="checkbox" checked={accessibilityNeeds.includes('hearing')} onChange={() => toggleAcc('hearing')} /> Hearing
        </label>
        <label style={{ marginRight: 12 }}>
          <input type="checkbox" checked={accessibilityNeeds.includes('motor')} onChange={() => toggleAcc('motor')} /> Motor
        </label>
        <label>
          <input type="checkbox" checked={accessibilityNeeds.includes('cognitive')} onChange={() => toggleAcc('cognitive')} /> Cognitive
        </label>
      </fieldset>

      <button onClick={createJourney} disabled={loading} aria-busy={loading} style={{ marginTop: 16 }}>
        {loading ? 'Creating…' : 'Create learning journey'}
      </button>

      {error && (
        <div role="alert" style={{ color: 'crimson', marginTop: 12 }}>{error}</div>
      )}

      {result && (
        <div style={{ marginTop: 24 }}>
          <h3>Plan</h3>
          <p><strong>Topic:</strong> {result.learningJourney.topic}</p>
          <p><strong>Time:</strong> {result.learningJourney.totalEstimatedTime} | <strong>Confidence:</strong> {result.learningJourney.confidenceLevel}</p>
          {result.learningJourney.prerequisites.length > 0 && (
            <div>
              <strong>Prerequisites:</strong>
              <ul>{result.learningJourney.prerequisites.map((p,i) => <li key={i}>{p}</li>)}</ul>
            </div>
          )}
          <div>
            {result.learningJourney.phases.map((ph, idx) => (
              <section key={idx} style={{ border: '1px solid #ddd', padding: 12, borderRadius: 8, marginBottom: 12 }}>
                <h4>{ph.phase} ({ph.difficultyRange})</h4>
                <p>Estimated: {ph.estimatedDuration}</p>
                {ph.learningObjectives.length > 0 && (
                  <>
                    <strong>Objectives</strong>
                    <ul>{ph.learningObjectives.map((o,i) => <li key={i}>{o}</li>)}</ul>
                  </>
                )}
                {ph.contentTypes.length > 0 && (
                  <>
                    <strong>Content types</strong>
                    <ul>{ph.contentTypes.map((c,i) => <li key={i}>{c}</li>)}</ul>
                  </>
                )}
                {ph.assessmentMethods.length > 0 && (
                  <>
                    <strong>Assessments</strong>
                    <ul>{ph.assessmentMethods.map((a,i) => <li key={i}>{a}</li>)}</ul>
                  </>
                )}
                {ph.accessibilityFeatures.length > 0 && (
                  <>
                    <strong>Accessibility</strong>
                    <ul>{ph.accessibilityFeatures.map((a,i) => <li key={i}>{a}</li>)}</ul>
                  </>
                )}
              </section>
            ))}
          </div>
          {result.sources.length > 0 && (
            <div>
              <h3>Sources</h3>
              <ul>
                {result.sources.map((s, i) => (
                  <li key={i}><a href={s.url} target="_blank" rel="noreferrer">{s.title}</a> – {s.source}</li>
                ))}
              </ul>
            </div>
          )}
        </div>
      )}
    </div>
  );
};

export default LearningJourneyPage;