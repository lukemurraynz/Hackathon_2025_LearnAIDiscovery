using Microsoft.SemanticKernel;
using SemanticKernel.ContentDiscovery.Models;

namespace SemanticKernel.ContentDiscovery.Services;

/// <summary>
/// Service for orchestrating AI-powered content discovery using Semantic Kernel.
/// Implements ISE Playbook standards for error handling, logging, and security.
/// </summary>
public sealed class ContentDiscoveryKernelService
{
    private readonly Kernel _kernel;
    private readonly ILogger<ContentDiscoveryKernelService> _logger;

    public ContentDiscoveryKernelService(Kernel kernel, ILogger<ContentDiscoveryKernelService> logger)
    {
        _kernel = kernel ?? throw new ArgumentNullException(nameof(kernel));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Discovers content using AI analysis with enhanced error handling and validation.
    /// </summary>
    public async Task<string> DiscoverContentAsync(ContentDiscoveryRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        
        if (string.IsNullOrWhiteSpace(request.AuthorName))
            throw new ArgumentException("Author name cannot be empty", nameof(request));

        try
        {
            _logger.LogInformation("Discovering content for author: {AuthorName}, Product: {ProductFilter}", 
                request.AuthorName, request.ProductFilter);

            var prompt = PromptTemplateService.CreateContentDiscoveryPrompt(
                request.AuthorName,
                request.ProductFilter,
                request.Language,
                request.AccessibilityNeeds,
                request.ContentTypes);
            
            var result = await _kernel.InvokePromptAsync(prompt);
            
            _logger.LogInformation("Content discovery completed successfully for author: {AuthorName}", request.AuthorName);
            return result.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error discovering content for author: {AuthorName}", request.AuthorName);
            throw;
        }
    }

    /// <summary>
    /// Creates personalized learning journey with accessibility and cultural considerations.
    /// </summary>
    public async Task<string> CreateLearningJourneyAsync(LearningJourneyRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        
        if (string.IsNullOrWhiteSpace(request.Topic))
            throw new ArgumentException("Learning topic cannot be empty", nameof(request));

        try
        {
            _logger.LogInformation("Creating learning journey for topic: {Topic}, Level: {CurrentLevel} to {TargetLevel}", 
                request.Topic, request.CurrentLevel, request.TargetLevel);

            var prompt = PromptTemplateService.CreateLearningJourneyPrompt(
                request.Topic,
                request.CurrentLevel,
                request.TargetLevel,
                request.LearningStyle,
                request.Language,
                request.AccessibilityNeeds,
                request.TimeConstraints);
            
            var result = await _kernel.InvokePromptAsync(prompt);
            
            _logger.LogInformation("Learning journey created successfully for topic: {Topic}", request.Topic);
            return result.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating learning journey for topic: {Topic}", request.Topic);
            throw;
        }
    }

    /// <summary>
    /// Assesses content quality with comprehensive accessibility and inclusivity evaluation.
    /// </summary>
    public async Task<string> AssessContentQualityAsync(ContentQualityRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        
        if (string.IsNullOrWhiteSpace(request.ContentUrl))
            throw new ArgumentException("Content URL cannot be empty", nameof(request));

        try
        {
            _logger.LogInformation("Assessing content quality for URL: {ContentUrl}", request.ContentUrl);

            var prompt = PromptTemplateService.CreateContentQualityPrompt(
                request.ContentUrl,
                request.ContentType,
                request.TargetAudience);
            
            var result = await _kernel.InvokePromptAsync(prompt);
            
            _logger.LogInformation("Content quality assessment completed for URL: {ContentUrl}", request.ContentUrl);
            return result.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error assessing content quality for URL: {ContentUrl}", request.ContentUrl);
            throw;
        }
    }
}