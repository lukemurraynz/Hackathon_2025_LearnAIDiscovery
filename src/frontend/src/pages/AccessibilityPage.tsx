import React from 'react';

interface AccessibilityPageProps {
  onClippyContextChange: (context: 'search' | 'accessibility' | 'journey' | 'general') => void;
}

const AccessibilityPage: React.FC<AccessibilityPageProps> = ({ onClippyContextChange }) => {
  React.useEffect(() => {
    onClippyContextChange('accessibility');
  }, [onClippyContextChange]);

  return (
    <div style={{ padding: '24px', maxWidth: '1200px', margin: '0 auto' }}>
      <h2>♿ Accessibility Check</h2>
      <p>Check content accessibility compliance with WCAG 2.1 AA standards.</p>
    </div>
  );
};

export default AccessibilityPage;