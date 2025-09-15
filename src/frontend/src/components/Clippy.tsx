import React, { useState, useEffect } from 'react';
import { motion, AnimatePresence } from 'framer-motion';

interface ClippyProps {
  message?: string;
  visible?: boolean;
  onClose?: () => void;
  position?: 'bottom-right' | 'bottom-left' | 'top-right' | 'top-left';
  size?: 'small' | 'medium' | 'large';
  helpContext?: 'search' | 'accessibility' | 'journey' | 'general';
}

const Clippy: React.FC<ClippyProps> = ({
  message = "Hi there! I'm here to help you discover Microsoft Learn content with accessibility in mind!",
  visible = true,
  onClose,
  position = 'bottom-right',
  size = 'medium',
  helpContext = 'general'
}) => {
  const [isAnimating, setIsAnimating] = useState(false);
  const [currentMessage, setCurrentMessage] = useState(message);

  // Contextual messages based on help context
  const contextualMessages = {
    search: "Let me help you find content that matches your accessibility needs and learning style!",
    accessibility: "I'll make sure the content I find meets WCAG 2.1 AA standards and works with screen readers!",
    journey: "I can create a personalized learning path that adapts to your preferences and accessibility requirements!",
    general: "Hi there! I'm here to help you discover Microsoft Learn content with accessibility in mind!"
  };

  useEffect(() => {
    setCurrentMessage(contextualMessages[helpContext] || message);
  }, [helpContext, message]);

  // Animation for Clippy's appearance
  const clippyVariants = {
    hidden: { 
      scale: 0,
      rotate: -180,
      opacity: 0,
      y: 50
    },
    visible: { 
      scale: 1,
      rotate: 0,
      opacity: 1,
      y: 0,
      transition: {
        type: "spring",
        stiffness: 260,
        damping: 20,
        duration: 0.6
      }
    },
    exit: {
      scale: 0,
      rotate: 180,
      opacity: 0,
      y: 50,
      transition: {
        duration: 0.3
      }
    }
  };

  // Bounce animation for attention
  const bounceVariants = {
    initial: { y: 0 },
    animate: { 
      y: [-5, 0, -5, 0],
      transition: {
        duration: 2,
        repeat: Infinity,
        repeatType: "reverse" as const
      }
    }
  };

  // Size configurations
  const sizeConfig = {
    small: { width: '60px', height: '60px', fontSize: '11px', maxWidth: '200px' },
    medium: { width: '80px', height: '80px', fontSize: '12px', maxWidth: '250px' },
    large: { width: '100px', height: '100px', fontSize: '14px', maxWidth: '300px' }
  };

  // Position configurations
  const positionConfig = {
    'bottom-right': { bottom: '20px', right: '20px' },
    'bottom-left': { bottom: '20px', left: '20px' },
    'top-right': { top: '20px', right: '20px' },
    'top-left': { top: '20px', left: '20px' }
  };

  const handleClippyClick = () => {
    setIsAnimating(true);
    setTimeout(() => setIsAnimating(false), 1000);
  };

  if (!visible) return null;

  return (
    <AnimatePresence>
      <motion.div
        className="clippy-container"
        style={{
          position: 'fixed',
          ...positionConfig[position],
          zIndex: 1000,
          display: 'flex',
          alignItems: 'flex-end',
          gap: '12px',
          pointerEvents: 'auto'
        }}
        variants={clippyVariants}
        initial="hidden"
        animate="visible"
        exit="exit"
      >
        {/* Speech bubble */}
        <motion.div
          className="clippy-speech-bubble"
          style={{
            background: 'linear-gradient(135deg, #0078d4 0%, #106ebe 100%)',
            color: 'white',
            padding: '12px 16px',
            borderRadius: '16px',
            maxWidth: sizeConfig[size].maxWidth,
            fontSize: sizeConfig[size].fontSize,
            lineHeight: '1.4',
            boxShadow: '0 4px 12px rgba(0, 120, 212, 0.3)',
            border: '2px solid #0078d4',
            position: 'relative',
            marginBottom: '8px'
          }}
          initial={{ opacity: 0, scale: 0.8, x: position.includes('right') ? 20 : -20 }}
          animate={{ opacity: 1, scale: 1, x: 0 }}
          transition={{ delay: 0.3, duration: 0.4 }}
        >
          {currentMessage}
          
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
              borderTop: '8px solid #0078d4'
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
              aria-label="Close Clippy assistant"
            >
              ×
            </button>
          )}
        </motion.div>

        {/* Clippy character - Classic paperclip design */}
        <motion.div
          className="clippy-character"
          onClick={handleClippyClick}
          style={{
            width: sizeConfig[size].width,
            height: sizeConfig[size].height,
            cursor: 'pointer',
            position: 'relative',
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'center'
          }}
          variants={isAnimating ? bounceVariants : {}}
          animate={isAnimating ? "animate" : "initial"}
          whileHover={{ scale: 1.1 }}
          whileTap={{ scale: 0.95 }}
          role="button"
          tabIndex={0}
          aria-label="Clippy assistant - Click for help"
          onKeyDown={(e) => {
            if (e.key === 'Enter' || e.key === ' ') {
              handleClippyClick();
            }
          }}
        >
          {/* Classic paperclip body */}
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
            {/* Main paperclip wire - vertical */}
            <div
              style={{
                position: 'absolute',
                left: '30%',
                top: '15%',
                width: '4px',
                height: '70%',
                background: 'linear-gradient(to bottom, #c0c0c0, #a0a0a0)',
                borderRadius: '2px',
                boxShadow: '2px 0 4px rgba(0,0,0,0.3)',
                border: '1px solid #808080'
              }}
            />
            
            {/* Top curve */}
            <div
              style={{
                position: 'absolute',
                left: '20%',
                top: '10%',
                width: '25px',
                height: '25px',
                border: '4px solid #c0c0c0',
                borderRadius: '50%',
                borderBottom: 'transparent',
                borderLeft: 'transparent',
                boxShadow: '2px -2px 4px rgba(0,0,0,0.2)',
                transform: 'rotate(45deg)'
              }}
            />
            
            {/* Bottom curve */}
            <div
              style={{
                position: 'absolute',
                left: '40%',
                bottom: '10%',
                width: '20px',
                height: '20px',
                border: '4px solid #c0c0c0',
                borderRadius: '50%',
                borderTop: 'transparent',
                borderRight: 'transparent',
                boxShadow: '-2px 2px 4px rgba(0,0,0,0.2)',
                transform: 'rotate(45deg)'
              }}
            />
            
            {/* Inner wire loop */}
            <div
              style={{
                position: 'absolute',
                right: '25%',
                top: '25%',
                width: '15px',
                height: '50%',
                border: '3px solid #d0d0d0',
                borderRadius: '8px',
                borderLeft: 'transparent',
                boxShadow: '1px 0 2px rgba(0,0,0,0.2)'
              }}
            />
          </div>
          
          {/* Googly eyes */}
          <div 
            style={{ 
              position: 'absolute',
              top: '25%',
              left: '15%',
              display: 'flex',
              gap: '6px',
              zIndex: 10
            }}
          >
            <div
              style={{
                width: size === 'small' ? '8px' : size === 'medium' ? '10px' : '12px',
                height: size === 'small' ? '8px' : size === 'medium' ? '10px' : '12px',
                background: 'white',
                borderRadius: '50%',
                border: '1px solid #333',
                position: 'relative',
                boxShadow: '0 1px 3px rgba(0,0,0,0.3)'
              }}
            >
              <div
                style={{
                  width: size === 'small' ? '4px' : size === 'medium' ? '5px' : '6px',
                  height: size === 'small' ? '4px' : size === 'medium' ? '5px' : '6px',
                  background: 'black',
                  borderRadius: '50%',
                  position: 'absolute',
                  top: '30%',
                  left: '30%',
                  animation: isAnimating ? 'eyeMove 0.5s ease-in-out' : 'none'
                }}
              />
            </div>
            <div
              style={{
                width: size === 'small' ? '8px' : size === 'medium' ? '10px' : '12px',
                height: size === 'small' ? '8px' : size === 'medium' ? '10px' : '12px',
                background: 'white',
                borderRadius: '50%',
                border: '1px solid #333',
                position: 'relative',
                boxShadow: '0 1px 3px rgba(0,0,0,0.3)'
              }}
            >
              <div
                style={{
                  width: size === 'small' ? '4px' : size === 'medium' ? '5px' : '6px',
                  height: size === 'small' ? '4px' : size === 'medium' ? '5px' : '6px',
                  background: 'black',
                  borderRadius: '50%',
                  position: 'absolute',
                  top: '30%',
                  left: '30%',
                  animation: isAnimating ? 'eyeMove 0.5s ease-in-out' : 'none'
                }}
              />
            </div>
          </div>
          
          {/* Eyebrows for expression */}
          <div 
            style={{ 
              position: 'absolute',
              top: '20%',
              left: '12%',
              display: 'flex',
              gap: '8px',
              zIndex: 10
            }}
          >
            <div
              style={{
                width: '10px',
                height: '2px',
                background: '#333',
                borderRadius: '1px',
                transform: 'rotate(-15deg)',
                boxShadow: '0 1px 1px rgba(0,0,0,0.2)'
              }}
            />
            <div
              style={{
                width: '10px',
                height: '2px',
                background: '#333',
                borderRadius: '1px',
                transform: 'rotate(15deg)',
                boxShadow: '0 1px 1px rgba(0,0,0,0.2)'
              }}
            />
          </div>
        </motion.div>
      </motion.div>
    </AnimatePresence>
  );
};

export default Clippy;