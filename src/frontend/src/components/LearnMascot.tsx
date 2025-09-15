import React, { useState, useEffect } from 'react';
import { motion, AnimatePresence } from 'framer-motion';

interface LearnMascotProps {
  message?: string;
  visible?: boolean;
  onClose?: () => void;
  position?: 'bottom-right' | 'bottom-left' | 'top-right' | 'top-left';
  size?: 'small' | 'medium' | 'large';
  helpContext?: 'search' | 'accessibility' | 'journey' | 'general';
}

const LearnMascot: React.FC<LearnMascotProps> = ({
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

  // Animation for Learn Mascot's appearance
  const mascotVariants = {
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

  const handleMascotClick = () => {
    setIsAnimating(true);
    setTimeout(() => setIsAnimating(false), 1000);
  };

  if (!visible) return null;

  return (
    <AnimatePresence>
      <motion.div
        className="learn-mascot-container"
        style={{
          position: 'fixed',
          ...positionConfig[position],
          zIndex: 1000,
          display: 'flex',
          alignItems: 'flex-end',
          gap: '12px',
          pointerEvents: 'auto'
        }}
        variants={mascotVariants}
        initial="hidden"
        animate="visible"
        exit="exit"
      >
        {/* Speech bubble */}
        <motion.div
          className="learn-mascot-speech-bubble"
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
              aria-label="Close Learn Mascot assistant"
            >
              ×
            </button>
          )}
        </motion.div>

        {/* Microsoft Learn Mascot character */}
        <motion.div
          className="learn-mascot-character"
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
          variants={isAnimating ? bounceVariants : {}}
          animate={isAnimating ? "animate" : "initial"}
          whileHover={{ scale: 1.1 }}
          whileTap={{ scale: 0.95 }}
          role="button"
          tabIndex={0}
          aria-label="Microsoft Learn Mascot assistant - Click for help"
          onKeyDown={(e) => {
            if (e.key === 'Enter' || e.key === ' ') {
              handleMascotClick();
            }
          }}
        >
          {/* Microsoft Learn Mascot body - White rectangular robot */}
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
            {/* Main body - rounded rectangle */}
            <div
              style={{
                position: 'absolute',
                left: '15%',
                top: '25%',
                width: '70%',
                height: '60%',
                background: 'linear-gradient(145deg, #ffffff, #f8f8f8)',
                borderRadius: size === 'small' ? '8px' : size === 'medium' ? '10px' : '12px',
                boxShadow: '0 4px 12px rgba(0,0,0,0.15), inset 0 1px 3px rgba(255,255,255,0.8)',
                border: '2px solid #e1e1e1',
                zIndex: 2
              }}
            />
            
            {/* Screen area - representing code/content */}
            <div
              style={{
                position: 'absolute',
                left: '22%',
                top: '32%',
                width: '56%',
                height: '35%',
                background: 'linear-gradient(135deg, #0078d4, #106ebe)',
                borderRadius: size === 'small' ? '4px' : size === 'medium' ? '5px' : '6px',
                boxShadow: 'inset 0 2px 4px rgba(0,0,0,0.2)',
                border: '1px solid #005a9e',
                zIndex: 3,
                display: 'flex',
                alignItems: 'center',
                justifyContent: 'center'
              }}
            >
              {/* Code lines representation */}
              <div style={{ display: 'flex', flexDirection: 'column', gap: '1px' }}>
                <div style={{ 
                  width: size === 'small' ? '16px' : size === 'medium' ? '20px' : '24px', 
                  height: '2px', 
                  background: 'rgba(255,255,255,0.8)', 
                  borderRadius: '1px' 
                }} />
                <div style={{ 
                  width: size === 'small' ? '12px' : size === 'medium' ? '15px' : '18px', 
                  height: '2px', 
                  background: 'rgba(255,255,255,0.6)', 
                  borderRadius: '1px' 
                }} />
                <div style={{ 
                  width: size === 'small' ? '14px' : size === 'medium' ? '18px' : '22px', 
                  height: '2px', 
                  background: 'rgba(255,255,255,0.8)', 
                  borderRadius: '1px' 
                }} />
              </div>
            </div>
            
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
            
            {/* Highlight accents for 3D effect */}
            <div
              style={{
                position: 'absolute',
                left: '17%',
                top: '27%',
                width: '3px',
                height: '25%',
                background: 'linear-gradient(to bottom, rgba(255,255,255,0.8), transparent)',
                borderRadius: '2px',
                zIndex: 4
              }}
            />
            
            <div
              style={{
                position: 'absolute',
                left: '17%',
                top: '27%',
                width: '25%',
                height: '3px',
                background: 'linear-gradient(to right, rgba(255,255,255,0.8), transparent)',
                borderRadius: '2px',
                zIndex: 4
              }}
            />
          </div>
          
          {/* Large googly eyes - signature feature */}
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
            <div
              style={{
                width: size === 'small' ? '14px' : size === 'medium' ? '16px' : '18px',
                height: size === 'small' ? '14px' : size === 'medium' ? '16px' : '18px',
                background: 'radial-gradient(circle at 30% 30%, #ffffff, #f8f8f8)',
                borderRadius: '50%',
                border: '3px solid #2c2c2c',
                position: 'relative',
                boxShadow: '0 3px 6px rgba(0,0,0,0.4), inset 0 2px 4px rgba(255,255,255,0.6)'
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
              {/* Eye shine/highlight */}
              <div
                style={{
                  width: '4px',
                  height: '4px',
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
                width: size === 'small' ? '14px' : size === 'medium' ? '16px' : '18px',
                height: size === 'small' ? '14px' : size === 'medium' ? '16px' : '18px',
                background: 'radial-gradient(circle at 30% 30%, #ffffff, #f8f8f8)',
                borderRadius: '50%',
                border: '3px solid #2c2c2c',
                position: 'relative',
                boxShadow: '0 3px 6px rgba(0,0,0,0.4), inset 0 2px 4px rgba(255,255,255,0.6)'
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
              {/* Eye shine/highlight */}
              <div
                style={{
                  width: '4px',
                  height: '4px',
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
          
          {/* Eyebrows for friendly expression */}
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
                background: 'linear-gradient(to right, #4a4a4a, #2c2c2c)',
                borderRadius: '2px',
                transform: 'rotate(-15deg)',
                boxShadow: '0 1px 2px rgba(0,0,0,0.3)'
              }}
            />
            <div
              style={{
                width: size === 'small' ? '10px' : size === 'medium' ? '12px' : '14px',
                height: '3px',
                background: 'linear-gradient(to right, #4a4a4a, #2c2c2c)',
                borderRadius: '2px',
                transform: 'rotate(15deg)',
                boxShadow: '0 1px 2px rgba(0,0,0,0.3)'
              }}
            />
          </div>
        </motion.div>
      </motion.div>
    </AnimatePresence>
  );
};

export default LearnMascot;