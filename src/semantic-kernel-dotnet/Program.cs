using Microsoft.SemanticKernel;
using SemanticKernel.ContentDiscovery.Services;
using SemanticKernel.ContentDiscovery.Plugins;
using SemanticKernel.ContentDiscovery.HealthChecks;
using Azure.Identity;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.HttpOverrides;
using System.Collections;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;
using Serilog.Events;
using Serilog.Context;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog for structured logging
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.SemanticKernel", LogEventLevel.Information)
    .Enrich.FromLogContext()
    .Enrich.WithMachineName()
    .Enrich.WithEnvironmentName()
    .Enrich.WithProcessId()
    .Enrich.WithThreadId()
    .Enrich.WithCorrelationId()
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {SourceContext}: {Message:lj} {Properties}{NewLine}{Exception}")
    .WriteTo.ApplicationInsights(builder.Configuration.GetConnectionString("ApplicationInsights"), TelemetryConverter.Traces)
    .CreateLogger();

builder.Host.UseSerilog();

// Activity Source for Semantic Kernel observability
var activitySource = new ActivitySource("SemanticKernel.ContentDiscovery");
builder.Services.AddSingleton(activitySource);

// Custom Meter for business metrics
var meter = new Meter("SemanticKernel.ContentDiscovery");
builder.Services.AddSingleton(meter);

// OpenTelemetry Configuration
builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing
        .SetResourceBuilder(ResourceBuilder.CreateDefault()
            .AddService("microsoft-learn-content-discovery", "1.0.0")
            .AddAttributes(new Dictionary<string, object>
            {
                ["deployment.environment"] = builder.Environment.EnvironmentName,
                ["service.namespace"] = "microsoft.learn.ai",
                ["service.instance.id"] = Environment.MachineName
            }))
        .AddSource("Microsoft.SemanticKernel")
        .AddSource("SemanticKernel.ContentDiscovery")
        .AddSource("ModelContextProtocol")
        .AddAspNetCoreInstrumentation(options =>
        {
            options.RecordException = true;
        })
        .AddHttpClientInstrumentation(options =>
        {
            options.RecordException = true;
            options.FilterHttpRequestMessage = req => !req.RequestUri?.ToString().Contains("telemetry") == true;
        })
        .AddConsoleExporter()
        .AddOtlpExporter()) // For Application Insights and other OTLP-compatible systems
    .WithMetrics(metrics => metrics
        .SetResourceBuilder(ResourceBuilder.CreateDefault()
            .AddService("microsoft-learn-content-discovery", "1.0.0"))
        .AddMeter("Microsoft.SemanticKernel")
        .AddMeter("SemanticKernel.ContentDiscovery")
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddConsoleExporter()
        .AddOtlpExporter());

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

// Health Checks
builder.Services.AddScoped<SemanticKernelHealthCheck>();
builder.Services.AddScoped<AzureOpenAIHealthCheck>();
builder.Services.AddScoped<ExternalServicesHealthCheck>();

builder.Services.AddHealthChecks()
    .AddCheck<SemanticKernelHealthCheck>("semantic-kernel")
    .AddCheck<AzureOpenAIHealthCheck>("azure-openai")
    .AddCheck<ExternalServicesHealthCheck>("external-services");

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

// Add new agentic plugin for enhanced learning experience
builder.Services.AddSingleton<AgenticLearningPlugin>();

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
    
    // Register new agentic plugin
    var agenticPlugin = scope.ServiceProvider.GetRequiredService<AgenticLearningPlugin>();

    kernel.Plugins.AddFromObject(contentPlugin, "ContentDiscovery");
    kernel.Plugins.AddFromObject(journeyPlugin, "LearningJourney");
    kernel.Plugins.AddFromObject(quizPlugin, "QuizGeneration");
    kernel.Plugins.AddFromObject(mcpPlugin, "MicrosoftLearnMCP");
    kernel.Plugins.AddFromObject(bravePlugin, "BraveSearch");
    kernel.Plugins.AddFromObject(mvpPlugin, "MvpDirectory");
    
    // Register agentic plugin for enhanced learning experience
    kernel.Plugins.AddFromObject(agenticPlugin, "AgenticLearning");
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

// Add correlation ID middleware for tracing
app.Use(async (context, next) =>
{
    var correlationId = context.Request.Headers["X-Correlation-ID"].FirstOrDefault() 
                       ?? context.Request.Headers["X-Request-ID"].FirstOrDefault()
                       ?? Guid.NewGuid().ToString();
    
    context.Response.Headers["X-Correlation-ID"] = correlationId;
    
    using var activity = activitySource.StartActivity("HTTP Request");
    activity?.SetTag("http.correlation_id", correlationId);
    activity?.SetTag("http.method", context.Request.Method);
    activity?.SetTag("http.path", context.Request.Path);
    
    await next.Invoke();
});

app.UseRouting();

app.MapControllers();

// Root route for liveness/readiness probes
app.MapGet("/", () => Results.Ok(new { status = "ok" }));

// Health check endpoint with detailed diagnostics
app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        var result = new
        {
            status = report.Status.ToString(),
            timestamp = DateTime.UtcNow,
            duration = report.TotalDuration.TotalMilliseconds,
            checks = report.Entries.ToDictionary(
                kvp => kvp.Key,
                kvp => new
                {
                    status = kvp.Value.Status.ToString(),
                    duration = kvp.Value.Duration.TotalMilliseconds,
                    description = kvp.Value.Description,
                    data = kvp.Value.Data
                })
        };
        await context.Response.WriteAsync(System.Text.Json.JsonSerializer.Serialize(result));
    },
    ResultStatusCodes =
    {
        [Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Healthy] = StatusCodes.Status200OK,
        [Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Degraded] = StatusCodes.Status200OK,
        [Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Unhealthy] = StatusCodes.Status503ServiceUnavailable
    }
});

// Legacy health endpoint for backward compatibility
app.MapGet("/health/legacy", (IServiceProvider serviceProvider) =>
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
