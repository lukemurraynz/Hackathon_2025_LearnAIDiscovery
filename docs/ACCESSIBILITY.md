# Accessibility Compliance Guide

This guide outlines the accessibility standards and implementation details for the Microsoft Learn AI Discovery system, ensuring compliance with WCAG 2.1 AA standards and inclusive design principles.

## Overview

The Microsoft Learn AI Discovery system is designed with accessibility as a core principle, not an afterthought. Our goal is to create an inclusive learning environment that serves all users, regardless of their abilities, disabilities, or assistive technology needs.

## Accessibility Standards

### WCAG 2.1 AA Compliance

We adhere to the Web Content Accessibility Guidelines (WCAG) 2.1 Level AA standards across all components:

#### 1. Perceivable
- **Text Alternatives**: All images have descriptive alt text
- **Captions and Transcripts**: All video content includes captions and transcripts
- **Color Contrast**: Minimum 4.5:1 contrast ratio for normal text, 3:1 for large text
- **Resizable Text**: Text can be resized up to 200% without loss of functionality
- **Sensory Characteristics**: Instructions don't rely solely on sensory characteristics

#### 2. Operable
- **Keyboard Accessible**: All functionality available via keyboard
- **No Seizures**: No content that causes seizures or physical reactions
- **Enough Time**: Users have enough time to read content
- **Navigation**: Multiple ways to find content within the system
- **Focus Management**: Visible focus indicators and logical tab order

#### 3. Understandable
- **Readable**: Content is readable and understandable
- **Predictable**: Web pages appear and operate in predictable ways
- **Input Assistance**: Users are helped to avoid and correct mistakes

#### 4. Robust
- **Compatible**: Content can be interpreted by assistive technologies
- **Valid Code**: Markup validates correctly
- **Name, Role, Value**: All UI components have appropriate names, roles, and values

## Implementation Details

### Frontend Accessibility

#### Semantic HTML
```html
<!-- Use proper heading hierarchy -->
<h1>Microsoft Learn AI Discovery</h1>
<h2>Content Discovery</h2>
<h3>Search Results</h3>

<!-- Use semantic elements -->
<nav aria-label="Main navigation">
  <ul>
    <li><a href="#search">Search</a></li>
    <li><a href="#results">Results</a></li>
  </ul>
</nav>

<main id="main-content">
  <section aria-labelledby="search-heading">
    <h2 id="search-heading">Content Search</h2>
    <!-- Search functionality -->
  </section>
</main>
```

#### ARIA Labels and Roles
```html
<!-- Descriptive labels for screen readers -->
<input 
  type="search" 
  id="content-search"
  aria-label="Search Microsoft Learn content"
  aria-describedby="search-help"
/>
<div id="search-help">
  Search for content by MVP name, product, or topic
</div>

<!-- Live regions for dynamic content -->
<div aria-live="polite" aria-atomic="true" id="search-status">
  <!-- Status updates appear here -->
</div>

<!-- Complex widgets -->
<div role="listbox" aria-label="Content suggestions">
  <div role="option" aria-selected="false">Azure DevOps</div>
  <div role="option" aria-selected="true">Microsoft 365</div>
</div>
```

#### Focus Management
```typescript
// Focus management for single-page applications
import { useEffect, useRef } from 'react';

function SearchResults({ results }: { results: any[] }) {
  const headingRef = useRef<HTMLHeadingElement>(null);

  useEffect(() => {
    // Move focus to results heading when results load
    if (results.length > 0 && headingRef.current) {
      headingRef.current.focus();
    }
  }, [results]);

  return (
    <section>
      <h2 ref={headingRef} tabIndex={-1}>
        Search Results ({results.length} found)
      </h2>
      {/* Results content */}
    </section>
  );
}
```

#### Color and Contrast
```css
/* High contrast color scheme */
:root {
  --primary-color: #0078d4;
  --primary-text: #323130;
  --secondary-text: #605e5c;
  --background: #ffffff;
  --border: #8a8886;
  
  /* Ensure 4.5:1 contrast ratio */
  --link-color: #005a9f; /* High contrast blue */
  --error-color: #a4262c; /* High contrast red */
  --success-color: #107c10; /* High contrast green */
}

/* High contrast mode support */
@media (prefers-contrast: high) {
  :root {
    --primary-color: #000000;
    --primary-text: #000000;
    --background: #ffffff;
    --border: #000000;
  }
}

/* Focus indicators */
*:focus {
  outline: 2px solid var(--primary-color);
  outline-offset: 2px;
}

/* Skip link */
.skip-link {
  position: absolute;
  top: -40px;
  left: 6px;
  background: var(--primary-color);
  color: white;
  padding: 8px;
  text-decoration: none;
  z-index: 1000;
}

.skip-link:focus {
  top: 6px;
}
```

### Content Accessibility

#### Video and Audio Content
```typescript
interface AccessibleVideoProps {
  src: string;
  title: string;
  transcript?: string;
  captions?: string;
  audioDescription?: string;
}

function AccessibleVideo({ 
  src, 
  title, 
  transcript, 
  captions, 
  audioDescription 
}: AccessibleVideoProps) {
  return (
    <div className="video-container">
      <video 
        controls
        aria-label={title}
        crossOrigin="anonymous"
      >
        <source src={src} type="video/mp4" />
        {captions && (
          <track 
            kind="captions" 
            src={captions} 
            srcLang="en" 
            label="English captions" 
            default 
          />
        )}
        {audioDescription && (
          <track 
            kind="descriptions" 
            src={audioDescription} 
            srcLang="en" 
            label="Audio descriptions" 
          />
        )}
        <p>
          Your browser doesn't support HTML5 video. 
          <a href={src}>Download the video</a> instead.
        </p>
      </video>
      
      {transcript && (
        <details className="transcript">
          <summary>Video Transcript</summary>
          <div dangerouslySetInnerHTML={{ __html: transcript }} />
        </details>
      )}
    </div>
  );
}
```

#### Dynamic Content and Loading States
```typescript
function LoadingSpinner({ message = "Loading..." }: { message?: string }) {
  return (
    <div role="status" aria-live="polite">
      <div 
        className="spinner" 
        aria-hidden="true"
        role="img"
        aria-label="Loading"
      ></div>
      <span className="sr-only">{message}</span>
    </div>
  );
}

function ErrorMessage({ error }: { error: string }) {
  return (
    <div 
      role="alert" 
      aria-live="assertive"
      className="error-message"
    >
      <h3>Error</h3>
      <p>{error}</p>
    </div>
  );
}
```

### Browser Extension Accessibility

#### Popup Interface
```html
<!-- Accessible popup structure -->
<div role="application" aria-label="Microsoft Learn Discovery">
  <header>
    <h1 id="popup-title">Content Discovery</h1>
  </header>
  
  <main aria-labelledby="popup-title">
    <form role="search">
      <label for="mvp-search">MVP Name:</label>
      <input 
        type="text" 
        id="mvp-search"
        autocomplete="name"
        aria-describedby="mvp-help"
      />
      <div id="mvp-help">
        Enter the name of a Microsoft MVP to find their content
      </div>
      
      <button type="submit" aria-describedby="search-help">
        Search Content
      </button>
      <div id="search-help">
        Press Enter or click to search for content
      </div>
    </form>
    
    <section aria-live="polite" id="results">
      <!-- Results will be inserted here -->
    </section>
  </main>
</div>
```

#### Keyboard Navigation
```typescript
// Handle keyboard navigation in extension popup
document.addEventListener('keydown', (event) => {
  if (event.key === 'Escape') {
    // Close popup or return to previous view
    window.close();
  }
  
  if (event.key === 'Tab') {
    // Ensure tab navigation stays within popup
    trapFocus(event);
  }
});

function trapFocus(event: KeyboardEvent) {
  const focusableElements = document.querySelectorAll(
    'button, [href], input, select, textarea, [tabindex]:not([tabindex="-1"])'
  );
  
  const firstElement = focusableElements[0] as HTMLElement;
  const lastElement = focusableElements[focusableElements.length - 1] as HTMLElement;
  
  if (event.shiftKey && document.activeElement === firstElement) {
    lastElement.focus();
    event.preventDefault();
  } else if (!event.shiftKey && document.activeElement === lastElement) {
    firstElement.focus();
    event.preventDefault();
  }
}
```

## Assistive Technology Support

### Screen Reader Compatibility

#### Tested with:
- **NVDA** (Windows) - Primary testing
- **JAWS** (Windows) - Secondary testing
- **VoiceOver** (macOS/iOS) - Mobile and desktop testing
- **TalkBack** (Android) - Mobile testing

#### Screen Reader Optimizations:
```typescript
// Provide screen reader specific content
function ScreenReaderContent({ children }: { children: React.ReactNode }) {
  return (
    <span className="sr-only">
      {children}
    </span>
  );
}

// Example usage
<button>
  <span aria-hidden="true">🔍</span>
  <ScreenReaderContent>Search for content</ScreenReaderContent>
  Search
</button>
```

### Keyboard Navigation Support

#### Navigation Patterns:
- **Tab**: Move to next focusable element
- **Shift+Tab**: Move to previous focusable element
- **Enter/Space**: Activate buttons and links
- **Arrow Keys**: Navigate within lists and menus
- **Escape**: Close modals and return to previous context
- **Home/End**: Move to first/last item in lists

#### Implementation:
```typescript
function KeyboardNavigableList({ items }: { items: any[] }) {
  const [activeIndex, setActiveIndex] = useState(0);
  const listRef = useRef<HTMLUListElement>(null);

  const handleKeyDown = (event: KeyboardEvent) => {
    switch (event.key) {
      case 'ArrowDown':
        event.preventDefault();
        setActiveIndex((prev) => 
          prev < items.length - 1 ? prev + 1 : 0
        );
        break;
      case 'ArrowUp':
        event.preventDefault();
        setActiveIndex((prev) => 
          prev > 0 ? prev - 1 : items.length - 1
        );
        break;
      case 'Home':
        event.preventDefault();
        setActiveIndex(0);
        break;
      case 'End':
        event.preventDefault();
        setActiveIndex(items.length - 1);
        break;
    }
  };

  return (
    <ul 
      ref={listRef}
      role="listbox"
      aria-activedescendant={`item-${activeIndex}`}
      onKeyDown={handleKeyDown}
      tabIndex={0}
    >
      {items.map((item, index) => (
        <li
          key={item.id}
          id={`item-${index}`}
          role="option"
          aria-selected={index === activeIndex}
          className={index === activeIndex ? 'active' : ''}
        >
          {item.title}
        </li>
      ))}
    </ul>
  );
}
```

## Testing and Validation

### Automated Testing

#### axe-core Integration:
```typescript
import { toHaveNoViolations } from 'jest-axe';
import { axe } from 'jest-axe';

expect.extend(toHaveNoViolations);

test('should not have accessibility violations', async () => {
  const { container } = render(<ContentDiscoveryForm />);
  const results = await axe(container);
  expect(results).toHaveNoViolations();
});
```

#### Lighthouse CI:
```yaml
# .github/workflows/accessibility.yml
name: Accessibility Tests
on: [push, pull_request]

jobs:
  accessibility:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v3
      - name: Run Lighthouse CI
        uses: treosh/lighthouse-ci-action@v9
        with:
          configPath: './lighthouserc.json'
          uploadArtifacts: true
```

```json
// lighthouserc.json
{
  "ci": {
    "collect": {
      "url": ["http://localhost:3000"],
      "numberOfRuns": 3
    },
    "assert": {
      "assertions": {
        "categories:accessibility": ["error", {"minScore": 0.9}],
        "categories:best-practices": ["error", {"minScore": 0.9}]
      }
    }
  }
}
```

### Manual Testing Checklist

#### Keyboard Navigation:
- [ ] All interactive elements are focusable
- [ ] Tab order is logical and intuitive
- [ ] Focus indicators are visible
- [ ] No keyboard traps
- [ ] Skip links work properly

#### Screen Reader Testing:
- [ ] All content is announced properly
- [ ] Headings create logical document structure
- [ ] Forms have appropriate labels
- [ ] Error messages are announced
- [ ] Dynamic content updates are announced

#### Visual Testing:
- [ ] Text contrast meets WCAG AA standards
- [ ] Content is readable at 200% zoom
- [ ] High contrast mode works properly
- [ ] No information conveyed by color alone
- [ ] Focus indicators are visible

#### Motor Accessibility:
- [ ] Click targets are at least 44x44 pixels
- [ ] Drag and drop has keyboard alternatives
- [ ] Time limits can be extended or disabled
- [ ] No excessive motion or animations

## Internationalization and Localization

### Language Support
```typescript
// i18n configuration with accessibility considerations
import i18n from 'i18next';
import { initReactI18next } from 'react-i18next';

i18n
  .use(initReactI18next)
  .init({
    resources: {
      en: {
        translation: {
          "search.label": "Search for content",
          "search.placeholder": "Enter MVP name or topic",
          "search.help": "Use this field to search for Microsoft Learn content",
          "loading": "Loading search results",
          "error.network": "Unable to connect to server. Please try again.",
          "results.count": "{{count}} results found",
          // Accessibility-specific translations
          "a11y.skipToMain": "Skip to main content",
          "a11y.loading": "Content is loading",
          "a11y.searchResults": "Search results updated"
        }
      },
      es: {
        translation: {
          "search.label": "Buscar contenido",
          "search.placeholder": "Ingrese nombre de MVP o tema",
          "search.help": "Use este campo para buscar contenido de Microsoft Learn",
          "loading": "Cargando resultados de búsqueda",
          "error.network": "No se puede conectar al servidor. Inténtelo de nuevo.",
          "results.count": "{{count}} resultados encontrados",
          "a11y.skipToMain": "Saltar al contenido principal",
          "a11y.loading": "El contenido se está cargando",
          "a11y.searchResults": "Resultados de búsqueda actualizados"
        }
      }
    },
    lng: 'en',
    fallbackLng: 'en',
    interpolation: {
      escapeValue: false
    }
  });
```

### RTL Language Support
```css
/* RTL language support */
[dir="rtl"] {
  text-align: right;
}

[dir="rtl"] .search-form {
  flex-direction: row-reverse;
}

[dir="rtl"] .navigation {
  margin-right: 0;
  margin-left: auto;
}

/* Logical properties for better RTL support */
.content-item {
  margin-inline-start: 1rem;
  padding-inline-end: 0.5rem;
  border-inline-start: 2px solid var(--primary-color);
}
```

## Accessibility Statement

We are committed to ensuring that the Microsoft Learn AI Discovery system is accessible to people with disabilities. We continually improve the user experience for everyone and apply the relevant accessibility standards.

### Conformance Status
This system is partially conformant with WCAG 2.1 Level AA. We are actively working to achieve full conformance.

### Feedback
We welcome feedback on the accessibility of this system. Please contact us if you encounter accessibility barriers:

- **Email**: accessibility@example.com
- **GitHub Issues**: [Repository Issues](https://github.com/your-repo/issues)
- **Phone**: +1 (555) 123-4567

### Assessment Date
This accessibility statement was last updated on [Current Date]. The system was last reviewed for accessibility compliance on [Assessment Date].

## Continuous Improvement

We are committed to ongoing accessibility improvements:

1. **Regular Audits**: Quarterly accessibility assessments
2. **User Testing**: Semi-annual testing with users who have disabilities
3. **Training**: Ongoing accessibility training for development team
4. **Technology Updates**: Regular updates to assistive technology support
5. **Community Feedback**: Active monitoring and response to accessibility feedback

Our goal is to make Microsoft Learn content discovery truly inclusive and accessible to all learners, regardless of their abilities or disabilities.