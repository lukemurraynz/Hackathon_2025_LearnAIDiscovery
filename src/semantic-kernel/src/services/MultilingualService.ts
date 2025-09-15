export interface TranslationResult {
  originalText: string;
  translatedText: string;
  sourceLanguage: string;
  targetLanguage: string;
  confidence: number;
  culturalAdaptations: string[];
  alternativeTranslations: string[];
}

export interface CulturalAdaptation {
  region: string;
  culture: string;
  adaptations: {
    examples: string[];
    terminology: { [key: string]: string };
    dateFormat: string;
    numberFormat: string;
    currencyFormat: string;
    addressFormat: string;
    phoneFormat: string;
    culturalNorms: string[];
    businessPractices: string[];
    legalConsiderations: string[];
  };
}

export interface MultilingualContent {
  id: string;
  originalLanguage: string;
  content: { [languageCode: string]: any };
  culturalAdaptations: { [regionCode: string]: CulturalAdaptation };
  lastUpdated: Date;
  qualityScore: { [languageCode: string]: number };
  reviewStatus: { [languageCode: string]: 'pending' | 'approved' | 'needs_revision' };
}

export class MultilingualService {
  private readonly supportedLanguages = [
    { code: 'en', name: 'English', nativeName: 'English', rtl: false },
    { code: 'es', name: 'Spanish', nativeName: 'Español', rtl: false },
    { code: 'fr', name: 'French', nativeName: 'Français', rtl: false },
    { code: 'de', name: 'German', nativeName: 'Deutsch', rtl: false },
    { code: 'ja', name: 'Japanese', nativeName: '日本語', rtl: false },
    { code: 'pt', name: 'Portuguese', nativeName: 'Português', rtl: false },
    { code: 'zh', name: 'Chinese (Simplified)', nativeName: '简体中文', rtl: false },
    { code: 'hi', name: 'Hindi', nativeName: 'हिन्दी', rtl: false },
    { code: 'ar', name: 'Arabic', nativeName: 'العربية', rtl: true },
    { code: 'ko', name: 'Korean', nativeName: '한국어', rtl: false },
    { code: 'it', name: 'Italian', nativeName: 'Italiano', rtl: false },
    { code: 'nl', name: 'Dutch', nativeName: 'Nederlands', rtl: false },
    { code: 'ru', name: 'Russian', nativeName: 'Русский', rtl: false },
    { code: 'pl', name: 'Polish', nativeName: 'Polski', rtl: false }
  ];

  private readonly culturalRegions = {
    'en-US': { currency: 'USD', dateFormat: 'MM/DD/YYYY', region: 'North America' },
    'en-GB': { currency: 'GBP', dateFormat: 'DD/MM/YYYY', region: 'Europe' },
    'en-AU': { currency: 'AUD', dateFormat: 'DD/MM/YYYY', region: 'Asia Pacific' },
    'es-ES': { currency: 'EUR', dateFormat: 'DD/MM/YYYY', region: 'Europe' },
    'es-MX': { currency: 'MXN', dateFormat: 'DD/MM/YYYY', region: 'Latin America' },
    'fr-FR': { currency: 'EUR', dateFormat: 'DD/MM/YYYY', region: 'Europe' },
    'fr-CA': { currency: 'CAD', dateFormat: 'YYYY-MM-DD', region: 'North America' },
    'de-DE': { currency: 'EUR', dateFormat: 'DD.MM.YYYY', region: 'Europe' },
    'ja-JP': { currency: 'JPY', dateFormat: 'YYYY/MM/DD', region: 'Asia Pacific' },
    'zh-CN': { currency: 'CNY', dateFormat: 'YYYY-MM-DD', region: 'Asia Pacific' },
    'pt-BR': { currency: 'BRL', dateFormat: 'DD/MM/YYYY', region: 'Latin America' },
    'hi-IN': { currency: 'INR', dateFormat: 'DD/MM/YYYY', region: 'Asia Pacific' }
  };

  async enrichWithLanguageData(content: any, primaryLanguage: string): Promise<any> {
    if (Array.isArray(content)) {
      return Promise.all(content.map(item => this.enrichSingleItem(item, primaryLanguage)));
    }
    return this.enrichSingleItem(content, primaryLanguage);
  }

  async translateContent(
    content: string,
    sourceLanguage: string = 'en',
    targetLanguage: string,
    culturalAdaptation: boolean = true
  ): Promise<TranslationResult> {
    
    try {
      // Simulate translation service call
      const translatedText = await this.performTranslation(content, sourceLanguage, targetLanguage);
      
      // Apply cultural adaptations if requested
      const adaptations = culturalAdaptation 
        ? await this.applyCulturalAdaptations(translatedText, targetLanguage)
        : [];
      
      // Generate alternative translations
      const alternatives = await this.generateAlternativeTranslations(content, sourceLanguage, targetLanguage);
      
      return {
        originalText: content,
        translatedText: adaptations.length > 0 ? adaptations[0] : translatedText,
        sourceLanguage,
        targetLanguage,
        confidence: this.calculateTranslationConfidence(content, translatedText),
        culturalAdaptations: adaptations,
        alternativeTranslations: alternatives
      };
      
    } catch (error) {
      console.error('Translation error:', error);
      return {
        originalText: content,
        translatedText: content, // Fallback to original
        sourceLanguage,
        targetLanguage,
        confidence: 0,
        culturalAdaptations: [],
        alternativeTranslations: []
      };
    }
  }

  async localizeJourney(journey: any, language: string, culturalContext?: string): Promise<any> {
    const localizedJourney = { ...journey };
    
    // Translate journey metadata
    localizedJourney.title = await this.translateText(journey.title, 'en', language);
    localizedJourney.description = await this.translateText(journey.description, 'en', language);
    
    // Translate learning objectives
    if (journey.learningObjectives) {
      localizedJourney.learningObjectives = await Promise.all(
        journey.learningObjectives.map((objective: string) => 
          this.translateText(objective, 'en', language)
        )
      );
    }
    
    // Localize learning path steps
    if (journey.path) {
      localizedJourney.path = await Promise.all(
        journey.path.map((step: any) => this.localizeStep(step, language, culturalContext))
      );
    }
    
    // Localize assessments
    if (journey.assessments) {
      localizedJourney.assessments = await Promise.all(
        journey.assessments.map((assessment: any) => 
          this.localizeAssessment(assessment, language, culturalContext)
        )
      );
    }
    
    // Add cultural adaptations
    if (culturalContext) {
      localizedJourney.culturalAdaptations = await this.generateCulturalAdaptations(
        journey, 
        language, 
        culturalContext
      );
    }
    
    // Add localization metadata
    localizedJourney.localization = {
      language,
      region: culturalContext,
      adaptedAt: new Date(),
      qualityScore: await this.assessLocalizationQuality(localizedJourney, language)
    };
    
    return localizedJourney;
  }

  async detectLanguage(text: string): Promise<{ language: string; confidence: number }> {
    // Mock language detection
    const commonPatterns = {
      'en': /\b(the|and|or|but|in|on|at|to|for|of|with|by)\b/gi,
      'es': /\b(el|la|y|o|pero|en|con|para|de|por|que)\b/gi,
      'fr': /\b(le|la|et|ou|mais|dans|avec|pour|de|par|que)\b/gi,
      'de': /\b(der|die|das|und|oder|aber|in|mit|für|von|durch)\b/gi,
      'ja': /[\u3040-\u309F\u30A0-\u30FF\u4E00-\u9FAF]/g,
      'zh': /[\u4E00-\u9FAF]/g,
      'ar': /[\u0600-\u06FF]/g,
      'hi': /[\u0900-\u097F]/g
    };
    
    let bestMatch = { language: 'en', confidence: 0 };
    
    for (const [lang, pattern] of Object.entries(commonPatterns)) {
      const matches = text.match(pattern);
      const confidence = matches ? matches.length / text.split(' ').length : 0;
      
      if (confidence > bestMatch.confidence) {
        bestMatch = { language: lang, confidence: Math.min(confidence, 1) };
      }
    }
    
    return bestMatch;
  }

  async validateTranslation(
    original: string,
    translated: string,
    sourceLanguage: string,
    targetLanguage: string
  ): Promise<{
    isValid: boolean;
    quality: number;
    issues: string[];
    suggestions: string[];
  }> {
    
    const issues: string[] = [];
    const suggestions: string[] = [];
    
    // Check for obvious issues
    if (translated === original) {
      issues.push('Translation appears to be identical to original');
      suggestions.push('Verify translation was actually performed');
    }
    
    if (translated.length < original.length * 0.5 || translated.length > original.length * 2) {
      issues.push('Translation length varies significantly from original');
      suggestions.push('Review translation for completeness and accuracy');
    }
    
    // Check for preserved technical terms
    const technicalTerms = this.extractTechnicalTerms(original);
    const preservedTerms = technicalTerms.filter(term => 
      translated.toLowerCase().includes(term.toLowerCase())
    );
    
    if (preservedTerms.length < technicalTerms.length * 0.8) {
      issues.push('Some technical terms may not be properly preserved');
      suggestions.push('Ensure technical terminology is consistently translated or preserved');
    }
    
    // Check for cultural appropriateness
    const culturalIssues = await this.checkCulturalAppropriateness(translated, targetLanguage);
    issues.push(...culturalIssues);
    
    const quality = Math.max(0, 10 - issues.length * 2);
    
    return {
      isValid: issues.length === 0,
      quality,
      issues,
      suggestions
    };
  }

  getSupportedLanguages(): Array<{ code: string; name: string; nativeName: string; rtl: boolean }> {
    return [...this.supportedLanguages];
  }

  getCulturalRegions(): { [key: string]: any } {
    return { ...this.culturalRegions };
  }

  async generateLanguageAlternatives(content: any, currentLanguage: string): Promise<string[]> {
    // Suggest alternative languages based on content and user context
    const alternatives = this.supportedLanguages
      .filter(lang => lang.code !== currentLanguage)
      .map(lang => lang.code);
    
    // Prioritize languages based on content topic and global usage
    return this.prioritizeLanguagesByRelevance(alternatives, content);
  }

  // Private helper methods
  private async enrichSingleItem(item: any, primaryLanguage: string): Promise<any> {
    const enrichedItem = { ...item };
    
    // Add language metadata
    enrichedItem.language = {
      primary: primaryLanguage,
      detected: await this.detectLanguage(item.title || item.content || ''),
      available: await this.getAvailableTranslations(item),
      rtl: this.isRTL(primaryLanguage)
    };
    
    // Add cultural context
    enrichedItem.cultural = {
      region: this.getRegionFromLanguage(primaryLanguage),
      adaptations: await this.getCulturalAdaptations(item, primaryLanguage),
      localExamples: await this.generateLocalExamples(item, primaryLanguage)
    };
    
    return enrichedItem;
  }

  private async performTranslation(text: string, fromLang: string, toLang: string): Promise<string> {
    // Mock translation - in real implementation, would call translation service
    const translations: { [key: string]: { [key: string]: string } } = {
      'hello': { 'es': 'hola', 'fr': 'bonjour', 'de': 'hallo', 'ja': 'こんにちは' },
      'welcome': { 'es': 'bienvenido', 'fr': 'bienvenue', 'de': 'willkommen', 'ja': 'ようこそ' },
      'learn': { 'es': 'aprender', 'fr': 'apprendre', 'de': 'lernen', 'ja': '学ぶ' }
    };
    
    const words = text.toLowerCase().split(' ');
    const translatedWords = words.map(word => {
      const cleanWord = word.replace(/[^a-zA-Z]/g, '');
      return translations[cleanWord]?.[toLang] || word;
    });
    
    return translatedWords.join(' ');
  }

  private async applyCulturalAdaptations(text: string, targetLanguage: string): Promise<string[]> {
    const adaptations: string[] = [];
    
    // Apply region-specific adaptations
    const regionInfo = this.getRegionFromLanguage(targetLanguage);
    
    // Adapt examples based on region
    const adaptedText = text
      .replace(/\$(\d+)/g, (match, amount) => {
        const currency = this.culturalRegions[`${targetLanguage}-${regionInfo}`]?.currency || 'USD';
        return `${amount} ${currency}`;
      })
      .replace(/\b\d{1,2}\/\d{1,2}\/\d{4}\b/g, (match) => {
        const format = this.culturalRegions[`${targetLanguage}-${regionInfo}`]?.dateFormat || 'MM/DD/YYYY';
        return `[Date in ${format} format]`;
      });
    
    adaptations.push(adaptedText);
    
    return adaptations;
  }

  private async generateAlternativeTranslations(text: string, fromLang: string, toLang: string): Promise<string[]> {
    // Generate alternative translation options
    const alternatives: string[] = [];
    
    // Formal vs informal variations
    if (toLang === 'es') {
      alternatives.push(text.replace(/\byou\b/gi, 'usted')); // Formal
      alternatives.push(text.replace(/\byou\b/gi, 'tú')); // Informal
    }
    
    // Regional variations
    if (toLang === 'en') {
      alternatives.push(text.replace(/color/g, 'colour')); // UK English
      alternatives.push(text.replace(/organize/g, 'organise')); // UK English
    }
    
    return alternatives.slice(0, 3); // Limit to top 3 alternatives
  }

  private calculateTranslationConfidence(original: string, translated: string): number {
    // Simple confidence calculation based on various factors
    let confidence = 0.8; // Base confidence
    
    // Adjust based on length similarity
    const lengthRatio = translated.length / original.length;
    if (lengthRatio < 0.5 || lengthRatio > 2) {
      confidence -= 0.2;
    }
    
    // Adjust based on technical term preservation
    const technicalTerms = this.extractTechnicalTerms(original);
    const preservedTerms = technicalTerms.filter(term => 
      translated.toLowerCase().includes(term.toLowerCase())
    );
    
    if (technicalTerms.length > 0) {
      confidence += (preservedTerms.length / technicalTerms.length) * 0.2 - 0.1;
    }
    
    return Math.max(0, Math.min(1, confidence));
  }

  private async translateText(text: string, fromLang: string, toLang: string): Promise<string> {
    if (fromLang === toLang) return text;
    
    const result = await this.translateContent(text, fromLang, toLang, false);
    return result.translatedText;
  }

  private async localizeStep(step: any, language: string, culturalContext?: string): Promise<any> {
    const localizedStep = { ...step };
    
    localizedStep.title = await this.translateText(step.title, 'en', language);
    localizedStep.description = await this.translateText(step.description, 'en', language);
    
    // Localize resources
    if (step.resources) {
      localizedStep.resources = await Promise.all(
        step.resources.map(async (resource: any) => ({
          ...resource,
          title: await this.translateText(resource.title, 'en', language),
          localizedUrl: await this.getLocalizedUrl(resource.url, language)
        }))
      );
    }
    
    // Add cultural examples
    if (culturalContext) {
      localizedStep.culturalExamples = await this.generateCulturalExamples(step, culturalContext);
    }
    
    return localizedStep;
  }

  private async localizeAssessment(assessment: any, language: string, culturalContext?: string): Promise<any> {
    const localizedAssessment = { ...assessment };
    
    localizedAssessment.title = await this.translateText(assessment.title, 'en', language);
    localizedAssessment.description = await this.translateText(assessment.description, 'en', language);
    
    // Localize questions if present
    if (assessment.questions) {
      localizedAssessment.questions = await Promise.all(
        assessment.questions.map(async (question: any) => ({
          ...question,
          text: await this.translateText(question.text, 'en', language),
          options: question.options ? await Promise.all(
            question.options.map((option: string) => this.translateText(option, 'en', language))
          ) : undefined
        }))
      );
    }
    
    return localizedAssessment;
  }

  private async generateCulturalAdaptations(journey: any, language: string, culturalContext: string): Promise<any> {
    return {
      region: culturalContext,
      language,
      adaptations: {
        examples: await this.generateLocalExamples(journey, language),
        terminology: await this.getLocalTerminology(journey.topic, language),
        businessPractices: await this.getLocalBusinessPractices(culturalContext),
        compliance: await this.getLocalCompliance(culturalContext)
      }
    };
  }

  private async assessLocalizationQuality(content: any, language: string): Promise<number> {
    // Assess quality of localization (1-10 scale)
    let quality = 8; // Base quality
    
    // Check for untranslated text (simple heuristic)
    const textContent = JSON.stringify(content);
    const englishWords = (textContent.match(/\b[a-zA-Z]+\b/g) || []).length;
    const totalWords = textContent.split(/\s+/).length;
    
    if (language !== 'en' && englishWords / totalWords > 0.5) {
      quality -= 3; // Significant amount of untranslated content
    }
    
    // Check for cultural adaptations
    if (content.culturalAdaptations) {
      quality += 1;
    }
    
    return Math.max(1, Math.min(10, quality));
  }

  private isRTL(languageCode: string): boolean {
    const rtlLanguages = ['ar', 'he', 'fa', 'ur'];
    return rtlLanguages.includes(languageCode);
  }

  private getRegionFromLanguage(languageCode: string): string {
    const regionMap: { [key: string]: string } = {
      'en': 'US', 'es': 'ES', 'fr': 'FR', 'de': 'DE',
      'ja': 'JP', 'zh': 'CN', 'pt': 'BR', 'hi': 'IN'
    };
    
    return regionMap[languageCode] || 'US';
  }

  private async getAvailableTranslations(item: any): Promise<string[]> {
    // Mock available translations
    return ['en', 'es', 'fr'];
  }

  private async getCulturalAdaptations(item: any, language: string): Promise<string[]> {
    return [`Cultural adaptation for ${language}`, `Local examples for ${language} speakers`];
  }

  private async generateLocalExamples(item: any, language: string): Promise<string[]> {
    const examples: { [key: string]: string[] } = {
      'es': ['Ejemplo con Azure en España', 'Caso de uso en México'],
      'fr': ['Exemple avec Azure en France', 'Cas d\'usage au Canada'],
      'de': ['Beispiel mit Azure in Deutschland', 'Anwendungsfall in Österreich'],
      'ja': ['日本でのAzureの例', '企業での使用例'],
      'zh': ['Azure在中国的例子', '企业使用案例'],
      'pt': ['Exemplo do Azure no Brasil', 'Caso de uso empresarial'],
      'hi': ['भारत में Azure का उदाहरण', 'व्यावसायिक उपयोग का मामला']
    };
    
    return examples[language] || [`Local example for ${language}`, `Regional use case for ${language}`];
  }

  private extractTechnicalTerms(text: string): string[] {
    // Extract technical terms that should be preserved
    const technicalPatterns = [
      /\b[A-Z][a-z]+[A-Z][a-zA-Z]*\b/g, // CamelCase
      /\b[A-Z]{2,}\b/g, // Acronyms
      /\b\w+\.\w+\b/g, // Dotted notation
      /\b(Azure|Microsoft|Windows|Office|Teams|SharePoint|Power Platform)\b/gi
    ];
    
    const terms: string[] = [];
    technicalPatterns.forEach(pattern => {
      const matches = text.match(pattern);
      if (matches) terms.push(...matches);
    });
    
    return [...new Set(terms)];
  }

  private async checkCulturalAppropriateness(text: string, language: string): Promise<string[]> {
    const issues: string[] = [];
    
    // Check for culturally inappropriate content
    const sensitiveTopics = ['politics', 'religion', 'cultural stereotypes'];
    // This would be implemented with more sophisticated cultural sensitivity analysis
    
    return issues;
  }

  private prioritizeLanguagesByRelevance(languages: string[], content: any): string[] {
    // Prioritize languages based on global usage and content relevance
    const priorities: { [key: string]: number } = {
      'es': 10, 'fr': 9, 'de': 8, 'ja': 8, 'zh': 9,
      'pt': 7, 'hi': 7, 'ar': 6, 'ko': 6, 'it': 5
    };
    
    return languages.sort((a, b) => (priorities[b] || 0) - (priorities[a] || 0));
  }

  private async getLocalizedUrl(url: string, language: string): Promise<string> {
    // Generate localized URLs for Microsoft docs
    if (url.includes('docs.microsoft.com')) {
      return url.replace('docs.microsoft.com', `docs.microsoft.com/${language}-${language}`);
    }
    return url;
  }

  private async generateCulturalExamples(step: any, culturalContext: string): Promise<string[]> {
    return [
      `Example relevant to ${culturalContext} business practices`,
      `Use case common in ${culturalContext} organizations`
    ];
  }

  private async getLocalTerminology(topic: string, language: string): Promise<{ [key: string]: string }> {
    // Return localized terminology
    const terminology: { [key: string]: { [key: string]: string } } = {
      'Azure': {
        'es': 'Azure (nube de Microsoft)',
        'fr': 'Azure (cloud Microsoft)',
        'de': 'Azure (Microsoft Cloud)'
      }
    };
    
    return terminology[topic]?.[language] ? { [topic]: terminology[topic][language] } : {};
  }

  private async getLocalBusinessPractices(region: string): Promise<string[]> {
    const practices: { [key: string]: string[] } = {
      'US': ['Agile methodologies', 'Quarterly reviews'],
      'EU': ['GDPR compliance', 'Data sovereignty'],
      'APAC': ['Consensus building', 'Long-term planning']
    };
    
    return practices[region] || ['Standard business practices'];
  }

  private async getLocalCompliance(region: string): Promise<string[]> {
    const compliance: { [key: string]: string[] } = {
      'EU': ['GDPR', 'Digital Services Act'],
      'US': ['SOX', 'HIPAA'],
      'APAC': ['Personal Data Protection Acts', 'Cybersecurity laws']
    };
    
    return compliance[region] || ['General compliance requirements'];
  }
}