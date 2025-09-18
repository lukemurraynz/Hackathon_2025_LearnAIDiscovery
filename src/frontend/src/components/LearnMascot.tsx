import React, { useState, useEffect } from 'react';
import { motion, AnimatePresence, Variants, useReducedMotion } from 'framer-motion';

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
  const prefersReducedMotion = useReducedMotion();
  const [isInteracting, setIsInteracting] = useState(false); // hover or focus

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
      transition: {
        type: 'spring',
        stiffness: 260,
        damping: 20,
        // spring transitions don't use duration typically; keep for lenience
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
          onHoverStart={() => setIsInteracting(true)}
          onHoverEnd={() => setIsInteracting(false)}
          role="button"
          tabIndex={0}
          aria-label="Microsoft Learn Mascot assistant - Click for help"
          onKeyDown={(e) => {
            if (e.key === 'Enter' || e.key === ' ') {
              handleMascotClick();
            }
          }}
          onFocus={() => setIsInteracting(true)}
          onBlur={() => setIsInteracting(false)}
        >
          {/* Microsoft Learn Mascot body - Modern minimalist design */}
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
            {/* Main body - clean white rounded rectangle */}
            <div
              style={{
                position: 'absolute',
                left: '25%',
                top: '35%',
                width: '50%',
                height: '50%',
                background: 'linear-gradient(145deg, #ffffff, #f5f5f5)',
                borderRadius: size === 'small' ? '12px' : size === 'medium' ? '15px' : '18px',
                boxShadow: '0 6px 20px rgba(0,0,0,0.1), 0 2px 6px rgba(0,0,0,0.08)',
                border: '1px solid #e8e8e8',
                zIndex: 2
              }}
            />
            
            {/* LEFT ARM (waves on hover/focus) */}
            <motion.div
              aria-hidden
              style={{
                position: 'absolute',
                left: '8%',
                top: '50%',
                width: '16%',
                height: '10%',
                transformOrigin: 'right center',
                zIndex: 1
              }}
              initial={{ rotate: -20 }}
              animate={
                prefersReducedMotion
                  ? { rotate: -20 }
                  : isInteracting
                    ? { rotate: [-15, -40, -15] }
                    : { rotate: -20 }
              }
              transition={
                prefersReducedMotion
                  ? { duration: 0 }
                  : isInteracting
                    ? { duration: 1.6, repeat: Infinity, ease: 'easeInOut' }
                    : { duration: 0.2 }
              }
            >
              {/* upper arm line */}
              <div
                style={{
                  position: 'absolute',
                  left: 0,
                  top: '50%',
                  width: '100%',
                  height: '3px',
                  background: 'linear-gradient(to right, #666666, #888888)',
                  borderRadius: '2px',
                  transform: 'translateY(-50%)'
                }}
              />
              {/* hand (waving) */}
              <motion.div
                style={{
                  position: 'absolute',
                  right: '-3%',
                  top: '50%',
                  width: '10%',
                  height: '10%',
                  background: 'radial-gradient(circle at 30% 30%, #9aa0a6, #6b7280)',
                  borderRadius: '50%',
                  boxShadow: '0 1px 2px rgba(0,0,0,0.25)'
                }}
                initial={{ rotate: 0 }}
                animate={
                  prefersReducedMotion
                    ? { rotate: 0 }
                    : isInteracting
                      ? { rotate: [0, 20, 0, -10, 0] }
                      : { rotate: 0 }
                }
                transition={
                  prefersReducedMotion
                    ? { duration: 0 }
                    : isInteracting
                      ? { duration: 1.6, repeat: Infinity, ease: 'easeInOut', delay: 0.1 }
                      : { duration: 0.2 }
                }
              />
            </motion.div>
            <div
              style={{
                position: 'absolute',
                right: '8%',
                top: '50%',
                width: '15%',
                height: '3px',
                background: 'linear-gradient(to left, #666666, #888888)',
                borderRadius: '2px',
                transform: 'rotate(20deg)',
                transformOrigin: 'left center',
                zIndex: 1
              }}
            />

            {/* Legs - simple gray sticks */}
            <div
              style={{
                position: 'absolute',
                left: '35%',
                top: '82%',
                width: '3px',
                height: '12%',
                background: 'linear-gradient(to bottom, #666666, #888888)',
                borderRadius: '2px',
                zIndex: 1
              }}
            />
            <div
              style={{
                position: 'absolute',
                right: '35%',
                top: '82%',
                width: '3px',
                height: '12%',
                background: 'linear-gradient(to bottom, #666666, #888888)',
                borderRadius: '2px',
                zIndex: 1
              }}
            />

            {/* Feet - small blue/teal blocks */}
            <div
              style={{
                position: 'absolute',
                left: '30%',
                bottom: '3%',
                width: '8%',
                height: '6%',
                background: 'linear-gradient(135deg, #00BCF2, #0078d4)',
                borderRadius: '3px',
                boxShadow: '0 2px 4px rgba(0,0,0,0.2)',
                zIndex: 2
              }}
            />
            <div
              style={{
                position: 'absolute',
                right: '30%',
                bottom: '3%',
                width: '8%',
                height: '6%',
                background: 'linear-gradient(135deg, #00BCF2, #0078d4)',
                borderRadius: '3px',
                boxShadow: '0 2px 4px rgba(0,0,0,0.2)',
                zIndex: 2
              }}
            />

            {/* Messenger bag strap (goes across body from left shoulder to right side) */}
            <div
              aria-hidden
              style={{
                position: 'absolute',
                left: '20%',
                top: '35%',
                width: '60%',
                height: '3px',
                background: 'linear-gradient(to right, #654321, #3D2914, #654321)',
                borderRadius: '2px',
                transform: 'rotate(12deg)',
                transformOrigin: 'left center',
                zIndex: 1
              }}
            />
            
            {/* Brown messenger bag (positioned on right side behind arm) */}
            <div
              aria-hidden
              style={{
                position: 'absolute',
                right: '2%',
                top: '50%',
                width: '18%',
                height: '25%',
                background: 'linear-gradient(135deg, #8B4513, #A0522D)',
                borderRadius: '6px 6px 8px 8px',
                boxShadow: '0 4px 10px rgba(0,0,0,0.2)',
                border: '1px solid #654321',
                transform: 'rotate(5deg)',
                transformOrigin: 'center',
                zIndex: 1
              }}
            />
            
            {/* Messenger bag flap */}
            <div
              aria-hidden
              style={{
                position: 'absolute',
                right: '4%',
                top: '52%',
                width: '14%',
                height: '10%',
                background: 'linear-gradient(135deg, #A0522D, #8B4513)',
                borderRadius: '4px 4px 0 0',
                border: '1px solid #654321',
                transform: 'rotate(5deg)',
                zIndex: 2
              }}
            />
            
            {/* Bag buckle/clasp */}
            <div
              aria-hidden
              style={{
                position: 'absolute',
                right: '8%',
                top: '58%',
                width: '4%',
                height: '3%',
                background: 'linear-gradient(135deg, #DAA520, #B8860B)',
                borderRadius: '1px',
                border: '1px solid #8B7355',
                transform: 'rotate(5deg)',
                zIndex: 3
              }}
            />
            
            {/* Connection point where strap meets bag */}
            <div
              aria-hidden
              style={{
                position: 'absolute',
                right: '18%',
                top: '48%',
                width: '4px',
                height: '4px',
                background: '#3D2914',
                borderRadius: '50%',
                zIndex: 2
              }}
            />
            {/* Left hand waving animation - no longer holding pen, replaced with messenger bag on right */}
          </div>
          
          {/* Round glasses - key feature of the new design */}
          <div 
            style={{ 
              position: 'absolute',
              top: '15%',
              left: '25%',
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
                background: 'rgba(255,255,255,0.1)',
                borderRadius: '50%',
                border: '3px solid #00A86B',
                position: 'relative',
                boxShadow: '0 2px 4px rgba(0,0,0,0.2)'
              }}
            >
              {/* Eye inside glasses */}
              <div
                style={{
                  width: size === 'small' ? '6px' : size === 'medium' ? '7px' : '8px',
                  height: size === 'small' ? '6px' : size === 'medium' ? '7px' : '8px',
                  background: 'radial-gradient(circle at 30% 30%, #1a1a1a, #000000)',
                  borderRadius: '50%',
                  position: 'absolute',
                  top: '50%',
                  left: '50%',
                  transform: 'translate(-50%, -50%)',
                  animation: isAnimating ? 'eyeMove 0.5s ease-in-out' : 'none',
                  transition: 'all 0.3s ease'
                }}
              />
              {/* Eye shine */}
              <div
                style={{
                  width: '2px',
                  height: '2px',
                  background: 'white',
                  borderRadius: '50%',
                  position: 'absolute',
                  top: '35%',
                  left: '40%',
                  opacity: 0.9
                }}
              />
            </div>

            {/* Glasses bridge */}
            <div
              style={{
                width: size === 'small' ? '4px' : size === 'medium' ? '5px' : '6px',
                height: '2px',
                background: '#00A86B',
                borderRadius: '1px'
              }}
            />

            {/* Right lens */}
            <div
              style={{
                width: size === 'small' ? '14px' : size === 'medium' ? '16px' : '18px',
                height: size === 'small' ? '14px' : size === 'medium' ? '16px' : '18px',
                background: 'rgba(255,255,255,0.1)',
                borderRadius: '50%',
                border: '3px solid #00A86B',
                position: 'relative',
                boxShadow: '0 2px 4px rgba(0,0,0,0.2)'
              }}
            >
              {/* Eye inside glasses */}
              <div
                style={{
                  width: size === 'small' ? '6px' : size === 'medium' ? '7px' : '8px',
                  height: size === 'small' ? '6px' : size === 'medium' ? '7px' : '8px',
                  background: 'radial-gradient(circle at 30% 30%, #1a1a1a, #000000)',
                  borderRadius: '50%',
                  position: 'absolute',
                  top: '50%',
                  left: '50%',
                  transform: 'translate(-50%, -50%)',
                  animation: isAnimating ? 'eyeMove 0.5s ease-in-out' : 'none',
                  transition: 'all 0.3s ease'
                }}
              />
              {/* Eye shine */}
              <div
                style={{
                  width: '2px',
                  height: '2px',
                  background: 'white',
                  borderRadius: '50%',
                  position: 'absolute',
                  top: '35%',
                  left: '40%',
                  opacity: 0.9
                }}
              />
            </div>
          </div>

          {/* Simple smile */}
          <div
            style={{
              position: 'absolute',
              top: '55%',
              left: '47%',
              width: size === 'small' ? '6px' : size === 'medium' ? '8px' : '10px',
              height: size === 'small' ? '3px' : size === 'medium' ? '4px' : '5px',
              border: '2px solid #666666',
              borderTop: 'none',
              borderRadius: '0 0 50px 50px',
              zIndex: 5
            }}
          />
        </motion.div>
      </motion.div>
    </AnimatePresence>
  );
};

export default LearnMascot;