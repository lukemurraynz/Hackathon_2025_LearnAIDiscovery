import React, { useState, useEffect, useCallback } from 'react';
import { motion, AnimatePresence } from 'framer-motion';

interface AgenticLearnMascotProps {
  visible?: boolean;
  onClose?: () => void;
  position?: 'bottom-right' | 'bottom-left' | 'top-right' | 'top-left';
  size?: 'small' | 'medium' | 'large';
  helpContext?: 'search' | 'accessibility' | 'journey' | 'general';
  userAccessibilityProfile?: string;
  currentContent?: string;
  userBehaviorData?: {
    timeOnPage: number;
    searchQueries: string[];
    strugglingIndicators: string[];
    preferredLearningStyle?: string;
  };
}

interface AgenticResponse {
  primaryMessage: string;
  actionButtons?: Array<{
    label: string;
    action: string;
    icon?: string;
  }>;
  additionalInsights?: string[];
  urgencyLevel?: 'low' | 'medium' | 'high';
  recommendations?: string[];
}

const AgenticLearnMascot: React.FC<AgenticLearnMascotProps> = ({
  visible = true,
  onClose,
  position = 'bottom-right',
  size = 'medium',
  helpContext = 'general',
  userAccessibilityProfile = '',
  currentContent = '',
  userBehaviorData
}) => {
  const [isAnimating, setIsAnimating] = useState(false);
  const [currentResponse, setCurrentResponse] = useState<AgenticResponse>({
    primaryMessage: "Hi there! I'm your AI-powered learning assistant. I can help with accessibility, cultural adaptation, and personalized learning!"
  });
  const [isThinking, setIsThinking] = useState(false);
  const [chatHistory, setChatHistory] = useState<Array<{id: string, message: string, timestamp: Date, type: 'user' | 'assistant'}>>([]);
  const [showChat, setShowChat] = useState(false);
  const [userInput, setUserInput] = useState('');
  const [proactiveMode, setProactiveMode] = useState(true);

  // Agentic behavior: Analyze user behavior and provide proactive assistance
  const analyzeUserBehavior = useCallback(async () => {
    if (!userBehaviorData || !proactiveMode) return;

    const { timeOnPage, searchQueries, strugglingIndicators } = userBehaviorData;
    
    // Detect if user needs help
    if (timeOnPage > 300 && strugglingIndicators.length > 0) { // 5+ minutes with struggle indicators
      setIsThinking(true);
      
      try {
        const response = await fetch('/api/contentdiscovery/agentic-learning/contextual-hint', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({
            currentContext: `User has been on page for ${timeOnPage} seconds. Recent searches: ${searchQueries.join(', ')}. Struggling with: ${strugglingIndicators.join(', ')}`,
            learningStyle: userBehaviorData.preferredLearningStyle || 'mixed',
            comfortLevel: 'moderate',
            timeSpent: Math.floor(timeOnPage / 60),
            accessibilityNeeds: userAccessibilityProfile
          })
        });

        const data = await response.json();
        if (data.success && data.result) {
          const agenticResponse = JSON.parse(data.result);
          setCurrentResponse({
            primaryMessage: agenticResponse.primaryHint || "I noticed you might need some help. Let me assist you!",
            actionButtons: [
              { label: "Get Accessibility Help", action: "accessibility", icon: "♿" },
              { label: "Simplify Content", action: "simplify", icon: "🧠" },
              { label: "Cultural Adaptation", action: "culture", icon: "🌍" }
            ],
            additionalInsights: agenticResponse.alternativeApproaches || [],
            urgencyLevel: 'medium',
            recommendations: agenticResponse.nextSteps || []
          });
        }
      } catch (error) {
        console.error('Failed to get agentic response:', error);
      } finally {
        setIsThinking(false);
      }
    }
  }, [userBehaviorData, userAccessibilityProfile, proactiveMode]);

  // Analyze user accessibility needs
  const performAccessibilityAnalysis = useCallback(async () => {
    if (!currentContent || !userAccessibilityProfile) return;

    setIsThinking(true);
    try {
      const response = await fetch('/api/contentdiscovery/accessibility-coach/assess-content', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          content: currentContent,
          accessibilityProfile: userAccessibilityProfile,
          wcagLevel: 'AA'
        })
      });

      const data = await response.json();
      if (data.success && data.result) {
        const accessibilityData = data.result;
        setCurrentResponse({
          primaryMessage: `I analyzed the content for accessibility. Overall score: ${accessibilityData.accessibilityScore}/100. ${accessibilityData.wcagCompliance?.compliance || 'Assessment complete'}`,
          actionButtons: [
            { label: "View Recommendations", action: "show-recommendations", icon: "💡" },
            { label: "Quick Fixes", action: "quick-fixes", icon: "⚡" },
            { label: "Alternative Formats", action: "alt-formats", icon: "🔄" }
          ],
          additionalInsights: accessibilityData.recommendations?.slice(0, 3) || [],
          urgencyLevel: accessibilityData.accessibilityScore < 70 ? 'high' : 'low',
          recommendations: accessibilityData.quickFixes || []
        });
      }
    } catch (error) {
      console.error('Failed to perform accessibility analysis:', error);
    } finally {
      setIsThinking(false);
    }
  }, [currentContent, userAccessibilityProfile]);

  // Handle user input for chat
  const handleUserMessage = useCallback(async (message: string) => {
    const messageId = Date.now().toString();
    setChatHistory(prev => [...prev, {
      id: messageId,
      message,
      timestamp: new Date(),
      type: 'user'
    }]);

    setIsThinking(true);
    
    try {
      // Use cultural intelligence for responses
      const response = await fetch('/api/contentdiscovery/cultural-intelligence/adapt-context', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          content: message,
          targetCulture: 'Global',
          userCulture: 'Mixed',
          learningContext: helpContext
        })
      });

      const data = await response.json();
      let assistantMessage = "I understand you need help. Let me assist you with that!";
      
      if (data.success && data.result) {
        const culturalData = data.result;
        assistantMessage = `Based on your question about "${message}", here are some culturally adapted suggestions: ${culturalData.adaptedExamples?.[0] || 'I can help you find relevant content.'}`;
      }

      setChatHistory(prev => [...prev, {
        id: (Date.now() + 1).toString(),
        message: assistantMessage,
        timestamp: new Date(),
        type: 'assistant'
      }]);

      setCurrentResponse({
        primaryMessage: assistantMessage,
        actionButtons: [
          { label: "Learn More", action: "learn-more", icon: "📚" },
          { label: "Get Examples", action: "examples", icon: "💡" },
          { label: "Accessibility Check", action: "accessibility", icon: "♿" }
        ]
      });

    } catch (error) {
      console.error('Failed to process user message:', error);
      setChatHistory(prev => [...prev, {
        id: (Date.now() + 1).toString(),
        message: "I'm having trouble connecting to my AI services right now, but I'm still here to help guide you through the interface!",
        timestamp: new Date(),
        type: 'assistant'
      }]);
    } finally {
      setIsThinking(false);
    }
  }, [helpContext]);

  // Handle action button clicks
  const handleActionClick = useCallback(async (action: string) => {
    setIsAnimating(true);
    setTimeout(() => setIsAnimating(false), 1000);

    switch (action) {
      case 'accessibility':
        await performAccessibilityAnalysis();
        break;
      case 'simplify':
        if (currentContent) {
          setIsThinking(true);
          try {
            const response = await fetch('/api/contentdiscovery/accessibility-coach/optimize-cognitive-load', {
              method: 'POST',
              headers: { 'Content-Type': 'application/json' },
              body: JSON.stringify({
                content: currentContent,
                cognitiveProfile: userAccessibilityProfile,
                complexityTolerance: 3
              })
            });
            const data = await response.json();
            if (data.success) {
              setCurrentResponse({
                primaryMessage: "I've analyzed the content complexity and can help simplify it for better understanding!",
                actionButtons: [
                  { label: "Show Simplified", action: "show-simplified", icon: "📝" },
                  { label: "Break Into Chunks", action: "chunk-content", icon: "📊" },
                  { label: "Add Visual Aids", action: "visual-aids", icon: "🎨" }
                ],
                additionalInsights: ["Content complexity reduced", "Reading time optimized", "Cognitive load minimized"]
              });
            }
          } catch (error) {
            console.error('Failed to simplify content:', error);
          } finally {
            setIsThinking(false);
          }
        }
        break;
      case 'culture':
        setCurrentResponse({
          primaryMessage: "I can adapt this content for different cultural contexts and learning styles!",
          actionButtons: [
            { label: "Japanese Style", action: "culture-jp", icon: "🇯🇵" },
            { label: "European Style", action: "culture-eu", icon: "🇪🇺" },
            { label: "Global Approach", action: "culture-global", icon: "🌎" }
          ],
          additionalInsights: ["Cultural adaptation available", "Learning style optimization", "Regional examples included"]
        });
        break;
      case 'chat':
        setShowChat(!showChat);
        break;
      default:
        setCurrentResponse({
          primaryMessage: `Processing ${action}... I'm working on that for you!`,
          actionButtons: [
            { label: "Get More Help", action: "chat", icon: "💬" },
            { label: "Accessibility Tools", action: "accessibility", icon: "♿" }
          ]
        });
    }
  }, [currentContent, userAccessibilityProfile, performAccessibilityAnalysis, showChat]);

  // Proactive monitoring
  useEffect(() => {
    const interval = setInterval(analyzeUserBehavior, 30000); // Check every 30 seconds
    return () => clearInterval(interval);
  }, [analyzeUserBehavior]);

  // Update contextual response based on help context
  useEffect(() => {
    const contextualResponses = {
      search: {
        primaryMessage: "I'm here to help you find accessible and culturally appropriate learning content!",
        actionButtons: [
          { label: "Accessibility Check", action: "accessibility", icon: "♿" },
          { label: "Cultural Adaptation", action: "culture", icon: "🌍" },
          { label: "Chat with Me", action: "chat", icon: "💬" }
        ]
      },
      accessibility: {
        primaryMessage: "I'm analyzing this content for WCAG 2.1 AA compliance and accessibility features!",
        actionButtons: [
          { label: "Run Assessment", action: "accessibility", icon: "🔍" },
          { label: "Get Tools", action: "tools", icon: "🛠️" },
          { label: "Simplify Content", action: "simplify", icon: "🧠" }
        ]
      },
      journey: {
        primaryMessage: "I can help create a personalized learning journey adapted to your needs and culture!",
        actionButtons: [
          { label: "Accessibility Path", action: "accessibility", icon: "♿" },
          { label: "Cultural Style", action: "culture", icon: "🌍" },
          { label: "Personalize", action: "personalize", icon: "👤" }
        ]
      },
      general: {
        primaryMessage: "I'm your AI-powered learning assistant with accessibility and cultural intelligence!",
        actionButtons: [
          { label: "Accessibility Help", action: "accessibility", icon: "♿" },
          { label: "Cultural Adaptation", action: "culture", icon: "🌍" },
          { label: "Chat with Me", action: "chat", icon: "💬" }
        ]
      }
    };

    if (!isThinking) {
      setCurrentResponse(contextualResponses[helpContext] || contextualResponses.general);
    }
  }, [helpContext, isThinking]);

  // Size and position configurations (same as original)
  const sizeConfig = {
    small: { width: '60px', height: '60px', fontSize: '11px', maxWidth: '200px' },
    medium: { width: '80px', height: '80px', fontSize: '12px', maxWidth: '320px' },
    large: { width: '100px', height: '100px', fontSize: '14px', maxWidth: '400px' }
  };

  const positionConfig = {
    'bottom-right': { bottom: '20px', right: '20px' },
    'bottom-left': { bottom: '20px', left: '20px' },
    'top-right': { top: '20px', right: '20px' },
    'top-left': { top: '20px', left: '20px' }
  };

  const handleMascotClick = () => {
    setIsAnimating(true);
    setTimeout(() => setIsAnimating(false), 1000);
    // Trigger proactive analysis
    analyzeUserBehavior();
  };

  if (!visible) return null;

  return (
    <AnimatePresence>
      <motion.div
        className="agentic-learn-mascot-container"
        style={{
          position: 'fixed',
          ...positionConfig[position],
          zIndex: 1000,
          display: 'flex',
          flexDirection: 'column',
          alignItems: position.includes('right') ? 'flex-end' : 'flex-start',
          gap: '12px',
          pointerEvents: 'auto'
        }}
        initial={{ opacity: 0, scale: 0.8 }}
        animate={{ opacity: 1, scale: 1 }}
        exit={{ opacity: 0, scale: 0.8 }}
      >
        {/* Chat Interface */}
        {showChat && (
          <motion.div
            className="agentic-chat-interface"
            style={{
              background: 'rgba(255, 255, 255, 0.95)',
              backdropFilter: 'blur(10px)',
              border: '1px solid #e1e1e1',
              borderRadius: '16px',
              padding: '16px',
              width: '320px',
              maxHeight: '400px',
              boxShadow: '0 8px 32px rgba(0, 0, 0, 0.1)',
              marginBottom: '8px'
            }}
            initial={{ opacity: 0, y: 20 }}
            animate={{ opacity: 1, y: 0 }}
          >
            <div style={{ maxHeight: '250px', overflowY: 'auto', marginBottom: '12px' }}>
              {chatHistory.map((chat) => (
                <div key={chat.id} style={{
                  marginBottom: '8px',
                  padding: '8px 12px',
                  borderRadius: '12px',
                  background: chat.type === 'user' ? '#0078d4' : '#f3f2f1',
                  color: chat.type === 'user' ? 'white' : '#323130',
                  alignSelf: chat.type === 'user' ? 'flex-end' : 'flex-start',
                  fontSize: '13px'
                }}>
                  {chat.message}
                </div>
              ))}
              {isThinking && (
                <div style={{
                  padding: '8px 12px',
                  borderRadius: '12px',
                  background: '#f3f2f1',
                  fontSize: '13px',
                  fontStyle: 'italic'
                }}>
                  🤔 Thinking with AI...
                </div>
              )}
            </div>
            
            <div style={{ display: 'flex', gap: '8px' }}>
              <input
                type="text"
                value={userInput}
                onChange={(e) => setUserInput(e.target.value)}
                onKeyPress={(e) => {
                  if (e.key === 'Enter' && userInput.trim()) {
                    handleUserMessage(userInput.trim());
                    setUserInput('');
                  }
                }}
                placeholder="Ask me anything..."
                style={{
                  flex: 1,
                  padding: '8px 12px',
                  border: '1px solid #d1d1d1',
                  borderRadius: '8px',
                  fontSize: '13px'
                }}
                aria-label="Chat with AI assistant"
              />
              <button
                onClick={() => {
                  if (userInput.trim()) {
                    handleUserMessage(userInput.trim());
                    setUserInput('');
                  }
                }}
                style={{
                  padding: '8px 12px',
                  background: '#0078d4',
                  color: 'white',
                  border: 'none',
                  borderRadius: '8px',
                  cursor: 'pointer',
                  fontSize: '13px'
                }}
                aria-label="Send message"
              >
                Send
              </button>
            </div>
          </motion.div>
        )}

        {/* Enhanced Speech Bubble with Agentic Features */}
        <motion.div
          className="agentic-speech-bubble"
          style={{
            background: currentResponse.urgencyLevel === 'high' 
              ? 'linear-gradient(135deg, #d13438 0%, #b3292e 100%)'
              : currentResponse.urgencyLevel === 'medium'
              ? 'linear-gradient(135deg, #ff8c00 0%, #e67600 100%)'
              : 'linear-gradient(135deg, #0078d4 0%, #106ebe 100%)',
            color: 'white',
            padding: '16px',
            borderRadius: '16px',
            maxWidth: sizeConfig[size].maxWidth,
            fontSize: sizeConfig[size].fontSize,
            lineHeight: '1.4',
            boxShadow: '0 8px 32px rgba(0, 120, 212, 0.3)',
            border: '2px solid rgba(255, 255, 255, 0.2)',
            position: 'relative',
            marginBottom: '8px'
          }}
          initial={{ opacity: 0, scale: 0.8, x: position.includes('right') ? 20 : -20 }}
          animate={{ opacity: 1, scale: 1, x: 0 }}
          transition={{ delay: 0.3, duration: 0.4 }}
        >
          {/* Thinking indicator */}
          {isThinking && (
            <div style={{
              position: 'absolute',
              top: '8px',
              right: '8px',
              width: '16px',
              height: '16px',
              borderRadius: '50%',
              background: 'rgba(255, 255, 255, 0.3)',
              display: 'flex',
              alignItems: 'center',
              justifyContent: 'center',
              fontSize: '10px'
            }}>
              🧠
            </div>
          )}

          {/* Primary message */}
          <div style={{ marginBottom: currentResponse.actionButtons ? '12px' : '0' }}>
            {currentResponse.primaryMessage}
          </div>

          {/* Action buttons */}
          {currentResponse.actionButtons && (
            <div style={{
              display: 'flex',
              flexWrap: 'wrap',
              gap: '6px',
              marginBottom: '8px'
            }}>
              {currentResponse.actionButtons.map((button, index) => (
                <button
                  key={index}
                  onClick={() => handleActionClick(button.action)}
                  style={{
                    background: 'rgba(255, 255, 255, 0.2)',
                    border: '1px solid rgba(255, 255, 255, 0.3)',
                    color: 'white',
                    padding: '4px 8px',
                    borderRadius: '8px',
                    fontSize: '11px',
                    cursor: 'pointer',
                    display: 'flex',
                    alignItems: 'center',
                    gap: '4px',
                    transition: 'all 0.2s ease'
                  }}
                  onMouseEnter={(e) => {
                    e.currentTarget.style.background = 'rgba(255, 255, 255, 0.3)';
                  }}
                  onMouseLeave={(e) => {
                    e.currentTarget.style.background = 'rgba(255, 255, 255, 0.2)';
                  }}
                  aria-label={`${button.label} - AI assistant action`}
                >
                  {button.icon && <span>{button.icon}</span>}
                  {button.label}
                </button>
              ))}
            </div>
          )}

          {/* Additional insights */}
          {currentResponse.additionalInsights && currentResponse.additionalInsights.length > 0 && (
            <div style={{
              fontSize: '10px',
              opacity: 0.9,
              marginTop: '8px',
              paddingTop: '8px',
              borderTop: '1px solid rgba(255, 255, 255, 0.2)'
            }}>
              💡 {currentResponse.additionalInsights.slice(0, 2).join(' • ')}
            </div>
          )}

          {/* Speech bubble arrow */}
          <div
            style={{
              position: 'absolute',
              bottom: '-8px',
              [position.includes('right') ? 'right' : 'left']: '20px',
              width: 0,
              height: 0,
              borderLeft: '8px solid transparent',
              borderRight: '8px solid transparent',
              borderTop: currentResponse.urgencyLevel === 'high' 
                ? '8px solid #d13438' 
                : currentResponse.urgencyLevel === 'medium'
                ? '8px solid #ff8c00'
                : '8px solid #0078d4'
            }}
          />

          {/* Close button */}
          {onClose && (
            <button
              onClick={onClose}
              style={{
                position: 'absolute',
                top: '4px',
                right: '8px',
                background: 'rgba(255, 255, 255, 0.2)',
                border: 'none',
                borderRadius: '50%',
                width: '20px',
                height: '20px',
                color: 'white',
                cursor: 'pointer',
                fontSize: '12px',
                display: 'flex',
                alignItems: 'center',
                justifyContent: 'center'
              }}
              aria-label="Close agentic AI assistant"
            >
              ×
            </button>
          )}

          {/* Proactive mode toggle */}
          <button
            onClick={() => setProactiveMode(!proactiveMode)}
            style={{
              position: 'absolute',
              bottom: '4px',
              right: '8px',
              background: 'rgba(255, 255, 255, 0.2)',
              border: 'none',
              borderRadius: '50%',
              width: '20px',
              height: '20px',
              color: 'white',
              cursor: 'pointer',
              fontSize: '10px',
              display: 'flex',
              alignItems: 'center',
              justifyContent: 'center'
            }}
            title={`Proactive assistance: ${proactiveMode ? 'ON' : 'OFF'}`}
            aria-label={`Toggle proactive assistance - currently ${proactiveMode ? 'enabled' : 'disabled'}`}
          >
            {proactiveMode ? '🤖' : '💤'}
          </button>
        </motion.div>

        {/* Enhanced Mascot Character with AI indicators */}
        <motion.div
          className="agentic-mascot-character"
          onClick={handleMascotClick}
          style={{
            width: sizeConfig[size].width,
            height: sizeConfig[size].height,
            cursor: 'pointer',
            position: 'relative',
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'center'
          }}
          animate={isAnimating ? { 
            y: [-5, 0, -5, 0],
            rotate: [0, 5, -5, 0],
            scale: [1, 1.1, 1]
          } : {}}
          transition={{
            duration: 2,
            repeat: isAnimating ? Infinity : 0,
            repeatType: "reverse"
          }}
          whileHover={{ scale: 1.1 }}
          whileTap={{ scale: 0.95 }}
          role="button"
          tabIndex={0}
          aria-label="AI-powered Microsoft Learn Mascot assistant - Click for intelligent help"
          onKeyDown={(e) => {
            if (e.key === 'Enter' || e.key === ' ') {
              handleMascotClick();
            }
          }}
        >
          {/* AI Activity Indicator */}
          {(isThinking || proactiveMode) && (
            <div
              style={{
                position: 'absolute',
                top: '-5px',
                right: '-5px',
                width: '16px',
                height: '16px',
                background: isThinking ? '#ff8c00' : '#00c896',
                borderRadius: '50%',
                animation: isThinking ? 'pulse 1.5s infinite' : 'none',
                zIndex: 20,
                display: 'flex',
                alignItems: 'center',
                justifyContent: 'center',
                fontSize: '8px',
                color: 'white',
                border: '2px solid white'
              }}
            >
              {isThinking ? '🧠' : '🤖'}
            </div>
          )}

          {/* Original mascot body with enhanced eyes that show AI activity */}
          <div
            style={{
              position: 'relative',
              width: '100%',
              height: '100%',
              display: 'flex',
              alignItems: 'center',
              justifyContent: 'center'
            }}
          >
            {/* Main body - enhanced with AI glow */}
            <div
              style={{
                position: 'absolute',
                left: '15%',
                top: '25%',
                width: '70%',
                height: '60%',
                background: 'linear-gradient(145deg, #ffffff, #f8f8f8)',
                borderRadius: size === 'small' ? '8px' : size === 'medium' ? '10px' : '12px',
                boxShadow: isThinking 
                  ? '0 4px 20px rgba(255, 140, 0, 0.4), inset 0 1px 3px rgba(255,255,255,0.8)'
                  : '0 4px 12px rgba(0,0,0,0.15), inset 0 1px 3px rgba(255,255,255,0.8)',
                border: '2px solid #e1e1e1',
                zIndex: 2,
                transition: 'box-shadow 0.3s ease'
              }}
            />

            {/* Screen area with AI activity */}
            <div
              style={{
                position: 'absolute',
                left: '22%',
                top: '32%',
                width: '56%',
                height: '35%',
                background: isThinking 
                  ? 'linear-gradient(135deg, #ff8c00, #e67600)'
                  : 'linear-gradient(135deg, #0078d4, #106ebe)',
                borderRadius: size === 'small' ? '4px' : size === 'medium' ? '5px' : '6px',
                boxShadow: 'inset 0 2px 4px rgba(0,0,0,0.2)',
                border: '1px solid #005a9e',
                zIndex: 3,
                display: 'flex',
                alignItems: 'center',
                justifyContent: 'center',
                transition: 'background 0.3s ease'
              }}
            >
              {/* Dynamic code lines showing AI activity */}
              <div style={{ display: 'flex', flexDirection: 'column', gap: '1px' }}>
                {[0, 1, 2].map(i => (
                  <div key={i} style={{
                    width: size === 'small' ? `${12 + i * 4}px` : size === 'medium' ? `${15 + i * 5}px` : `${18 + i * 6}px`,
                    height: '2px',
                    background: 'rgba(255,255,255,0.8)',
                    borderRadius: '1px',
                    animation: isThinking ? `codeFlicker ${1 + i * 0.3}s infinite alternate` : 'none'
                  }} />
                ))}
              </div>
            </div>

            {/* Rest of the mascot body (same as original)... */}
            {/* Gray accent bands */}
            <div
              style={{
                position: 'absolute',
                left: '15%',
                top: '71%',
                width: '70%',
                height: '8%',
                background: 'linear-gradient(to right, #e0e0e0, #d0d0d0)',
                borderRadius: size === 'small' ? '2px' : size === 'medium' ? '3px' : '4px',
                boxShadow: 'inset 0 1px 2px rgba(0,0,0,0.1)',
                zIndex: 3
              }}
            />

            <div
              style={{
                position: 'absolute',
                left: '15%',
                top: '81%',
                width: '70%',
                height: '6%',
                background: 'linear-gradient(to right, #d5d5d5, #c5c5c5)',
                borderRadius: size === 'small' ? '2px' : size === 'medium' ? '3px' : '4px',
                boxShadow: 'inset 0 1px 2px rgba(0,0,0,0.1)',
                zIndex: 3
              }}
            />

            {/* Side connectors/ports */}
            <div
              style={{
                position: 'absolute',
                left: '8%',
                top: '45%',
                width: '8%',
                height: '12%',
                background: 'linear-gradient(to right, #d0d0d0, #c0c0c0)',
                borderRadius: '2px',
                boxShadow: '0 1px 3px rgba(0,0,0,0.2)',
                zIndex: 2
              }}
            />

            <div
              style={{
                position: 'absolute',
                right: '8%',
                top: '45%',
                width: '8%',
                height: '12%',
                background: 'linear-gradient(to left, #d0d0d0, #c0c0c0)',
                borderRadius: '2px',
                boxShadow: '0 1px 3px rgba(0,0,0,0.2)',
                zIndex: 2
              }}
            />
          </div>

          {/* Enhanced googly eyes with AI activity */}
          <div
            style={{
              position: 'absolute',
              top: '8%',
              left: '20%',
              display: 'flex',
              gap: size === 'small' ? '6px' : size === 'medium' ? '8px' : '10px',
              zIndex: 10
            }}
          >
            {[0, 1].map(eyeIndex => (
              <div
                key={eyeIndex}
                style={{
                  width: size === 'small' ? '14px' : size === 'medium' ? '16px' : '18px',
                  height: size === 'small' ? '14px' : size === 'medium' ? '16px' : '18px',
                  background: 'radial-gradient(circle at 30% 30%, #ffffff, #f8f8f8)',
                  borderRadius: '50%',
                  border: isThinking ? '3px solid #ff8c00' : '3px solid #2c2c2c',
                  position: 'relative',
                  boxShadow: '0 3px 6px rgba(0,0,0,0.4), inset 0 2px 4px rgba(255,255,255,0.6)',
                  transition: 'border-color 0.3s ease'
                }}
              >
                <div
                  style={{
                    width: size === 'small' ? '7px' : size === 'medium' ? '8px' : '9px',
                    height: size === 'small' ? '7px' : size === 'medium' ? '8px' : '9px',
                    background: 'radial-gradient(circle at 30% 30%, #1a1a1a, #000000)',
                    borderRadius: '50%',
                    position: 'absolute',
                    top: '25%',
                    left: '25%',
                    animation: isAnimating ? 'eyeMove 0.5s ease-in-out' : 'none',
                    transition: 'all 0.3s ease'
                  }}
                />
                {/* Eye shine with AI glow */}
                <div
                  style={{
                    width: '4px',
                    height: '4px',
                    background: isThinking ? '#ffa500' : 'white',
                    borderRadius: '50%',
                    position: 'absolute',
                    top: '20%',
                    left: '20%',
                    opacity: 0.9,
                    transition: 'background 0.3s ease'
                  }}
                />
              </div>
            ))}
          </div>

          {/* Eyebrows that change with mood */}
          <div
            style={{
              position: 'absolute',
              top: '3%',
              left: '18%',
              display: 'flex',
              gap: size === 'small' ? '8px' : size === 'medium' ? '10px' : '12px',
              zIndex: 10
            }}
          >
            <div
              style={{
                width: size === 'small' ? '10px' : size === 'medium' ? '12px' : '14px',
                height: '3px',
                background: isThinking 
                  ? 'linear-gradient(to right, #ff8c00, #e67600)'
                  : 'linear-gradient(to right, #4a4a4a, #2c2c2c)',
                borderRadius: '2px',
                transform: isThinking ? 'rotate(-25deg)' : 'rotate(-15deg)',
                boxShadow: '0 1px 2px rgba(0,0,0,0.3)',
                transition: 'all 0.3s ease'
              }}
            />
            <div
              style={{
                width: size === 'small' ? '10px' : size === 'medium' ? '12px' : '14px',
                height: '3px',
                background: isThinking 
                  ? 'linear-gradient(to right, #ff8c00, #e67600)'
                  : 'linear-gradient(to right, #4a4a4a, #2c2c2c)',
                borderRadius: '2px',
                transform: isThinking ? 'rotate(25deg)' : 'rotate(15deg)',
                boxShadow: '0 1px 2px rgba(0,0,0,0.3)',
                transition: 'all 0.3s ease'
              }}
            />
          </div>
        </motion.div>
      </motion.div>

      {/* CSS animations */}
      <style jsx>{`
        @keyframes pulse {
          0% { transform: scale(1); opacity: 1; }
          50% { transform: scale(1.2); opacity: 0.7; }
          100% { transform: scale(1); opacity: 1; }
        }
        
        @keyframes codeFlicker {
          0% { opacity: 0.6; }
          100% { opacity: 1; }
        }
        
        @keyframes eyeMove {
          0% { transform: translateX(0); }
          50% { transform: translateX(2px); }
          100% { transform: translateX(0); }
        }
      `}</style>
    </AnimatePresence>
  );
};

export default AgenticLearnMascot;