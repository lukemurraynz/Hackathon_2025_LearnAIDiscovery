import React from 'react';

interface LearningJourneyPageProps {
  onClippyContextChange: (context: 'search' | 'accessibility' | 'journey' | 'general') => void;
}

const LearningJourneyPage: React.FC<LearningJourneyPageProps> = ({ onClippyContextChange }) => {
  React.useEffect(() => {
    onClippyContextChange('journey');
  }, [onClippyContextChange]);

  return (
    <div style={{ padding: '24px', maxWidth: '1200px', margin: '0 auto' }}>
      <h2>🗺️ Learning Journey</h2>
      <p>Create personalized learning paths based on your preferences and accessibility needs.</p>
    </div>
  );
};

export default LearningJourneyPage;