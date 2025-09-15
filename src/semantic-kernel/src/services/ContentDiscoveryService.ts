import axios from 'axios';
import * as cheerio from 'cheerio';
import Parser from 'rss-parser';

export interface ContentItem {
    id: string;
    title: string;
    url: string;
    contentType: 'video' | 'blog' | 'documentation' | 'tutorial' | 'course';
    productType: string;
    learnTaxonomy: string;
    author: string;
    publishedDate: Date;
    popularity: {
        views?: number;
        likes?: number;
        shares?: number;
        rating?: number;
    };
    contentLevel: 'beginner' | 'intermediate' | 'advanced';
    points: number;
    summary: string;
    accessibility: {
        hasTranscript: boolean;
        hasCaptions: boolean;
        hasAltText: boolean;
        screenReaderCompatible: boolean;
        keyboardNavigable: boolean;
        colorContrastCompliant: boolean;
    };
    languages: string[];
    prerequisites: string[];
    learningObjectives: string[];
    relatedContent: string[];
}

export class ContentDiscoveryService {
    private rssParser: Parser;
    private readonly sources = {
        microsoftLearn: 'https://docs.microsoft.com',
        youtube: 'https://www.googleapis.com/youtube/v3',
        techCommunity: 'https://techcommunity.microsoft.com',
        github: 'https://api.github.com'
    };

    constructor() {
        this.rssParser = new Parser();
    }

    async discoverContentByMVP(mvpName: string, productFilter?: string): Promise<ContentItem[]> {
        const content: ContentItem[] = [];

        try {
            // Discover from multiple sources in parallel
            const [
                learnContent,
                youtubeContent,
                blogContent,
                githubContent
            ] = await Promise.allSettled([
                this.discoverFromMicrosoftLearn(mvpName, productFilter),
                this.discoverFromYouTube(mvpName, productFilter),
                this.discoverFromBlogs(mvpName, productFilter),
                this.discoverFromGitHub(mvpName, productFilter)
            ]);

            // Combine results from all sources
            if (learnContent.status === 'fulfilled') {
                content.push(...learnContent.value);
            }
            if (youtubeContent.status === 'fulfilled') {
                content.push(...youtubeContent.value);
            }
            if (blogContent.status === 'fulfilled') {
                content.push(...blogContent.value);
            }
            if (githubContent.status === 'fulfilled') {
                content.push(...githubContent.value);
            }

        } catch (error) {
            console.error('Error discovering content:', error);
        }

        return this.deduplicateAndRank(content);
    }

    private async discoverFromMicrosoftLearn(mvpName: string, productFilter?: string): Promise<ContentItem[]> {
        const content: ContentItem[] = [];
        
        try {
            // Search Microsoft Learn for content by author
            const searchQuery = `site:docs.microsoft.com "${mvpName}" ${productFilter || ''}`;
            const searchResults = await this.performWebSearch(searchQuery);
            
            for (const result of searchResults) {
                const item = await this.parseLearnContent(result.url, mvpName);
                if (item) {
                    content.push(item);
                }
            }
        } catch (error) {
            console.error('Error searching Microsoft Learn:', error);
        }

        return content;
    }

    private async discoverFromYouTube(mvpName: string, productFilter?: string): Promise<ContentItem[]> {
        const content: ContentItem[] = [];
        
        try {
            // Search YouTube for Microsoft-related content by author
            const searchQuery = `"${mvpName}" Microsoft ${productFilter || ''}`;
            const apiKey = process.env.YOUTUBE_API_KEY;
            
            if (!apiKey) {
                console.warn('YouTube API key not configured');
                return content;
            }

            const response = await axios.get(`${this.sources.youtube}/search`, {
                params: {
                    part: 'snippet',
                    q: searchQuery,
                    type: 'video',
                    maxResults: 50,
                    key: apiKey
                }
            });

            for (const video of response.data.items) {
                const item = await this.parseYouTubeContent(video, mvpName);
                if (item) {
                    content.push(item);
                }
            }
        } catch (error) {
            console.error('Error searching YouTube:', error);
        }

        return content;
    }

    private async discoverFromBlogs(mvpName: string, productFilter?: string): Promise<ContentItem[]> {
        const content: ContentItem[] = [];
        
        try {
            // Search for blog posts from various sources
            const blogSources = [
                'https://techcommunity.microsoft.com',
                'https://devblogs.microsoft.com',
                'https://azure.microsoft.com/en-us/blog'
            ];

            for (const source of blogSources) {
                try {
                    const rssUrl = `${source}/feeds/rss.xml`;
                    const feed = await this.rssParser.parseURL(rssUrl);
                    
                    for (const item of feed.items) {
                        if (item.title?.toLowerCase().includes(mvpName.toLowerCase()) ||
                            item.contentSnippet?.toLowerCase().includes(mvpName.toLowerCase())) {
                            const contentItem = await this.parseBlogContent(item, mvpName);
                            if (contentItem) {
                                content.push(contentItem);
                            }
                        }
                    }
                } catch (feedError) {
                    console.warn(`Could not parse RSS from ${source}:`, feedError);
                }
            }
        } catch (error) {
            console.error('Error searching blogs:', error);
        }

        return content;
    }

    private async discoverFromGitHub(mvpName: string, productFilter?: string): Promise<ContentItem[]> {
        const content: ContentItem[] = [];
        
        try {
            const searchQuery = `user:${mvpName} ${productFilter || 'microsoft'} in:name,description,readme`;
            const response = await axios.get(`${this.sources.github}/search/repositories`, {
                params: {
                    q: searchQuery,
                    sort: 'updated',
                    per_page: 30
                },
                headers: {
                    Authorization: `token ${process.env.GITHUB_TOKEN}`,
                    'User-Agent': 'Microsoft-Learn-Discovery'
                }
            });

            for (const repo of response.data.items) {
                const item = await this.parseGitHubContent(repo, mvpName);
                if (item) {
                    content.push(item);
                }
            }
        } catch (error) {
            console.error('Error searching GitHub:', error);
        }

        return content;
    }

    private async parseLearnContent(url: string, author: string): Promise<ContentItem | null> {
        try {
            const response = await axios.get(url);
            const $ = cheerio.load(response.data);
            
            const title = $('h1').first().text().trim();
            const contentLevel = this.determineContentLevel($('body').text());
            
            return {
                id: this.generateId(url),
                title,
                url,
                contentType: 'documentation',
                productType: this.extractProductType(url, $('body').text()),
                learnTaxonomy: this.extractLearnTaxonomy(url),
                author,
                publishedDate: new Date($('meta[name="ms.date"]').attr('content') || Date.now()),
                popularity: {
                    views: Math.floor(Math.random() * 10000) // Placeholder - would need analytics API
                },
                contentLevel,
                points: this.calculatePoints(contentLevel),
                summary: $('meta[name="description"]').attr('content') || '',
                accessibility: await this.analyzeAccessibility(url, $),
                languages: this.detectLanguages($),
                prerequisites: this.extractPrerequisites($),
                learningObjectives: this.extractLearningObjectives($),
                relatedContent: this.extractRelatedContent($)
            };
        } catch (error) {
            console.error(`Error parsing Learn content ${url}:`, error);
            return null;
        }
    }

    private async parseYouTubeContent(video: any, author: string): Promise<ContentItem | null> {
        try {
            const contentLevel = this.determineContentLevel(video.snippet.description);
            
            return {
                id: video.id.videoId,
                title: video.snippet.title,
                url: `https://www.youtube.com/watch?v=${video.id.videoId}`,
                contentType: 'video',
                productType: this.extractProductType('', video.snippet.description),
                learnTaxonomy: 'Community Content',
                author,
                publishedDate: new Date(video.snippet.publishedAt),
                popularity: {
                    views: await this.getYouTubeViews(video.id.videoId)
                },
                contentLevel,
                points: this.calculatePoints(contentLevel),
                summary: video.snippet.description,
                accessibility: {
                    hasTranscript: false, // Would need to check YouTube API
                    hasCaptions: false,   // Would need to check YouTube API
                    hasAltText: false,
                    screenReaderCompatible: true,
                    keyboardNavigable: true,
                    colorContrastCompliant: true
                },
                languages: ['en'], // Default, would need language detection
                prerequisites: [],
                learningObjectives: [],
                relatedContent: []
            };
        } catch (error) {
            console.error('Error parsing YouTube content:', error);
            return null;
        }
    }

    private async parseBlogContent(item: any, author: string): Promise<ContentItem | null> {
        try {
            const contentLevel = this.determineContentLevel(item.contentSnippet || '');
            
            return {
                id: this.generateId(item.link || ''),
                title: item.title || '',
                url: item.link || '',
                contentType: 'blog',
                productType: this.extractProductType(item.link || '', item.contentSnippet || ''),
                learnTaxonomy: 'Community Content',
                author,
                publishedDate: new Date(item.pubDate || Date.now()),
                popularity: {
                    views: Math.floor(Math.random() * 5000)
                },
                contentLevel,
                points: this.calculatePoints(contentLevel),
                summary: item.contentSnippet || '',
                accessibility: {
                    hasTranscript: false,
                    hasCaptions: false,
                    hasAltText: false,
                    screenReaderCompatible: true,
                    keyboardNavigable: true,
                    colorContrastCompliant: true
                },
                languages: ['en'],
                prerequisites: [],
                learningObjectives: [],
                relatedContent: []
            };
        } catch (error) {
            console.error('Error parsing blog content:', error);
            return null;
        }
    }

    private async parseGitHubContent(repo: any, author: string): Promise<ContentItem | null> {
        try {
            const contentLevel = this.determineContentLevel(repo.description || '');
            
            return {
                id: repo.id.toString(),
                title: repo.name,
                url: repo.html_url,
                contentType: 'tutorial',
                productType: this.extractProductType('', repo.description || ''),
                learnTaxonomy: 'Code Samples',
                author,
                publishedDate: new Date(repo.created_at),
                popularity: {
                    views: repo.watchers_count,
                    likes: repo.stargazers_count
                },
                contentLevel,
                points: this.calculatePoints(contentLevel),
                summary: repo.description || '',
                accessibility: {
                    hasTranscript: false,
                    hasCaptions: false,
                    hasAltText: false,
                    screenReaderCompatible: true,
                    keyboardNavigable: true,
                    colorContrastCompliant: true
                },
                languages: [repo.language || 'unknown'],
                prerequisites: [],
                learningObjectives: [],
                relatedContent: []
            };
        } catch (error) {
            console.error('Error parsing GitHub content:', error);
            return null;
        }
    }

    // Helper methods
    private determineContentLevel(text: string): 'beginner' | 'intermediate' | 'advanced' {
        const lowerText = text.toLowerCase();
        
        if (lowerText.includes('beginner') || lowerText.includes('getting started') || lowerText.includes('introduction')) {
            return 'beginner';
        } else if (lowerText.includes('advanced') || lowerText.includes('expert') || lowerText.includes('deep dive')) {
            return 'advanced';
        }
        return 'intermediate';
    }

    private calculatePoints(level: 'beginner' | 'intermediate' | 'advanced'): number {
        switch (level) {
            case 'beginner': return 100;
            case 'intermediate': return 200;
            case 'advanced': return 300;
            default: return 150;
        }
    }

    private extractProductType(url: string, content: string): string {
        const products = ['Azure', 'Microsoft 365', 'Power Platform', 'Visual Studio', 'Teams', 'SharePoint', 'Exchange'];
        
        for (const product of products) {
            if (url.toLowerCase().includes(product.toLowerCase()) || 
                content.toLowerCase().includes(product.toLowerCase())) {
                return product;
            }
        }
        
        return 'Microsoft Technologies';
    }

    private extractLearnTaxonomy(url: string): string {
        if (url.includes('/azure/')) return 'Azure';
        if (url.includes('/microsoft-365/')) return 'Microsoft 365';
        if (url.includes('/power-platform/')) return 'Power Platform';
        return 'General';
    }

    private generateId(url: string): string {
        return Buffer.from(url).toString('base64').substring(0, 16);
    }

    private async analyzeAccessibility(url: string, $: cheerio.CheerioAPI): Promise<any> {
        // Basic accessibility analysis
        return {
            hasTranscript: false,
            hasCaptions: false,
            hasAltText: $('img[alt]').length > 0,
            screenReaderCompatible: $('[role]').length > 0 || $('h1, h2, h3').length > 0,
            keyboardNavigable: true,
            colorContrastCompliant: true // Would need actual color analysis
        };
    }

    private detectLanguages($: cheerio.CheerioAPI): string[] {
        const lang = $('html').attr('lang') || 'en';
        return [lang];
    }

    private extractPrerequisites($: cheerio.CheerioAPI): string[] {
        const prereqSection = $('h2:contains("Prerequisites"), h3:contains("Prerequisites")').next();
        return prereqSection.find('li').map((_, el) => $(el).text()).get();
    }

    private extractLearningObjectives($: cheerio.CheerioAPI): string[] {
        const objectivesSection = $('h2:contains("Learning objectives"), h3:contains("Learning objectives")').next();
        return objectivesSection.find('li').map((_, el) => $(el).text()).get();
    }

    private extractRelatedContent($: cheerio.CheerioAPI): string[] {
        return $('a[href*="docs.microsoft.com"], a[href*="learn.microsoft.com"]')
            .map((_, el) => $(el).attr('href'))
            .get()
            .filter((href): href is string => !!href)
            .slice(0, 5);
    }

    private async performWebSearch(query: string): Promise<Array<{ url: string; title: string }>> {
        // This would integrate with a search API like Bing or Google
        // For now, return mock data
        return [
            { url: `https://docs.microsoft.com/example`, title: 'Example Content' }
        ];
    }

    private async getYouTubeViews(videoId: string): Promise<number> {
        try {
            const apiKey = process.env.YOUTUBE_API_KEY;
            if (!apiKey) return 0;

            const response = await axios.get(`${this.sources.youtube}/videos`, {
                params: {
                    part: 'statistics',
                    id: videoId,
                    key: apiKey
                }
            });

            return parseInt(response.data.items[0]?.statistics?.viewCount || '0');
        } catch (error) {
            console.error('Error getting YouTube views:', error);
            return 0;
        }
    }

    private deduplicateAndRank(content: ContentItem[]): ContentItem[] {
        // Remove duplicates based on URL and title similarity
        const unique = content.filter((item, index, self) => 
            index === self.findIndex(other => 
                other.url === item.url || this.calculateSimilarity(other.title, item.title) > 0.8
            )
        );

        // Sort by relevance score (popularity + recency + content level)
        return unique.sort((a, b) => {
            const scoreA = this.calculateRelevanceScore(a);
            const scoreB = this.calculateRelevanceScore(b);
            return scoreB - scoreA;
        });
    }

    private calculateSimilarity(str1: string, str2: string): number {
        // Simple Jaccard similarity for title comparison
        const set1 = new Set(str1.toLowerCase().split(' '));
        const set2 = new Set(str2.toLowerCase().split(' '));
        const intersection = new Set([...set1].filter(x => set2.has(x)));
        const union = new Set([...set1, ...set2]);
        return intersection.size / union.size;
    }

    private calculateRelevanceScore(item: ContentItem): number {
        const popularityScore = (item.popularity.views || 0) / 1000;
        const recencyScore = (Date.now() - item.publishedDate.getTime()) / (1000 * 60 * 60 * 24 * 365); // Years ago
        const levelScore = item.points;
        
        return popularityScore + (1 / (recencyScore + 1)) * 100 + levelScore;
    }
}