import { Server } from '@modelcontextprotocol/sdk/server/index.js';
import { StdioServerTransport } from '@modelcontextprotocol/sdk/server/stdio.js';
import {
  CallToolRequestSchema,
  ListToolsRequestSchema,
  Tool,
  CallToolResult,
  TextContent,
  ImageContent
} from '@modelcontextprotocol/sdk/types.js';
import { ContentDiscoveryService } from './services/ContentDiscoveryService.js';
import { LearningJourneyService } from './services/LearningJourneyService.js';
import { AccessibilityService } from './services/AccessibilityService.js';
import { MultilingualService } from './services/MultilingualService.js';

interface ServerCapabilities {
  tools?: boolean;
  resources?: boolean;
  prompts?: boolean;
}

export class LearnDiscoveryMCPServer {
  private server: Server;
  private contentService: ContentDiscoveryService;
  private journeyService: LearningJourneyService;
  private accessibilityService: AccessibilityService;
  private multilingualService: MultilingualService;

  constructor() {
    this.server = new Server(
      {
        name: 'microsoft-learn-discovery-server',
        version: '1.0.0'
      },
      {
        capabilities: {
          tools: {},
          resources: {},
          prompts: {}
        } as ServerCapabilities
      }
    );

    this.contentService = new ContentDiscoveryService();
    this.journeyService = new LearningJourneyService();
    this.accessibilityService = new AccessibilityService();
    this.multilingualService = new MultilingualService();

    this.setupHandlers();
  }

  private setupHandlers() {
    // List available tools
    this.server.setRequestHandler(ListToolsRequestSchema, async () => {
      return {
        tools: this.getAvailableTools()
      };
    });

    // Handle tool calls
    this.server.setRequestHandler(CallToolRequestSchema, async (request) => {
      const { name, arguments: args } = request.params;

      try {
        switch (name) {
          case 'discover_mvp_content':
            return await this.handleDiscoverMVPContent(args);
          
          case 'create_learning_journey':
            return await this.handleCreateLearningJourney(args);
          
          case 'analyze_accessibility':
            return await this.handleAnalyzeAccessibility(args);
          
          case 'translate_content':
            return await this.handleTranslateContent(args);
          
          case 'search_learn_content':
            return await this.handleSearchLearnContent(args);
          
          case 'assess_content_quality':
            return await this.handleAssessContentQuality(args);
          
          case 'generate_mvp_report':
            return await this.handleGenerateMVPReport(args);
          
          default:
            throw new Error(`Unknown tool: ${name}`);
        }
      } catch (error) {
        return {
          content: [
            {
              type: 'text',
              text: `Error executing tool ${name}: ${error instanceof Error ? error.message : String(error)}`
            } as TextContent
          ],
          isError: true
        };
      }
    });
  }

  private getAvailableTools(): Tool[] {
    return [
      {
        name: 'discover_mvp_content',
        description: 'Discover content created by Microsoft MVPs with accessibility and multilingual support',
        inputSchema: {
          type: 'object',
          properties: {
            mvpName: {
              type: 'string',
              description: 'Name of the MVP to search for'
            },
            productFilter: {
              type: 'string',
              description: 'Optional product filter (e.g., Azure, M365)'
            },
            language: {
              type: 'string',
              description: 'Preferred language (default: en)',
              default: 'en'
            },
            accessibilityNeeds: {
              type: 'array',
              items: { type: 'string' },
              description: 'Specific accessibility requirements'
            },
            includeAccessibilityAudit: {
              type: 'boolean',
              description: 'Include accessibility compliance analysis',
              default: true
            }
          },
          required: ['mvpName']
        }
      },
      {
        name: 'create_learning_journey',
        description: 'Create personalized learning journeys with accessibility and cultural considerations',
        inputSchema: {
          type: 'object',
          properties: {
            topic: {
              type: 'string',
              description: 'Learning topic or technology'
            },
            currentLevel: {
              type: 'string',
              enum: ['beginner', 'intermediate', 'advanced'],
              description: 'Current skill level',
              default: 'beginner'
            },
            targetLevel: {
              type: 'string',
              enum: ['intermediate', 'advanced', 'expert'],
              description: 'Target skill level',
              default: 'advanced'
            },
            learningStyle: {
              type: 'string',
              enum: ['visual', 'auditory', 'kinesthetic', 'reading', 'mixed'],
              description: 'Preferred learning style',
              default: 'mixed'
            },
            language: {
              type: 'string',
              description: 'Preferred language',
              default: 'en'
            },
            accessibilityNeeds: {
              type: 'array',
              items: { type: 'string' },
              description: 'Accessibility requirements'
            },
            timeConstraints: {
              type: 'string',
              description: 'Available time for learning',
              default: 'flexible'
            },
            culturalContext: {
              type: 'string',
              description: 'Cultural context for examples and scenarios'
            }
          },
          required: ['topic']
        }
      },
      {
        name: 'analyze_accessibility',
        description: 'Analyze content for accessibility compliance and provide recommendations',
        inputSchema: {
          type: 'object',
          properties: {
            contentUrl: {
              type: 'string',
              description: 'URL of content to analyze'
            },
            contentType: {
              type: 'string',
              enum: ['video', 'blog', 'documentation', 'tutorial', 'course'],
              description: 'Type of content'
            },
            wcagLevel: {
              type: 'string',
              enum: ['A', 'AA', 'AAA'],
              description: 'WCAG compliance level to check',
              default: 'AA'
            }
          },
          required: ['contentUrl', 'contentType']
        }
      },
      {
        name: 'translate_content',
        description: 'Provide translation and localization services for content',
        inputSchema: {
          type: 'object',
          properties: {
            content: {
              type: 'string',
              description: 'Content to translate'
            },
            sourceLanguage: {
              type: 'string',
              description: 'Source language code',
              default: 'en'
            },
            targetLanguage: {
              type: 'string',
              description: 'Target language code'
            },
            culturalAdaptation: {
              type: 'boolean',
              description: 'Include cultural adaptation',
              default: true
            }
          },
          required: ['content', 'targetLanguage']
        }
      },
      {
        name: 'search_learn_content',
        description: 'Search Microsoft Learn content with advanced filtering and accessibility options',
        inputSchema: {
          type: 'object',
          properties: {
            query: {
              type: 'string',
              description: 'Search query'
            },
            filters: {
              type: 'object',
              properties: {
                products: {
                  type: 'array',
                  items: { type: 'string' },
                  description: 'Product filters'
                },
                levels: {
                  type: 'array',
                  items: { type: 'string' },
                  description: 'Skill level filters'
                },
                contentTypes: {
                  type: 'array',
                  items: { type: 'string' },
                  description: 'Content type filters'
                },
                languages: {
                  type: 'array',
                  items: { type: 'string' },
                  description: 'Language filters'
                },
                accessibilityFeatures: {
                  type: 'array',
                  items: { type: 'string' },
                  description: 'Required accessibility features'
                }
              }
            },
            sortBy: {
              type: 'string',
              enum: ['relevance', 'date', 'popularity', 'accessibility_score'],
              description: 'Sort criteria',
              default: 'relevance'
            },
            limit: {
              type: 'number',
              description: 'Maximum number of results',
              default: 20
            }
          },
          required: ['query']
        }
      },
      {
        name: 'assess_content_quality',
        description: 'Assess content quality including accessibility, inclusivity, and pedagogical effectiveness',
        inputSchema: {
          type: 'object',
          properties: {
            contentUrl: {
              type: 'string',
              description: 'URL of content to assess'
            },
            contentType: {
              type: 'string',
              description: 'Type of content'
            },
            targetAudience: {
              type: 'string',
              description: 'Target audience description',
              default: 'general'
            },
            assessmentCriteria: {
              type: 'array',
              items: { type: 'string' },
              description: 'Specific criteria to assess'
            }
          },
          required: ['contentUrl', 'contentType']
        }
      },
      {
        name: 'generate_mvp_report',
        description: 'Generate comprehensive report of MVP contributions for M365 Copilot',
        inputSchema: {
          type: 'object',
          properties: {
            mvpName: {
              type: 'string',
              description: 'MVP name for report generation'
            },
            timeRange: {
              type: 'object',
              properties: {
                startDate: { type: 'string', format: 'date' },
                endDate: { type: 'string', format: 'date' }
              },
              description: 'Time range for report'
            },
            includeMetrics: {
              type: 'boolean',
              description: 'Include detailed metrics and analytics',
              default: true
            },
            format: {
              type: 'string',
              enum: ['json', 'markdown', 'html'],
              description: 'Report format',
              default: 'markdown'
            }
          },
          required: ['mvpName']
        }
      }
    ];
  }

  private async handleDiscoverMVPContent(args: any): Promise<CallToolResult> {
    const {
      mvpName,
      productFilter,
      language = 'en',
      accessibilityNeeds = [],
      includeAccessibilityAudit = true
    } = args;

    try {
      let content = await this.contentService.discoverContentByMVP(mvpName, productFilter);

      // Filter by accessibility needs if specified
      if (accessibilityNeeds.length > 0) {
        content = await this.accessibilityService.filterByAccessibilityNeeds(content, accessibilityNeeds);
      }

      // Add multilingual metadata
      content = await this.multilingualService.enrichWithLanguageData(content, language);

      // Include accessibility audit if requested
      if (includeAccessibilityAudit) {
        for (const item of content) {
          item.accessibilityAudit = await this.accessibilityService.auditContent(item.url, item.contentType);
        }
      }

      return {
        content: [
          {
            type: 'text',
            text: JSON.stringify({
              mvp: mvpName,
              totalContent: content.length,
              productFilter,
              language,
              accessibilityCompliant: content.filter(c => c.accessibilityAudit?.score >= 8).length,
              content: content.slice(0, 20) // Limit for response size
            }, null, 2)
          } as TextContent
        ]
      };
    } catch (error) {
      throw new Error(`Failed to discover MVP content: ${error instanceof Error ? error.message : String(error)}`);
    }
  }

  private async handleCreateLearningJourney(args: any): Promise<CallToolResult> {
    const {
      topic,
      currentLevel = 'beginner',
      targetLevel = 'advanced',
      learningStyle = 'mixed',
      language = 'en',
      accessibilityNeeds = [],
      timeConstraints = 'flexible',
      culturalContext
    } = args;

    try {
      let journey = await this.journeyService.createLearningJourney({
        topic,
        currentLevel,
        targetLevel,
        learningStyle,
        language,
        timeConstraints,
        culturalContext
      });

      // Optimize for accessibility needs
      if (accessibilityNeeds.length > 0) {
        journey = await this.journeyService.optimizeForAccessibility(journey, accessibilityNeeds);
      }

      // Localize for specific language and culture
      journey = await this.multilingualService.localizeJourney(journey, language, culturalContext);

      return {
        content: [
          {
            type: 'text',
            text: JSON.stringify(journey, null, 2)
          } as TextContent
        ]
      };
    } catch (error) {
      throw new Error(`Failed to create learning journey: ${error instanceof Error ? error.message : String(error)}`);
    }
  }

  private async handleAnalyzeAccessibility(args: any): Promise<CallToolResult> {
    const { contentUrl, contentType, wcagLevel = 'AA' } = args;

    try {
      const analysis = await this.accessibilityService.comprehensiveAccessibilityAnalysis(
        contentUrl,
        contentType,
        wcagLevel
      );

      return {
        content: [
          {
            type: 'text',
            text: JSON.stringify(analysis, null, 2)
          } as TextContent
        ]
      };
    } catch (error) {
      throw new Error(`Failed to analyze accessibility: ${error instanceof Error ? error.message : String(error)}`);
    }
  }

  private async handleTranslateContent(args: any): Promise<CallToolResult> {
    const {
      content,
      sourceLanguage = 'en',
      targetLanguage,
      culturalAdaptation = true
    } = args;

    try {
      const translation = await this.multilingualService.translateContent(
        content,
        sourceLanguage,
        targetLanguage,
        culturalAdaptation
      );

      return {
        content: [
          {
            type: 'text',
            text: JSON.stringify(translation, null, 2)
          } as TextContent
        ]
      };
    } catch (error) {
      throw new Error(`Failed to translate content: ${error instanceof Error ? error.message : String(error)}`);
    }
  }

  private async handleSearchLearnContent(args: any): Promise<CallToolResult> {
    const {
      query,
      filters = {},
      sortBy = 'relevance',
      limit = 20
    } = args;

    try {
      const results = await this.contentService.searchContent(query, filters, sortBy, limit);

      return {
        content: [
          {
            type: 'text',
            text: JSON.stringify({
              query,
              totalResults: results.length,
              results
            }, null, 2)
          } as TextContent
        ]
      };
    } catch (error) {
      throw new Error(`Failed to search content: ${error instanceof Error ? error.message : String(error)}`);
    }
  }

  private async handleAssessContentQuality(args: any): Promise<CallToolResult> {
    const {
      contentUrl,
      contentType,
      targetAudience = 'general',
      assessmentCriteria = []
    } = args;

    try {
      const assessment = await this.contentService.assessContentQuality(
        contentUrl,
        contentType,
        targetAudience,
        assessmentCriteria
      );

      return {
        content: [
          {
            type: 'text',
            text: JSON.stringify(assessment, null, 2)
          } as TextContent
        ]
      };
    } catch (error) {
      throw new Error(`Failed to assess content quality: ${error instanceof Error ? error.message : String(error)}`);
    }
  }

  private async handleGenerateMVPReport(args: any): Promise<CallToolResult> {
    const {
      mvpName,
      timeRange,
      includeMetrics = true,
      format = 'markdown'
    } = args;

    try {
      const report = await this.contentService.generateMVPReport(
        mvpName,
        timeRange,
        includeMetrics,
        format
      );

      return {
        content: [
          {
            type: 'text',
            text: typeof report === 'string' ? report : JSON.stringify(report, null, 2)
          } as TextContent
        ]
      };
    } catch (error) {
      throw new Error(`Failed to generate MVP report: ${error instanceof Error ? error.message : String(error)}`);
    }
  }

  async start() {
    const transport = new StdioServerTransport();
    await this.server.connect(transport);
    console.error('Microsoft Learn Discovery MCP Server running on stdio');
  }
}

// Start the server if this file is run directly
if (import.meta.url === `file://${process.argv[1]}`) {
  const server = new LearnDiscoveryMCPServer();
  server.start().catch(console.error);
}