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
          {/* Classic Microsoft Office Clippy paperclip body */}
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
            {/* Main paperclip body - Left vertical section */}
            <div
              style={{
                position: 'absolute',
                left: '20%',
                top: '20%',
                width: '6px',
                height: '60%',
                background: 'linear-gradient(to right, #e8e8e8, #c0c0c0, #a8a8a8)',
                borderRadius: '3px',
                boxShadow: '2px 0 6px rgba(0,0,0,0.4), inset -1px 0 2px rgba(0,0,0,0.2)',
                border: '1px solid #999999',
                zIndex: 2
              }}
            />
            
            {/* Top horizontal section */}
            <div
              style={{
                position: 'absolute',
                left: '20%',
                top: '20%',
                width: '45%',
                height: '6px',
                background: 'linear-gradient(to bottom, #e8e8e8, #c0c0c0, #a8a8a8)',
                borderRadius: '3px',
                boxShadow: '0 2px 6px rgba(0,0,0,0.4), inset 0 -1px 2px rgba(0,0,0,0.2)',
                border: '1px solid #999999',
                zIndex: 2
              }}
            />
            
            {/* Main curve - top right */}
            <div
              style={{
                position: 'absolute',
                right: '20%',
                top: '15%',
                width: '25px',
                height: '25px',
                border: '6px solid transparent',
                borderTop: '6px solid #c0c0c0',
                borderRight: '6px solid #c0c0c0',
                borderRadius: '50%',
                boxShadow: '2px -2px 6px rgba(0,0,0,0.3)',
                transform: 'rotate(45deg)',
                zIndex: 1
              }}
            />
            
            {/* Right vertical section */}
            <div
              style={{
                position: 'absolute',
                right: '20%',
                top: '35%',
                width: '6px',
                height: '45%',
                background: 'linear-gradient(to right, #e8e8e8, #c0c0c0, #a8a8a8)',
                borderRadius: '3px',
                boxShadow: '2px 0 6px rgba(0,0,0,0.4), inset -1px 0 2px rgba(0,0,0,0.2)',
                border: '1px solid #999999',
                zIndex: 2
              }}
            />
            
            {/* Bottom curve - right to left */}
            <div
              style={{
                position: 'absolute',
                right: '30%',
                bottom: '15%',
                width: '20px',
                height: '20px',
                border: '6px solid transparent',
                borderBottom: '6px solid #c0c0c0',
                borderLeft: '6px solid #c0c0c0',
                borderRadius: '50%',
                boxShadow: '-2px 2px 6px rgba(0,0,0,0.3)',
                transform: 'rotate(45deg)',
                zIndex: 1
              }}
            />
            
            {/* Inner loop - small curve */}
            <div
              style={{
                position: 'absolute',
                right: '35%',
                top: '45%',
                width: '15px',
                height: '25px',
                border: '4px solid #d0d0d0',
                borderRadius: '50%',
                borderLeft: 'transparent',
                borderTop: 'transparent',
                boxShadow: '1px 1px 4px rgba(0,0,0,0.3)',
                zIndex: 1
              }}
            />
            
            {/* Yellow/golden highlights for more authentic look */}
            <div
              style={{
                position: 'absolute',
                left: '22%',
                top: '22%',
                width: '2px',
                height: '20%',
                background: 'linear-gradient(to bottom, #ffff99, transparent)',
                borderRadius: '1px',
                opacity: 0.7,
                zIndex: 3
              }}
            />
            
            <div
              style={{
                position: 'absolute',
                left: '22%',
                top: '22%',
                width: '20%',
                height: '2px',
                background: 'linear-gradient(to right, #ffff99, transparent)',
                borderRadius: '1px',
                opacity: 0.7,
                zIndex: 3
              }}
            />
          </div>
          
          {/* Classic Clippy googly eyes */}
          <div 
            style={{ 
              position: 'absolute',
              top: '18%',
              left: '12%',
              display: 'flex',
              gap: '8px',
              zIndex: 10
            }}
          >
            <div
              style={{
                width: size === 'small' ? '10px' : size === 'medium' ? '12px' : '14px',
                height: size === 'small' ? '10px' : size === 'medium' ? '12px' : '14px',
                background: 'radial-gradient(circle at 30% 30%, #ffffff, #f8f8f8)',
                borderRadius: '50%',
                border: '2px solid #2c2c2c',
                position: 'relative',
                boxShadow: '0 2px 4px rgba(0,0,0,0.4), inset 0 1px 2px rgba(255,255,255,0.6)'
              }}
            >
              <div
                style={{
                  width: size === 'small' ? '5px' : size === 'medium' ? '6px' : '7px',
                  height: size === 'small' ? '5px' : size === 'medium' ? '6px' : '7px',
                  background: 'radial-gradient(circle at 30% 30%, #1a1a1a, #000000)',
                  borderRadius: '50%',
                  position: 'absolute',
                  top: '25%',
                  left: '25%',
                  animation: isAnimating ? 'eyeMove 0.5s ease-in-out' : 'none',
                  transition: 'all 0.3s ease'
                }}
              />
              {/* Eye shine/highlight */}
              <div
                style={{
                  width: '3px',
                  height: '3px',
                  background: 'white',
                  borderRadius: '50%',
                  position: 'absolute',
                  top: '20%',
                  left: '20%',
                  opacity: 0.9
                }}
              />
            </div>
            <div
              style={{
                width: size === 'small' ? '10px' : size === 'medium' ? '12px' : '14px',
                height: size === 'small' ? '10px' : size === 'medium' ? '12px' : '14px',
                background: 'radial-gradient(circle at 30% 30%, #ffffff, #f8f8f8)',
                borderRadius: '50%',
                border: '2px solid #2c2c2c',
                position: 'relative',
                boxShadow: '0 2px 4px rgba(0,0,0,0.4), inset 0 1px 2px rgba(255,255,255,0.6)'
              }}
            >
              <div
                style={{
                  width: size === 'small' ? '5px' : size === 'medium' ? '6px' : '7px',
                  height: size === 'small' ? '5px' : size === 'medium' ? '6px' : '7px',
                  background: 'radial-gradient(circle at 30% 30%, #1a1a1a, #000000)',
                  borderRadius: '50%',
                  position: 'absolute',
                  top: '25%',
                  left: '25%',
                  animation: isAnimating ? 'eyeMove 0.5s ease-in-out' : 'none',
                  transition: 'all 0.3s ease'
                }}
              />
              {/* Eye shine/highlight */}
              <div
                style={{
                  width: '3px',
                  height: '3px',
                  background: 'white',
                  borderRadius: '50%',
                  position: 'absolute',
                  top: '20%',
                  left: '20%',
                  opacity: 0.9
                }}
              />
            </div>
          </div>
          
          {/* Eyebrows for expression */}
          <div 
            style={{ 
              position: 'absolute',
              top: '12%',
              left: '10%',
              display: 'flex',
              gap: '10px',
              zIndex: 10
            }}
          >
            <div
              style={{
                width: '12px',
                height: '3px',
                background: 'linear-gradient(to right, #4a4a4a, #2c2c2c)',
                borderRadius: '2px',
                transform: 'rotate(-20deg)',
                boxShadow: '0 1px 2px rgba(0,0,0,0.3)'
              }}
            />
            <div
              style={{
                width: '12px',
                height: '3px',
                background: 'linear-gradient(to right, #4a4a4a, #2c2c2c)',
                borderRadius: '2px',
                transform: 'rotate(20deg)',
                boxShadow: '0 1px 2px rgba(0,0,0,0.3)'
              }}
            />
          </div>
        </motion.div>
      </motion.div>
    </AnimatePresence>
  );
};

export default Clippy;