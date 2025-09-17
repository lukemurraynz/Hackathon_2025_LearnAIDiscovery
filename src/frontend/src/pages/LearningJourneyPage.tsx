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
    if (completedPhases.includes(phaseIndex)) return '#28a745'; // Green for completed
    if (phaseIndex === activePhase) return '#007bff'; // Blue for active
    return '#6c757d'; // Gray for future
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
          {/* Journey Overview */}
          <div style={{ 
            background: hasVisualSupport ? 'linear-gradient(135deg, #667eea 0%, #764ba2 100%)' : '#f8f9fa',
            color: hasVisualSupport ? 'white' : 'black',
            padding: '20px', 
            borderRadius: '12px', 
            marginBottom: '24px',
            border: hasVisualSupport ? '3px solid #ffd700' : '1px solid #ddd'
          }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
              <div>
                <h3 style={{ margin: 0, fontSize: '1.5em' }}>📋 {result.learningJourney.topic}</h3>
                <p style={{ margin: '8px 0 0 0', opacity: 0.9 }}>
                  ⏱️ {result.learningJourney.totalEstimatedTime} • 
                  🎯 Confidence: {result.learningJourney.confidenceLevel}
                </p>
              </div>
              {hasHearingSupport && (
                <button 
                  onClick={() => speakText(`Learning journey for ${result.learningJourney.topic}. Duration: ${result.learningJourney.totalEstimatedTime}. Confidence level: ${result.learningJourney.confidenceLevel}`)}
                  style={{ 
                    background: 'rgba(255,255,255,0.2)', 
                    border: '1px solid rgba(255,255,255,0.3)',
                    color: hasVisualSupport ? 'white' : 'black',
                    padding: '8px 12px', 
                    borderRadius: '6px',
                    cursor: 'pointer'
                  }}
                  title="Read overview aloud"
                >
                  🔊 Speak
                </button>
              )}
            </div>
          </div>

          {/* Progress Bar */}
          <div style={{ marginBottom: '24px' }}>
            <h4>📊 Your Progress</h4>
            <div style={{ 
              display: 'flex', 
              gap: '8px', 
              marginBottom: '12px',
              padding: hasVisualSupport ? '12px' : '8px',
              background: hasVisualSupport ? '#f0f8ff' : 'transparent',
              borderRadius: hasVisualSupport ? '8px' : '0',
              border: hasVisualSupport ? '2px dashed #007bff' : 'none'
            }}>
              {result.learningJourney.phases.map((phase, idx) => (
                <div key={idx} style={{ flex: 1, textAlign: 'center' }}>
                  <div style={{
                    width: '100%',
                    height: hasVisualSupport ? '12px' : '8px',
                    background: getPhaseColor(idx),
                    borderRadius: '6px',
                    marginBottom: '4px',
                    transition: 'all 0.3s ease',
                    boxShadow: hasVisualSupport ? '0 2px 4px rgba(0,0,0,0.1)' : 'none'
                  }} />
                  <div style={{ fontSize: '12px', fontWeight: idx === activePhase ? 'bold' : 'normal' }}>
                    {getPhaseIcon(phase.phase)} {phase.phase}
                  </div>
                </div>
              ))}
            </div>
            <div style={{ textAlign: 'center', fontSize: '14px', color: '#666' }}>
              {completedPhases.length} of {result.learningJourney.phases.length} phases completed
            </div>
          </div>

          {/* Prerequisites (if not completed any phases yet) */}
          {completedPhases.length === 0 && result.learningJourney.prerequisites.length > 0 && (
            <div style={{ 
              background: '#fff3cd', 
              border: '1px solid #ffeaa7', 
              padding: '16px', 
              borderRadius: '8px', 
              marginBottom: '24px' 
            }}>
              <h4 style={{ margin: '0 0 12px 0' }}>📋 Prerequisites</h4>
              <ul style={{ margin: 0 }}>
                {result.learningJourney.prerequisites.map((p, i) => (
                  <li key={i} style={{ marginBottom: '4px' }}>{p}</li>
                ))}
              </ul>
            </div>
          )}

          {/* Active Phase */}
          {result.learningJourney.phases[activePhase] && (
            <div style={{ 
              background: hasVisualSupport ? 'linear-gradient(145deg, #f0f8ff, #e6f3ff)' : 'white',
              border: hasVisualSupport ? '3px solid #007bff' : '2px solid #007bff',
              borderRadius: '12px',
              padding: '24px',
              marginBottom: '24px',
              boxShadow: hasVisualSupport ? '0 8px 16px rgba(0,123,255,0.15)' : '0 4px 8px rgba(0,0,0,0.1)'
            }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '16px' }}>
                <h3 style={{ 
                  margin: 0, 
                  fontSize: hasVisualSupport ? '1.8em' : '1.5em',
                  color: '#007bff'
                }}>
                  {getPhaseIcon(result.learningJourney.phases[activePhase].phase)} 
                  {result.learningJourney.phases[activePhase].phase} 
                  ({result.learningJourney.phases[activePhase].difficultyRange})
                </h3>
                {hasHearingSupport && (
                  <button 
                    onClick={() => speakText(`${result.learningJourney.phases[activePhase].phase} phase. ${result.learningJourney.phases[activePhase].learningObjectives.join('. ')}`)}
                    style={{ 
                      background: '#007bff',
                      color: 'white',
                      border: 'none',
                      padding: '8px 12px',
                      borderRadius: '6px',
                      cursor: 'pointer'
                    }}
                    title="Read phase aloud"
                  >
                    🔊 Speak
                  </button>
                )}
              </div>
              
              <p style={{ 
                fontSize: hasVisualSupport ? '1.1em' : '1em',
                color: '#28a745',
                fontWeight: 'bold',
                marginBottom: '16px'
              }}>
                ⏱️ Estimated Duration: {result.learningJourney.phases[activePhase].estimatedDuration}
              </p>

              {/* Learning Objectives */}
              <div style={{ marginBottom: '20px' }}>
                <h4 style={{ color: '#007bff', marginBottom: '12px' }}>🎯 Learning Objectives</h4>
                <div style={{ display: 'grid', gap: '8px' }}>
                  {result.learningJourney.phases[activePhase].learningObjectives.map((obj, i) => (
                    <div key={i} style={{ 
                      background: hasVisualSupport ? '#e8f4f8' : '#f8f9fa',
                      padding: '12px',
                      borderRadius: '6px',
                      borderLeft: hasVisualSupport ? '4px solid #17a2b8' : '3px solid #007bff'
                    }}>
                      ✅ {obj}
                    </div>
                  ))}
                </div>
              </div>

              {/* Content Types */}
              <div style={{ marginBottom: '20px' }}>
                <h4 style={{ color: '#007bff', marginBottom: '12px' }}>📚 Content Types</h4>
                <div style={{ 
                  display: 'flex', 
                  flexWrap: 'wrap', 
                  gap: '8px' 
                }}>
                  {result.learningJourney.phases[activePhase].contentTypes.map((type, i) => (
                    <span key={i} style={{ 
                      background: hasVisualSupport ? 'linear-gradient(45deg, #28a745, #20c997)' : '#28a745',
                      color: 'white',
                      padding: '6px 12px',
                      borderRadius: '20px',
                      fontSize: '14px',
                      fontWeight: 'bold',
                      boxShadow: hasVisualSupport ? '0 2px 4px rgba(40,167,69,0.3)' : 'none'
                    }}>
                      {type}
                    </span>
                  ))}
                </div>
              </div>

              {/* Assessment Methods */}
              <div style={{ marginBottom: '20px' }}>
                <h4 style={{ color: '#007bff', marginBottom: '12px' }}>📝 Assessment Methods</h4>
                <div style={{ 
                  display: 'flex', 
                  flexWrap: 'wrap', 
                  gap: '8px' 
                }}>
                  {result.learningJourney.phases[activePhase].assessmentMethods.map((method, i) => (
                    <span key={i} style={{ 
                      background: hasVisualSupport ? 'linear-gradient(45deg, #fd7e14, #e63946)' : '#fd7e14',
                      color: 'white',
                      padding: '6px 12px',
                      borderRadius: '20px',
                      fontSize: '14px',
                      fontWeight: 'bold',
                      boxShadow: hasVisualSupport ? '0 2px 4px rgba(253,126,20,0.3)' : 'none'
                    }}>
                      {method}
                    </span>
                  ))}
                </div>
              </div>

              {/* Accessibility Features */}
              {result.learningJourney.phases[activePhase].accessibilityFeatures.length > 0 && (
                <div style={{ marginBottom: '20px' }}>
                  <h4 style={{ color: '#007bff', marginBottom: '12px' }}>♿ Accessibility Features</h4>
                  <div style={{ 
                    display: 'flex', 
                    flexWrap: 'wrap', 
                    gap: '6px' 
                  }}>
                    {result.learningJourney.phases[activePhase].accessibilityFeatures.map((feature, i) => (
                      <span key={i} style={{ 
                        background: hasVisualSupport ? 'linear-gradient(45deg, #6f42c1, #e83e8c)' : '#6f42c1',
                        color: 'white',
                        padding: '4px 8px',
                        borderRadius: '12px',
                        fontSize: '12px',
                        fontWeight: 'bold'
                      }}>
                        {feature}
                      </span>
                    ))}
                  </div>
                </div>
              )}

              {/* Action Buttons */}
              <div style={{ 
                display: 'flex', 
                gap: '12px', 
                marginTop: '24px',
                flexWrap: 'wrap'
              }}>
                <button
                  onClick={() => markPhaseCompleted(activePhase)}
                  disabled={completedPhases.includes(activePhase)}
                  style={{
                    background: completedPhases.includes(activePhase) ? '#28a745' : hasVisualSupport ? 'linear-gradient(45deg, #007bff, #0056b3)' : '#007bff',
                    color: 'white',
                    border: 'none',
                    padding: hasVisualSupport ? '12px 24px' : '10px 20px',
                    borderRadius: '8px',
                    fontSize: hasVisualSupport ? '16px' : '14px',
                    fontWeight: 'bold',
                    cursor: completedPhases.includes(activePhase) ? 'default' : 'pointer',
                    boxShadow: hasVisualSupport ? '0 4px 8px rgba(0,123,255,0.3)' : 'none',
                    transition: 'all 0.3s ease'
                  }}
                >
                  {completedPhases.includes(activePhase) ? '✅ Completed' : '✅ Mark as Completed'}
                </button>

                {activePhase > 0 && (
                  <button
                    onClick={() => setActivePhase(activePhase - 1)}
                    style={{
                      background: hasVisualSupport ? 'linear-gradient(45deg, #6c757d, #495057)' : '#6c757d',
                      color: 'white',
                      border: 'none',
                      padding: hasVisualSupport ? '12px 24px' : '10px 20px',
                      borderRadius: '8px',
                      fontSize: hasVisualSupport ? '16px' : '14px',
                      fontWeight: 'bold',
                      cursor: 'pointer',
                      boxShadow: hasVisualSupport ? '0 4px 8px rgba(108,117,125,0.3)' : 'none'
                    }}
                  >
                    ⬅️ Previous Phase
                  </button>
                )}

                {activePhase < result.learningJourney.phases.length - 1 && (
                  <button
                    onClick={() => setActivePhase(activePhase + 1)}
                    style={{
                      background: hasVisualSupport ? 'linear-gradient(45deg, #17a2b8, #138496)' : '#17a2b8',
                      color: 'white',
                      border: 'none',
                      padding: hasVisualSupport ? '12px 24px' : '10px 20px',
                      borderRadius: '8px',
                      fontSize: hasVisualSupport ? '16px' : '14px',
                      fontWeight: 'bold',
                      cursor: 'pointer',
                      boxShadow: hasVisualSupport ? '0 4px 8px rgba(23,162,184,0.3)' : 'none'
                    }}
                  >
                    Next Phase ➡️
                  </button>
                )}
              </div>
            </div>
          )}

          {/* Phase Navigation */}
          <div style={{ marginBottom: '24px' }}>
            <h4>🧭 Navigate Phases</h4>
            <div style={{ display: 'flex', gap: '8px', flexWrap: 'wrap' }}>
              {result.learningJourney.phases.map((phase, idx) => (
                <button
                  key={idx}
                  onClick={() => setActivePhase(idx)}
                  style={{
                    background: idx === activePhase ? '#007bff' : completedPhases.includes(idx) ? '#28a745' : '#e9ecef',
                    color: idx === activePhase || completedPhases.includes(idx) ? 'white' : '#495057',
                    border: hasVisualSupport ? '2px solid' : '1px solid',
                    borderColor: idx === activePhase ? '#007bff' : completedPhases.includes(idx) ? '#28a745' : '#dee2e6',
                    padding: '8px 16px',
                    borderRadius: '20px',
                    cursor: 'pointer',
                    fontSize: '14px',
                    fontWeight: 'bold',
                    transition: 'all 0.3s ease'
                  }}
                >
                  {getPhaseIcon(phase.phase)} {phase.phase}
                </button>
              ))}
            </div>
          </div>

          {/* Sources Section */}
          <div style={{ marginBottom: '24px' }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '16px' }}>
              <h4 style={{ margin: 0 }}>📖 Learning Resources</h4>
              <button
                onClick={() => setShowSources(!showSources)}
                style={{
                  background: showSources ? '#28a745' : '#007bff',
                  color: 'white',
                  border: 'none',
                  padding: '8px 16px',
                  borderRadius: '6px',
                  cursor: 'pointer',
                  fontSize: '14px',
                  fontWeight: 'bold'
                }}
              >
                {showSources ? '🔼 Hide Resources' : '🔽 Show Resources'} ({result.sources.length})
              </button>
            </div>
            
            {showSources && (
              <div style={{ 
                display: 'grid', 
                gap: '12px',
                gridTemplateColumns: 'repeat(auto-fit, minmax(300px, 1fr))'
              }}>
                {result.sources.map((source, i) => (
                  <div key={i} style={{ 
                    background: hasVisualSupport ? 'linear-gradient(135deg, #fff, #f8f9fa)' : 'white',
                    border: hasVisualSupport ? '2px solid #dee2e6' : '1px solid #dee2e6',
                    borderRadius: '12px',
                    padding: '16px',
                    boxShadow: hasVisualSupport ? '0 4px 8px rgba(0,0,0,0.1)' : '0 2px 4px rgba(0,0,0,0.05)',
                    transition: 'transform 0.2s ease'
                  }}>
                    <h5 style={{ margin: '0 0 8px 0', color: '#007bff' }}>
                      📚 {source.title}
                    </h5>
                    <p style={{ margin: '0 0 12px 0', fontSize: '14px', color: '#666' }}>
                      {source.description}
                    </p>
                    <div style={{ display: 'flex', gap: '8px', alignItems: 'center' }}>
                      <a 
                        href={source.url} 
                        target="_blank" 
                        rel="noreferrer"
                        style={{
                          background: hasVisualSupport ? 'linear-gradient(45deg, #007bff, #0056b3)' : '#007bff',
                          color: 'white',
                          textDecoration: 'none',
                          padding: hasVisualSupport ? '10px 16px' : '8px 12px',
                          borderRadius: '6px',
                          fontSize: '14px',
                          fontWeight: 'bold',
                          display: 'inline-block',
                          boxShadow: hasVisualSupport ? '0 2px 4px rgba(0,123,255,0.3)' : 'none'
                        }}
                      >
                        🔗 Start Learning
                      </a>
                      {hasHearingSupport && (
                        <button 
                          onClick={() => speakText(`${source.title}. ${source.description}`)}
                          style={{ 
                            background: '#17a2b8',
                            color: 'white',
                            border: 'none',
                            padding: '8px 12px',
                            borderRadius: '6px',
                            cursor: 'pointer',
                            fontSize: '12px'
                          }}
                          title="Read resource aloud"
                        >
                          🔊
                        </button>
                      )}
                      <span style={{ 
                        background: '#e9ecef',
                        color: '#495057',
                        padding: '4px 8px',
                        borderRadius: '12px',
                        fontSize: '12px',
                        fontWeight: 'bold'
                      }}>
                        {source.source}
                      </span>
                    </div>
                  </div>
                ))}
              </div>
            )}
          </div>

          {/* Completion and Next Steps */}
          {completedPhases.length === result.learningJourney.phases.length && (
            <div style={{ 
              background: 'linear-gradient(135deg, #28a745, #20c997)',
              color: 'white',
              padding: '24px',
              borderRadius: '12px',
              textAlign: 'center',
              marginBottom: '24px'
            }}>
              <h3 style={{ margin: '0 0 16px 0' }}>🎉 Congratulations!</h3>
              <p style={{ margin: '0 0 16px 0', fontSize: '18px' }}>
                You've completed your learning journey for {result.learningJourney.topic}!
              </p>
              {result.learningJourney.nextSteps.length > 0 && (
                <div>
                  <h4 style={{ margin: '0 0 12px 0' }}>🚀 Next Steps</h4>
                  <ul style={{ textAlign: 'left', maxWidth: '600px', margin: '0 auto' }}>
                    {result.learningJourney.nextSteps.map((step, i) => (
                      <li key={i} style={{ marginBottom: '8px' }}>{step}</li>
                    ))}
                  </ul>
                </div>
              )}
            </div>
          )}
        </div>
      )}
    </div>
  );
};

export default LearningJourneyPage;