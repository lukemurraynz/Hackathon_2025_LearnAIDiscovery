using Microsoft.SemanticKernel;
using SemanticKernel.ContentDiscovery.Services;
using SemanticKernel.ContentDiscovery.Plugins;
using Azure.Identity;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.HttpOverrides;
using System.Collections;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title = "Microsoft Learn Content Discovery API",
        Version = "v1",
        Description = "AI-powered content discovery system using Semantic Kernel C#"
    });
});

// Configure CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Behind Azure reverse proxies (SWA -> Container Apps), honor X-Forwarded-* headers
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    // Accept forwarded headers from any proxy (Container Apps front-ends);
    // clear KnownNetworks/Proxies so they're not required to match
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

// Configure Semantic Kernel
builder.Services.AddKernel();

// Configure logging first
builder.Logging.AddConsole().AddDebug();

// Configure AI service with priority: Azure OpenAI (API Key/Managed Identity) > OpenAI (API Key)
var azureOpenAIEndpoint = builder.Configuration["AzureOpenAI:Endpoint"] ??
                         Environment.GetEnvironmentVariable("AZURE_OPENAI_ENDPOINT");

var azureOpenAIApiKey = builder.Configuration["AzureOpenAI:ApiKey"] ??
                       Environment.GetEnvironmentVariable("AZURE_OPENAI_API_KEY");

var azureOpenAIModelId = builder.Configuration["AzureOpenAI:ModelId"] ??
                        Environment.GetEnvironmentVariable("AZURE_OPENAI_MODEL_ID") ??
                        "gpt-4o";

var openAIApiKey = builder.Configuration["OpenAI:ApiKey"] ??
                  Environment.GetEnvironmentVariable("OPENAI_API_KEY");

var openAIModelId = builder.Configuration["OpenAI:ModelId"] ?? "gpt-35-turbo";

// Multi-model deployments (optional)
var deploymentsJson = Environment.GetEnvironmentVariable("AZURE_OPENAI_DEPLOYMENTS");
List<(string name, string model, string version)> deploymentList = new();
if (!string.IsNullOrWhiteSpace(deploymentsJson))
{
    try
    {
        using var doc = JsonDocument.Parse(deploymentsJson);
        foreach (var element in doc.RootElement.EnumerateArray())
        {
            var name = element.TryGetProperty("name", out var n) ? n.GetString() ?? string.Empty : string.Empty;
            var model = element.TryGetProperty("modelName", out var mn) ? mn.GetString() ?? string.Empty : string.Empty;
            var version = element.TryGetProperty("modelVersion", out var mv) ? mv.GetString() ?? string.Empty : string.Empty;
            if (!string.IsNullOrEmpty(name) && !string.IsNullOrEmpty(model))
            {
                deploymentList.Add((name, model, version));
            }
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Failed to parse AZURE_OPENAI_DEPLOYMENTS: {ex.Message}");
    }
}

// Try Azure OpenAI with API key first, then Managed Identity
if (!string.IsNullOrEmpty(azureOpenAIEndpoint))
{
    try
    {
        if (!string.IsNullOrEmpty(azureOpenAIApiKey))
        {
            // Use Azure OpenAI with API key
            builder.Services.AddAzureOpenAIChatCompletion(
                azureOpenAIModelId,
                azureOpenAIEndpoint,
                azureOpenAIApiKey);
            
            Console.WriteLine("Configured Azure OpenAI with API key authentication");
        }
        else
        {
            // Use Azure OpenAI with Managed Identity
            builder.Services.AddAzureOpenAIChatCompletion(
                azureOpenAIModelId,
                azureOpenAIEndpoint,
                new DefaultAzureCredential());

            Console.WriteLine("Configured Azure OpenAI with Managed Identity authentication");
        }

        // Register embedding model if available in deployment list
        // Placeholder: embedding model available? (Skipping automatic registration due to preview API warning)
        var embeddingCandidate = deploymentList.FirstOrDefault(d => d.model.Contains("embedding", StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrEmpty(embeddingCandidate.model))
        {
            Console.WriteLine($"Embedding deployment detected ('{embeddingCandidate.name}' - {embeddingCandidate.model}); implement registration when stable API available.");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Failed to configure Azure OpenAI with Managed Identity: {ex.Message}");
        Console.WriteLine("Falling back to OpenAI API key...");

        // Fallback to OpenAI with API key
        if (!string.IsNullOrEmpty(openAIApiKey) && openAIApiKey != "your-openai-api-key-here")
        {
            builder.Services.AddOpenAIChatCompletion(openAIModelId, openAIApiKey);
            Console.WriteLine("Configured OpenAI with API key authentication as fallback");
        }
        else
        {
            Console.WriteLine("ERROR: No valid AI service configuration found. Please configure either Azure OpenAI endpoint or OpenAI API key.");
        }
    }
}
else if (!string.IsNullOrEmpty(openAIApiKey) && openAIApiKey != "your-openai-api-key-here")
{
    // Use OpenAI with API key if Azure OpenAI is not configured
    builder.Services.AddOpenAIChatCompletion(openAIModelId, openAIApiKey);
    Console.WriteLine("Configured OpenAI with API key authentication");
}
else
{
    Console.WriteLine("WARNING: No AI service configured. Please set either AZURE_OPENAI_ENDPOINT or OPENAI_API_KEY environment variable.");
}

// Add plugins to the kernel
builder.Services.AddSingleton<ContentDiscoveryPlugin>();
builder.Services.AddSingleton<LearningJourneyPlugin>();
builder.Services.AddSingleton<QuizGenerationPlugin>();
builder.Services.AddSingleton<MicrosoftLearnMCPPlugin>();
builder.Services.AddSingleton<BraveSearchPlugin>();
builder.Services.AddSingleton<MvpDirectoryPlugin>();

// Add agentic plugins for enhanced learning experience
builder.Services.AddSingleton<AgenticLearningPlugin>();
builder.Services.AddSingleton<AccessibilityCoachPlugin>();
builder.Services.AddSingleton<CulturalIntelligencePlugin>();

// Add HttpClient for MCP plugin
builder.Services.AddHttpClient<MicrosoftLearnMCPPlugin>();
builder.Services.AddHttpClient<BraveSearchPlugin>();
builder.Services.AddHttpClient<MvpDirectoryPlugin>();
// Default HttpClient factory for general outbound calls (RSS/Atom discovery, etc.)
builder.Services.AddHttpClient();

// Register application services
builder.Services.AddScoped<ContentDiscoveryKernelService>();

// Configure logging
builder.Services.AddLogging(logging =>
{
    logging.AddConsole();
    logging.AddDebug();
});

var app = builder.Build();

// Configure plugins in the kernel
using (var scope = app.Services.CreateScope())
{
    var kernel = scope.ServiceProvider.GetRequiredService<Kernel>();
    var contentPlugin = scope.ServiceProvider.GetRequiredService<ContentDiscoveryPlugin>();
    var journeyPlugin = scope.ServiceProvider.GetRequiredService<LearningJourneyPlugin>();
    var quizPlugin = scope.ServiceProvider.GetRequiredService<QuizGenerationPlugin>();
    var mcpPlugin = scope.ServiceProvider.GetRequiredService<MicrosoftLearnMCPPlugin>();
    var bravePlugin = scope.ServiceProvider.GetRequiredService<BraveSearchPlugin>();
    var mvpPlugin = scope.ServiceProvider.GetRequiredService<MvpDirectoryPlugin>();
    
    // Register agentic plugins for enhanced learning experience
    var agenticPlugin = scope.ServiceProvider.GetRequiredService<AgenticLearningPlugin>();
    var accessibilityPlugin = scope.ServiceProvider.GetRequiredService<AccessibilityCoachPlugin>();
    var culturalPlugin = scope.ServiceProvider.GetRequiredService<CulturalIntelligencePlugin>();

    kernel.Plugins.AddFromObject(contentPlugin, "ContentDiscovery");
    kernel.Plugins.AddFromObject(journeyPlugin, "LearningJourney");
    kernel.Plugins.AddFromObject(quizPlugin, "QuizGeneration");
    kernel.Plugins.AddFromObject(mcpPlugin, "MicrosoftLearnMCP");
    kernel.Plugins.AddFromObject(bravePlugin, "BraveSearch");
    kernel.Plugins.AddFromObject(mvpPlugin, "MvpDirectory");
    
    // Register agentic plugins for enhanced accessibility and cultural intelligence
    kernel.Plugins.AddFromObject(agenticPlugin, "AgenticLearning");
    kernel.Plugins.AddFromObject(accessibilityPlugin, "AccessibilityCoach");
    kernel.Plugins.AddFromObject(culturalPlugin, "CulturalIntelligence");
}

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Content Discovery API v1");
        c.RoutePrefix = string.Empty; // Serve Swagger UI at root
    });
}

// Apply forwarded headers BEFORE redirection & auth
app.UseForwardedHeaders();
app.UseHttpsRedirection();
app.UseCors("AllowAll");
app.UseRouting();

app.MapControllers();

// Root route for liveness/readiness probes
app.MapGet("/", () => Results.Ok(new { status = "ok" }));

// Health check endpoint
app.MapGet("/health", (IServiceProvider serviceProvider) =>
{
    var config = serviceProvider.GetRequiredService<IConfiguration>();
    var azureEndpoint = config["AzureOpenAI:Endpoint"] ?? Environment.GetEnvironmentVariable("AZURE_OPENAI_ENDPOINT");
    var openAIKey = config["OpenAI:ApiKey"] ?? Environment.GetEnvironmentVariable("OPENAI_API_KEY");

    var aiServiceType = !string.IsNullOrEmpty(azureEndpoint) ? "Azure OpenAI (Managed Identity)" :
                       (!string.IsNullOrEmpty(openAIKey) && openAIKey != "your-openai-api-key-here") ? "OpenAI (API Key)" :
                       "Not Configured";

    return new
    {
        status = "healthy",
        timestamp = DateTime.UtcNow,
        service = "Microsoft Learn Content Discovery - Semantic Kernel C#",
        version = "1.0.0",
        aiService = aiServiceType,
        managedIdentity = !string.IsNullOrEmpty(azureEndpoint)
    };
});

app.Run();
