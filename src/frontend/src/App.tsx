import React, { useState, useEffect } from 'react';
import { BrowserRouter as Router, Routes, Route } from 'react-router-dom';
import { FluentProvider, webLightTheme, webDarkTheme } from '@fluentui/react-components';
import { QueryClient, QueryClientProvider } from 'react-query';
import { I18nextProvider } from 'react-i18next';
import i18n from './i18n/config';
import LearnMascot from './components/LearnMascot';
import Header from './components/Header';
import SearchPage from './pages/SearchPage';
import LearningJourneyPage from './pages/LearningJourneyPage';
import './App.css';

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      retry: 2,
      staleTime: 5 * 60 * 1000, // 5 minutes
    },
  },
});

const App: React.FC = () => {
  const [isDarkMode, setIsDarkMode] = useState(false);
  const [showMascot, setShowMascot] = useState(true);
  const [currentPage, setCurrentPage] = useState('search');
  const [mascotContext, setMascotContext] = useState<'search' | 'accessibility' | 'journey' | 'general'>('general');
  const [hasVisualSupport, setHasVisualSupport] = useState(false);

  // Check user's theme preference
  useEffect(() => {
    const prefersDark = window.matchMedia('(prefers-color-scheme: dark)').matches;
    setIsDarkMode(prefersDark);

    // Listen for theme changes
    const mediaQuery = window.matchMedia('(prefers-color-scheme: dark)');
    const handleChange = (e: MediaQueryListEvent) => setIsDarkMode(e.matches);
    mediaQuery.addEventListener('change', handleChange);

    return () => mediaQuery.removeEventListener('change', handleChange);
  }, []);

  // Update Learn Mascot context based on current page
  useEffect(() => {
    switch (currentPage) {
      case 'search':
        setMascotContext('search');
        break;
      case 'accessibility':
        setMascotContext('accessibility');
        break;
      case 'journey':
        setMascotContext('journey');
        break;
      default:
        setMascotContext('general');
    }
  }, [currentPage]);

  const handlePageChange = (page: string) => {
    setCurrentPage(page);
  };

  return (
    <FluentProvider theme={isDarkMode ? webDarkTheme : webLightTheme}>
      <QueryClientProvider client={queryClient}>
        <I18nextProvider i18n={i18n}>
          <Router>
            <div className="App" id="main-content">
              <Header 
                onPageChange={handlePageChange}
                currentPage={currentPage}
                isDarkMode={isDarkMode}
                onThemeToggle={() => setIsDarkMode(!isDarkMode)}
              />
              
              <main role="main" aria-label="Main content">
                <Routes>
                  <Route 
                    path="/" 
                    element={
                      <SearchPage 
                        onMascotContextChange={setMascotContext}
                        onVisualSupportChange={setHasVisualSupport}
                      />
                    } 
                  />
                  <Route 
                    path="/search" 
                    element={
                      <SearchPage 
                        onMascotContextChange={setMascotContext}
                        onVisualSupportChange={setHasVisualSupport}
                      />
                    } 
                  />
                  <Route 
                    path="/journey" 
                    element={
                      <LearningJourneyPage 
                        onMascotContextChange={setMascotContext}
                        onVisualSupportChange={setHasVisualSupport}
                      />
                    } 
                  />
                </Routes>
              </main>

              {/* Microsoft Learn Mascot Assistant - Hidden when Visual Support is enabled */}
              <LearnMascot
                visible={showMascot && !hasVisualSupport}
                onClose={() => setShowMascot(false)}
                position="bottom-right"
                size="medium"
                helpContext={mascotContext}
              />

              {/* Show Learn Mascot toggle button when hidden and Visual Support is not enabled */}
              {!showMascot && !hasVisualSupport && (
                <button
                  className="show-mascot-btn"
                  onClick={() => setShowMascot(true)}
                  style={{
                    position: 'fixed',
                    bottom: '20px',
                    right: '20px',
                    background: 'linear-gradient(135deg, #0078d4 0%, #106ebe 100%)',
                    color: 'white',
                    border: 'none',
                    borderRadius: '50%',
                    width: '60px',
                    height: '60px',
                    fontSize: '24px',
                    cursor: 'pointer',
                    boxShadow: '0 4px 12px rgba(0, 120, 212, 0.3)',
                    zIndex: 999
                  }}
                  aria-label="Show Microsoft Learn Mascot assistant"
                  title="Show Microsoft Learn Mascot assistant"
                >
                  🤖
                </button>
              )}
            </div>
          </Router>
        </I18nextProvider>
      </QueryClientProvider>
    </FluentProvider>
  );
};

export default App;