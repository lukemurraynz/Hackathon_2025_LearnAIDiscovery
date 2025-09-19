import React, { useState, useEffect } from 'react';
import { motion, AnimatePresence, type Variants } from 'framer-motion';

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
  const [isHovered, setIsHovered] = useState(false);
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
  const mascotVariants: Variants = {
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
      // Use easing-based transition to avoid incompatible type errors with newer motion typings
      transition: {
        ease: 'easeOut',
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
  const bounceVariants: Variants = {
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

  // Wave animation for arms when hovered
  const waveVariants: Variants = {
    initial: { rotate: 0 },
    animate: {
      rotate: [-25, -10, -25, -10],
      transition: {
        duration: 1,
        repeat: Infinity,
        repeatType: "reverse" as const
      }
    }
  };

  const waveVariantsRight: Variants = {
    initial: { rotate: 0 },
    animate: {
      rotate: [25, 10, 25, 10],
      transition: {
        duration: 1,
        repeat: Infinity,
        repeatType: "reverse" as const
      }
    }
  };

  // Size configurations - Made bigger
  const sizeConfig = {
    small: { width: '80px', height: '80px', fontSize: '11px', maxWidth: '200px' },
    medium: { width: '100px', height: '100px', fontSize: '12px', maxWidth: '250px' },
    large: { width: '120px', height: '120px', fontSize: '14px', maxWidth: '300px' }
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
          onMouseEnter={() => setIsHovered(true)}
          onMouseLeave={() => setIsHovered(false)}
          style={{
            width: sizeConfig[size].width,
            height: sizeConfig[size].height,
            cursor: 'pointer',
            position: 'relative',
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'center'
          }}
          variants={isAnimating ? bounceVariants : undefined}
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
          {/* Microsoft Learn Mascot body - Simple white rectangular character */}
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
            {/* Main body - simple white rectangle */}
            <div
              style={{
                position: 'absolute',
                left: '25%',
                top: '25%',
                width: '50%',
                height: '50%',
                background: 'linear-gradient(145deg, #ffffff, #f8f8f8)',
                borderRadius: size === 'small' ? '6px' : size === 'medium' ? '8px' : '10px',
                boxShadow: '0 3px 8px rgba(0,0,0,0.15), inset 0 1px 2px rgba(255,255,255,0.8)',
                border: '2px solid #e1e1e1',
                zIndex: 5
              }}
            />

            {/* Left arm - simple line extending from body with wave animation */}
            <motion.div
              style={{
                position: 'absolute',
                left: '8%',
                top: '42%',
                width: '20%',
                height: '3px',
                background: 'linear-gradient(to right, #4a4a4a, #6a6a6a)',
                borderRadius: '2px',
                zIndex: 4,
                transformOrigin: 'right center'
              }}
              variants={isHovered ? waveVariants : undefined}
              animate={isHovered ? "animate" : "initial"}
              initial={{ rotate: isAnimating ? -10 : 0 }}
            />

            {/* Right arm - simple line extending from body with wave animation */}
            <motion.div
              style={{
                position: 'absolute',
                right: '8%',
                top: '42%',
                width: '20%',
                height: '3px',
                background: 'linear-gradient(to left, #4a4a4a, #6a6a6a)',
                borderRadius: '2px',
                zIndex: 4,
                transformOrigin: 'left center'
              }}
              variants={isHovered ? waveVariantsRight : undefined}
              animate={isHovered ? "animate" : "initial"}
              initial={{ rotate: isAnimating ? 10 : 0 }}
            />

            {/* Left leg - simple line extending down */}
            <div
              style={{
                position: 'absolute',
                left: '35%',
                top: '75%',
                width: '3px',
                height: '15%',
                background: 'linear-gradient(to bottom, #4a4a4a, #6a6a6a)',
                borderRadius: '2px',
                zIndex: 4
              }}
            />

            {/* Right leg - simple line extending down */}
            <div
              style={{
                position: 'absolute',
                right: '35%',
                top: '75%',
                width: '3px',
                height: '15%',
                background: 'linear-gradient(to bottom, #4a4a4a, #6a6a6a)',
                borderRadius: '2px',
                zIndex: 4
              }}
            />

            {/* Left shoe - turquoise/teal */}
            <div
              style={{
                position: 'absolute',
                left: '30%',
                top: '88%',
                width: size === 'small' ? '12px' : size === 'medium' ? '14px' : '16px',
                height: size === 'small' ? '6px' : size === 'medium' ? '7px' : '8px',
                background: 'linear-gradient(135deg, #20b2aa, #17a2b8)',
                borderRadius: size === 'small' ? '3px' : size === 'medium' ? '4px' : '5px',
                boxShadow: '0 2px 4px rgba(0,0,0,0.2)',
                zIndex: 6
              }}
            />

            {/* Right shoe - turquoise/teal */}
            <div
              style={{
                position: 'absolute',
                right: '30%',
                top: '88%',
                width: size === 'small' ? '12px' : size === 'medium' ? '14px' : '16px',
                height: size === 'small' ? '6px' : size === 'medium' ? '7px' : '8px',
                background: 'linear-gradient(135deg, #20b2aa, #17a2b8)',
                borderRadius: size === 'small' ? '3px' : size === 'medium' ? '4px' : '5px',
                boxShadow: '0 2px 4px rgba(0,0,0,0.2)',
                zIndex: 6
              }}
            />

            {/* Smile - curved line below the glasses */}
            <div
              style={{
                position: 'absolute',
                top: '48%',
                left: '50%',
                transform: 'translateX(-50%)',
                width: size === 'small' ? '18px' : size === 'medium' ? '22px' : '26px',
                height: size === 'small' ? '8px' : size === 'medium' ? '10px' : '12px',
                border: '2px solid #4a4a4a',
                borderTop: 'none',
                borderRadius: '0 0 50px 50px',
                zIndex: 10,
                opacity: isHovered ? 1 : 0.7,
                transition: 'opacity 0.3s ease'
              }}
            />
          </div>

          {/* Turquoise round glasses */}
          <div
            style={{
              position: 'absolute',
              top: '12%',
              left: '50%',
              transform: 'translateX(-50%)',
              display: 'flex',
              alignItems: 'center',
              gap: size === 'small' ? '2px' : size === 'medium' ? '3px' : '4px',
              zIndex: 10
            }}
          >
            {/* Left lens */}
            <div
              style={{
                width: size === 'small' ? '14px' : size === 'medium' ? '16px' : '18px',
                height: size === 'small' ? '14px' : size === 'medium' ? '16px' : '18px',
                background: 'radial-gradient(circle at 30% 30%, rgba(255,255,255,0.3), rgba(255,255,255,0.1))',
                borderRadius: '50%',
                border: '3px solid #20b2aa',
                position: 'relative',
                boxShadow: '0 2px 6px rgba(32,178,170,0.4), inset 0 1px 2px rgba(255,255,255,0.3)',
                transform: isHovered ? 'scale(1.2)' : 'scale(1)',
                transition: 'transform 0.3s ease'
              }}
            >
              {/* Simple black dot for eye */}
              <div
                style={{
                  width: size === 'small' ? '4px' : size === 'medium' ? '5px' : '6px',
                  height: size === 'small' ? '4px' : size === 'medium' ? '5px' : '6px',
                  background: '#000000',
                  borderRadius: '50%',
                  position: 'absolute',
                  top: '50%',
                  left: '50%',
                  transform: 'translate(-50%, -50%)',
                  animation: isHovered ? 'eyeMove 0.5s ease-in-out' : 'none',
                  transition: 'all 0.3s ease'
                }}
              />
              {/* Lens shine */}
              <div
                style={{
                  width: '3px',
                  height: '3px',
                  background: 'rgba(255,255,255,0.8)',
                  borderRadius: '50%',
                  position: 'absolute',
                  top: '20%',
                  left: '25%'
                }}
              />
            </div>

            {/* Bridge of glasses */}
            <div
              style={{
                width: size === 'small' ? '4px' : size === 'medium' ? '5px' : '6px',
                height: '2px',
                background: '#20b2aa',
                borderRadius: '1px'
              }}
            />

            {/* Right lens */}
            <div
              style={{
                width: size === 'small' ? '14px' : size === 'medium' ? '16px' : '18px',
                height: size === 'small' ? '14px' : size === 'medium' ? '16px' : '18px',
                background: 'radial-gradient(circle at 30% 30%, rgba(255,255,255,0.3), rgba(255,255,255,0.1))',
                borderRadius: '50%',
                border: '3px solid #20b2aa',
                position: 'relative',
                boxShadow: '0 2px 6px rgba(32,178,170,0.4), inset 0 1px 2px rgba(255,255,255,0.3)',
                transform: isHovered ? 'scale(1.2)' : 'scale(1)',
                transition: 'transform 0.3s ease'
              }}
            >
              {/* Simple black dot for eye */}
              <div
                style={{
                  width: size === 'small' ? '4px' : size === 'medium' ? '5px' : '6px',
                  height: size === 'small' ? '4px' : size === 'medium' ? '5px' : '6px',
                  background: '#000000',
                  borderRadius: '50%',
                  position: 'absolute',
                  top: '50%',
                  left: '50%',
                  transform: 'translate(-50%, -50%)',
                  animation: isHovered ? 'eyeMove 0.5s ease-in-out' : 'none',
                  transition: 'all 0.3s ease'
                }}
              />
              {/* Lens shine */}
              <div
                style={{
                  width: '3px',
                  height: '3px',
                  background: 'rgba(255,255,255,0.8)',
                  borderRadius: '50%',
                  position: 'absolute',
                  top: '20%',
                  left: '25%'
                }}
              />
            </div>
          </div>
        </motion.div>
      </motion.div>
    </AnimatePresence>
  );
};

export default LearnMascot;