import React from 'react';
import { useLocation, useNavigate } from 'react-router-dom';
import { 
  Button, 
  Avatar, 
  Menu, 
  MenuTrigger, 
  MenuPopover, 
  MenuList, 
  MenuItem,
  Toolbar,
  ToolbarGroup,
  ToolbarButton,
  ToolbarDivider
} from '@fluentui/react-components';
import { 
  Search24Regular, 
  Accessibility24Regular, 
  LearningApp24Regular,
  WeatherMoon24Regular,
  WeatherSunny24Regular 
} from '@fluentui/react-icons';

interface HeaderProps {
  onPageChange: (page: string) => void;
  currentPage: string;
  isDarkMode: boolean;
  onThemeToggle: () => void;
}

const Header: React.FC<HeaderProps> = ({ 
  onPageChange, 
  currentPage, 
  isDarkMode, 
  onThemeToggle 
}) => {
  const location = useLocation();
  const navigate = useNavigate();

  const navigationItems = [
    { key: 'search', label: 'Content Discovery', icon: Search24Regular, path: '/search' },
    { key: 'accessibility', label: 'Accessibility Check', icon: Accessibility24Regular, path: '/accessibility' },
    { key: 'journey', label: 'Learning Journey', icon: LearningApp24Regular, path: '/journey' }
  ];

  return (
    <header 
      role="banner" 
      style={{
        background: 'linear-gradient(135deg, #0078d4 0%, #106ebe 100%)',
        color: 'white',
        padding: '12px 24px',
        boxShadow: '0 2px 8px rgba(0, 120, 212, 0.3)',
        position: 'sticky',
        top: 0,
        zIndex: 100
      }}
    >
      <Toolbar aria-label="Main navigation">
        <ToolbarGroup>
          {/* Logo and Title */}
          <div style={{ display: 'flex', alignItems: 'center', gap: '12px', marginRight: '24px' }}>
            <div style={{ 
              fontSize: '24px',
              background: 'rgba(255, 255, 255, 0.2)',
              borderRadius: '8px',
              padding: '8px',
              display: 'flex',
              alignItems: 'center',
              justifyContent: 'center'
            }}>
              🔍
            </div>
            <div>
              <h1 style={{ 
                margin: 0, 
                fontSize: '18px', 
                fontWeight: 600 
              }}>
                Microsoft Learn AI Discovery
              </h1>
              <p style={{ 
                margin: 0, 
                fontSize: '12px', 
                opacity: 0.9 
              }}>
                Intelligent content discovery with accessibility support
              </p>
            </div>
          </div>
        </ToolbarGroup>

        <ToolbarGroup>
          {/* Navigation Items */}
          {navigationItems.map((item) => {
            const Icon = item.icon;
            const isActive = location.pathname === item.path || 
                           (location.pathname === '/' && item.key === 'search');
            
            return (
              <ToolbarButton
                key={item.key}
                appearance={isActive ? 'primary' : 'subtle'}
                icon={<Icon />}
                onClick={() => {
                  onPageChange(item.key);
                  navigate(item.path);
                }}
                style={{
                  color: 'white',
                  background: isActive ? 'rgba(255, 255, 255, 0.2)' : 'transparent',
                  border: 'none',
                  fontSize: '12px'
                }}
                aria-label={item.label}
                title={item.label}
              >
                {item.label}
              </ToolbarButton>
            );
          })}
        </ToolbarGroup>

        <ToolbarGroup>
          <ToolbarDivider style={{ borderColor: 'rgba(255, 255, 255, 0.2)' }} />
          
          {/* Theme Toggle */}
          <ToolbarButton
            icon={isDarkMode ? <WeatherSunny24Regular /> : <WeatherMoon24Regular />}
            onClick={onThemeToggle}
            appearance="subtle"
            style={{ color: 'white' }}
            aria-label={`Switch to ${isDarkMode ? 'light' : 'dark'} theme`}
            title={`Switch to ${isDarkMode ? 'light' : 'dark'} theme`}
          />

          {/* User Menu */}
          <Menu>
            <MenuTrigger disableButtonEnhancement>
              <ToolbarButton
                appearance="subtle"
                style={{ color: 'white' }}
                aria-label="User menu"
              >
                <Avatar 
                  name="User"
                  size={24}
                  style={{ background: 'rgba(255, 255, 255, 0.2)' }}
                />
              </ToolbarButton>
            </MenuTrigger>
            <MenuPopover>
              <MenuList>
                <MenuItem>Settings</MenuItem>
                <MenuItem>Language Preferences</MenuItem>
                <MenuItem>Accessibility Options</MenuItem>
                <MenuItem>Help & Support</MenuItem>
              </MenuList>
            </MenuPopover>
          </Menu>
        </ToolbarGroup>
      </Toolbar>
    </header>
  );
};

export default Header;