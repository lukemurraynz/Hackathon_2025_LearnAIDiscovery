import React, { useState, useEffect } from 'react';
import { BrowserRouter as Router, Routes, Route } from 'react-router-dom';
import { FluentProvider, webLightTheme, webDarkTheme } from '@fluentui/react-components';
import { QueryClient, QueryClientProvider } from 'react-query';
import { I18nextProvider } from 'react-i18next';
import i18n from './i18n/config';
import AgenticLearnMascot from './components/AgenticLearnMascot';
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
  
  // Enhanced state for agentic behavior tracking
  const [pageStartTime, setPageStartTime] = useState(Date.now());
  const [userBehaviorData, setUserBehaviorData] = useState({
    timeOnPage: 0,
    searchQueries: [] as string[],
    strugglingIndicators: [] as string[],
    preferredLearningStyle: 'mixed'
  });
  const [userAccessibilityProfile, setUserAccessibilityProfile] = useState('');
  const [currentContent, setCurrentContent] = useState('');

  // Track user behavior for agentic assistance
  useEffect(() => {
    const interval = setInterval(() => {
      const timeOnPage = Math.floor((Date.now() - pageStartTime) / 1000);
      setUserBehaviorData(prev => ({
        ...prev,
        timeOnPage
      }));
    }, 10000); // Update every 10 seconds

    return () => clearInterval(interval);
  }, [pageStartTime]);

  // Detect struggling indicators
  useEffect(() => {
    const handleUserActivity = () => {
      // Simple indicators of potential struggle
      const currentTime = Date.now();
      const timeOnPage = (currentTime - pageStartTime) / 1000;
      
      if (timeOnPage > 180) { // More than 3 minutes on page
        setUserBehaviorData(prev => ({
          ...prev,
          strugglingIndicators: [...new Set([...prev.strugglingIndicators, 'extended-time-on-page'])]
        }));
      }
    };

    const handleVisibilityChange = () => {
      if (document.visibilityState === 'visible') {
        handleUserActivity();
      }
    };

    document.addEventListener('visibilitychange', handleVisibilityChange);
    window.addEventListener('beforeunload', handleUserActivity);

    return () => {
      document.removeEventListener('visibilitychange', handleVisibilityChange);
      window.removeEventListener('beforeunload', handleUserActivity);
    };
  }, [pageStartTime]);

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
    setPageStartTime(Date.now()); // Reset timer for new page
    setUserBehaviorData(prev => ({
      ...prev,
      timeOnPage: 0,
      strugglingIndicators: [] // Reset indicators for new page
    }));
  };

  // Function to track search queries for agentic behavior
  const handleSearchQuery = (query: string) => {
    setUserBehaviorData(prev => ({
      ...prev,
      searchQueries: [...prev.searchQueries.slice(-4), query] // Keep last 5 queries
    }));
  };

  // Function to detect accessibility needs
  const detectAccessibilityNeeds = () => {
    const needsIndicators = [];
    
    // Simple detection based on user interactions
    if (isDarkMode) needsIndicators.push('visual');
    if (window.navigator.userAgent.includes('SR') || window.speechSynthesis) {
      needsIndicators.push('hearing');
    }
    
    return needsIndicators.join(',');
  };

  useEffect(() => {
    setUserAccessibilityProfile(detectAccessibilityNeeds());
  }, [isDarkMode]);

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
                        onSearchQuery={handleSearchQuery}
                        onContentChange={setCurrentContent}
                      />
                    } 
                  />
                  <Route 
                    path="/search" 
                    element={
                      <SearchPage 
                        onMascotContextChange={setMascotContext}
                        onSearchQuery={handleSearchQuery}
                        onContentChange={setCurrentContent}
                      />
                    } 
                  />
                  <Route 
                    path="/journey" 
                    element={
                      <LearningJourneyPage 
                        onMascotContextChange={setMascotContext}
                        onContentChange={setCurrentContent}
                      />
                    } 
                  />
                </Routes>
              </main>

              {/* Enhanced AI-Powered Microsoft Learn Mascot Assistant */}
              <AgenticLearnMascot
                visible={showMascot}
                onClose={() => setShowMascot(false)}
                position="bottom-right"
                size="medium"
                helpContext={mascotContext}
                userAccessibilityProfile={userAccessibilityProfile}
                currentContent={currentContent}
                userBehaviorData={userBehaviorData}
              />

              {/* Show Enhanced Agentic Mascot toggle button when hidden */}
              {!showMascot && (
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
                  aria-label="Show AI-powered Microsoft Learn Mascot assistant"
                  title="Show AI-powered Microsoft Learn Mascot assistant"
                >
                  🤖
                  <div style={{
                    position: 'absolute',
                    top: '-5px',
                    right: '-5px',
                    width: '16px',
                    height: '16px',
                    background: '#00c896',
                    borderRadius: '50%',
                    display: 'flex',
                    alignItems: 'center',
                    justifyContent: 'center',
                    fontSize: '8px',
                    color: 'white',
                    border: '2px solid white'
                  }}>
                    AI
                  </div>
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