// Popup.js - Browser Extension Popup with Microsoft Learn Mascot Integration
class LearnMascotAssistant {
    constructor() {
        this.messages = {
            welcome: "Hi! I'm here to help you discover accessible Microsoft Learn content! Let me take notes for you!",
            search: "Let me help you find content that matches your accessibility needs! I'll jot down the best resources!",
            accessibility: "I'll check if this content meets WCAG 2.1 AA standards! Taking notes on accessibility features!",
            journey: "I can create a personalized learning path just for you! Let me write down your preferences!",
            working: "Let me search for the best content... 🔍 Taking notes on what I find!",
            success: "Great! I found some excellent accessible content for you! All documented in my notebook!",
            error: "Oops! Something went wrong. Let me try again! 🤔 Making a note to investigate..."
        };
        
        this.currentContext = 'welcome';
        this.isVisible = false;
        this.init();
    }
    
    init() {
        const mascotMini = document.getElementById('mascotMini');
        const mascotSpeech = document.getElementById('mascotSpeech');
        
        if (!mascotMini || !mascotSpeech) return;
        
        // Initial greeting after a short delay
        setTimeout(() => {
            this.showMessage('welcome');
        }, 1000);
        
        // Click handler for Learn Mascot
        mascotMini.addEventListener('click', () => {
            this.animate();
            this.showContextualMessage();
        });
        
        // Auto-hide speech bubble after 5 seconds
        this.autoHideTimeout = null;
        
        // Listen for form interactions to provide contextual help
        this.setupContextualHelp();
    }
    
    showMessage(messageKey, duration = 4000) {
        const mascotSpeech = document.getElementById('mascotSpeech');
        const speechContent = document.getElementById('speechContent');
        
        if (!mascotSpeech || !speechContent) return;
        
        const message = this.messages[messageKey] || messageKey;
        speechContent.textContent = message;
        
        mascotSpeech.style.display = 'block';
        this.isVisible = true;
        
        // Clear existing timeout
        if (this.autoHideTimeout) {
            clearTimeout(this.autoHideTimeout);
        }
        
        // Auto-hide after duration
        this.autoHideTimeout = setTimeout(() => {
            this.hideSpeech();
        }, duration);
    }
    
    hideSpeech() {
        const mascotSpeech = document.getElementById('mascotSpeech');
        if (mascotSpeech) {
            mascotSpeech.style.display = 'none';
            this.isVisible = false;
        }
    }
    
    animate() {
        const mascotMini = document.getElementById('mascotMini');
        if (!mascotMini) return;
        
        mascotMini.classList.add('mascot-animate');
        setTimeout(() => {
            mascotMini.classList.remove('mascot-animate');
        }, 600);
    }
    
    showContextualMessage() {
        // Determine current context based on active form elements
        const activeElement = document.activeElement;
        const mvpNameField = document.getElementById('mvpName');
        const accessibilityCheckboxes = document.querySelectorAll('input[name="accessibility"]:checked');
        const topicField = document.getElementById('topic');
        
        let contextMessage = this.messages.welcome;
        
        if (activeElement === mvpNameField || mvpNameField.value.trim()) {
            contextMessage = this.messages.search;
        } else if (accessibilityCheckboxes.length > 0) {
            contextMessage = this.messages.accessibility;
        } else if (activeElement === topicField || topicField.value.trim()) {
            contextMessage = this.messages.journey;
        }
        
        this.showMessage(contextMessage, 3000);
    }
    
    setupContextualHelp() {
        // Help for MVP name field
        const mvpNameField = document.getElementById('mvpName');
        if (mvpNameField) {
            mvpNameField.addEventListener('focus', () => {
                this.showMessage("Enter an MVP or author name to find their accessible content!", 3000);
            });
        }
        
        // Help for accessibility checkboxes
        const accessibilityCheckboxes = document.querySelectorAll('input[name="accessibility"]');
        accessibilityCheckboxes.forEach(checkbox => {
            checkbox.addEventListener('change', () => {
                if (document.querySelectorAll('input[name="accessibility"]:checked').length > 0) {
                    this.showMessage("Great! I'll prioritize content with these accessibility features!", 3000);
                }
            });
        });
        
        // Help for learning journey
        const topicField = document.getElementById('topic');
        if (topicField) {
            topicField.addEventListener('focus', () => {
                this.showMessage("Tell me what you want to learn and I'll create a personalized path!", 3000);
            });
        }
        
        // Help for buttons
        const discoverBtn = document.getElementById('discoverBtn');
        const accessibilityCheckBtn = document.getElementById('accessibilityCheckBtn');
        const createJourneyBtn = document.getElementById('createJourneyBtn');
        
        if (discoverBtn) {
            discoverBtn.addEventListener('click', () => {
                this.showMessage('working');
            });
        }
        
        if (accessibilityCheckBtn) {
            accessibilityCheckBtn.addEventListener('click', () => {
                this.showMessage("I'm checking this page for accessibility compliance...", 2000);
            });
        }
        
        if (createJourneyBtn) {
            createJourneyBtn.addEventListener('click', () => {
                this.showMessage("Creating your personalized learning journey... 🗺️", 3000);
            });
        }
    }
    
    updateContext(newContext) {
        this.currentContext = newContext;
    }
    
    celebrateSuccess() {
        this.animate();
        this.showMessage('success', 3000);
    }
    
    showError() {
        this.showMessage('error', 4000);
    }
}

// Content Discovery Functions
class ContentDiscovery {
    constructor() {
        this.mascot = new LearnMascotAssistant();
        this.setupEventListeners();
    }
    
    setupEventListeners() {
        // Discover Content button
        const discoverBtn = document.getElementById('discoverBtn');
        if (discoverBtn) {
            discoverBtn.addEventListener('click', () => this.discoverContent());
        }
        
        // Accessibility Check button
        const accessibilityCheckBtn = document.getElementById('accessibilityCheckBtn');
        if (accessibilityCheckBtn) {
            accessibilityCheckBtn.addEventListener('click', () => this.checkAccessibility());
        }
        
        // Create Journey button
        const createJourneyBtn = document.getElementById('createJourneyBtn');
        if (createJourneyBtn) {
            createJourneyBtn.addEventListener('click', () => this.createLearningJourney());
        }
    }
    
    async discoverContent() {
        const mvpName = document.getElementById('mvpName').value.trim();
        const productFilter = document.getElementById('productFilter').value;
        const language = document.getElementById('language').value;
        const accessibilityNeeds = Array.from(document.querySelectorAll('input[name="accessibility"]:checked'))
            .map(cb => cb.value);
        
        if (!mvpName) {
            this.showError('Please enter an MVP or author name to search for content.');
            return;
        }
        
        try {
            this.showLoading();
            
            // Simulate API call to content discovery service
            const response = await this.callContentAPI({
                mvpName,
                productFilter,
                language,
                accessibilityNeeds
            });
            
            this.displayResults(response);
            this.mascot.celebrateSuccess();
            
        } catch (error) {
            console.error('Content discovery error:', error);
            this.showError('Failed to discover content. Please try again.');
            this.mascot.showError();
        }
    }
    
    async checkAccessibility() {
        try {
            // Get current tab URL
            const tabs = await new Promise(resolve => {
                chrome.tabs.query({ active: true, currentWindow: true }, resolve);
            });
            
            if (!tabs[0]) {
                this.showError('Unable to access current tab.');
                return;
            }
            
            this.showLoading('Checking accessibility...');
            
            // Simulate accessibility check
            setTimeout(() => {
                const mockScore = Math.floor(Math.random() * 30) + 70; // 70-100
                this.displayAccessibilityResults({
                    score: mockScore,
                    url: tabs[0].url,
                    issues: [
                        'Alt text missing on 2 images',
                        'Color contrast ratio below 4.5:1 in 1 location'
                    ]
                });
                
                this.mascot.celebrateSuccess();
            }, 2000);
            
        } catch (error) {
            console.error('Accessibility check error:', error);
            this.showError('Failed to check accessibility. Please try again.');
            this.mascot.showError();
        }
    }
    
    async createLearningJourney() {
        const topic = document.getElementById('topic').value.trim();
        const currentLevel = document.getElementById('currentLevel').value;
        const learningStyle = document.getElementById('learningStyle').value;
        
        if (!topic) {
            this.showError('Please enter a learning topic to create your journey.');
            return;
        }
        
        try {
            this.showLoading('Creating your learning journey...');
            
            // Simulate learning journey creation
            setTimeout(() => {
                this.displayJourneyResults({
                    topic,
                    currentLevel,
                    learningStyle,
                    steps: [
                        'Fundamentals of ' + topic,
                        'Intermediate ' + topic + ' concepts',
                        'Advanced ' + topic + ' implementation',
                        'Real-world ' + topic + ' projects'
                    ]
                });
                
                this.mascot.celebrateSuccess();
            }, 3000);
            
        } catch (error) {
            console.error('Learning journey creation error:', error);
            this.showError('Failed to create learning journey. Please try again.');
            this.mascot.showError();
        }
    }
    
    async callContentAPI(params) {
        // Mock API call - in real implementation, this would call the MCP server
        return new Promise((resolve) => {
            setTimeout(() => {
                resolve({
                    content: [
                        {
                            title: `${params.mvpName}'s Azure Security Best Practices`,
                            type: 'Video',
                            accessibilityScore: 95,
                            language: params.language || 'en',
                            url: 'https://learn.microsoft.com/example1',
                            hasTranscripts: true,
                            hasCaptions: true
                        },
                        {
                            title: `${params.mvpName}'s PowerShell Automation Guide`,
                            type: 'Documentation',
                            accessibilityScore: 88,
                            language: params.language || 'en',
                            url: 'https://learn.microsoft.com/example2',
                            hasTranscripts: false,
                            hasCaptions: false
                        }
                    ]
                });
            }, 2000);
        });
    }
    
    showLoading(message = 'Searching for content...') {
        const resultsSection = document.getElementById('resultsSection');
        const resultsContent = document.getElementById('resultsContent');
        
        if (resultsSection && resultsContent) {
            resultsContent.innerHTML = `
                <div class="loading">
                    <div style="display: flex; align-items: center; gap: 8px;">
                        <div style="width: 16px; height: 16px; border: 2px solid rgba(255,255,255,0.3); border-top: 2px solid white; border-radius: 50%; animation: spin 1s linear infinite;"></div>
                        <span>${message}</span>
                    </div>
                </div>
            `;
            resultsSection.style.display = 'block';
        }
    }
    
    displayResults(response) {
        const resultsSection = document.getElementById('resultsSection');
        const resultsContent = document.getElementById('resultsContent');
        
        if (!resultsSection || !resultsContent || !response.content) return;
        
        let html = '<div class="results-list">';
        
        response.content.forEach(item => {
            const scoreClass = item.accessibilityScore >= 90 ? 'score-high' : 
                             item.accessibilityScore >= 70 ? 'score-medium' : 'score-low';
            
            html += `
                <div class="result-item">
                    <div class="result-title">${item.title}</div>
                    <div class="result-meta">
                        ${item.type} • ${item.language.toUpperCase()}
                        <span class="accessibility-score ${scoreClass}">
                            ♿ ${item.accessibilityScore}%
                        </span>
                    </div>
                    <div class="result-meta" style="margin-top: 4px; font-size: 9px;">
                        ${item.hasCaptions ? '📹 Captions' : ''} 
                        ${item.hasTranscripts ? '📝 Transcripts' : ''}
                    </div>
                </div>
            `;
        });
        
        html += '</div>';
        resultsContent.innerHTML = html;
        resultsSection.style.display = 'block';
    }
    
    displayAccessibilityResults(results) {
        const resultsSection = document.getElementById('resultsSection');
        const resultsContent = document.getElementById('resultsContent');
        
        if (!resultsSection || !resultsContent) return;
        
        const scoreClass = results.score >= 90 ? 'score-high' : 
                          results.score >= 70 ? 'score-medium' : 'score-low';
        
        const html = `
            <div class="accessibility-results">
                <div class="result-item">
                    <div class="result-title">Accessibility Assessment</div>
                    <div class="result-meta">
                        Overall Score: <span class="accessibility-score ${scoreClass}">♿ ${results.score}%</span>
                    </div>
                    ${results.issues.length > 0 ? `
                        <div style="margin-top: 8px; font-size: 10px;">
                            <strong>Issues found:</strong>
                            <ul style="margin: 4px 0; padding-left: 16px;">
                                ${results.issues.map(issue => `<li>${issue}</li>`).join('')}
                            </ul>
                        </div>
                    ` : '<div style="margin-top: 4px; color: #107c10;">✅ No issues found!</div>'}
                </div>
            </div>
        `;
        
        resultsContent.innerHTML = html;
        resultsSection.style.display = 'block';
    }
    
    displayJourneyResults(journey) {
        const resultsSection = document.getElementById('resultsSection');
        const resultsContent = document.getElementById('resultsContent');
        
        if (!resultsSection || !resultsContent) return;
        
        const html = `
            <div class="journey-results">
                <div class="result-item">
                    <div class="result-title">🗺️ Learning Journey: ${journey.topic}</div>
                    <div class="result-meta">
                        Level: ${journey.currentLevel} • Style: ${journey.learningStyle}
                    </div>
                    <div style="margin-top: 8px;">
                        <strong>Recommended Steps:</strong>
                        <ol style="margin: 4px 0; padding-left: 20px; font-size: 10px;">
                            ${journey.steps.map(step => `<li style="margin: 2px 0;">${step}</li>`).join('')}
                        </ol>
                    </div>
                </div>
            </div>
        `;
        
        resultsContent.innerHTML = html;
        resultsSection.style.display = 'block';
    }
    
    showError(message) {
        const resultsSection = document.getElementById('resultsSection');
        const resultsContent = document.getElementById('resultsContent');
        
        if (resultsSection && resultsContent) {
            resultsContent.innerHTML = `<div class="error">❌ ${message}</div>`;
            resultsSection.style.display = 'block';
        }
    }
}

// Initialize when DOM is loaded
document.addEventListener('DOMContentLoaded', () => {
    new ContentDiscovery();
});

// Add CSS for spin animation
const style = document.createElement('style');
style.textContent = `
    @keyframes spin {
        0% { transform: rotate(0deg); }
        100% { transform: rotate(360deg); }
    }
`;
document.head.appendChild(style);