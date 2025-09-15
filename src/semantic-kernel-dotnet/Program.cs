using Microsoft.SemanticKernel;
using SemanticKernel.ContentDiscovery.Services;
using SemanticKernel.ContentDiscovery.Plugins;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { 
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

// Configure Semantic Kernel
builder.Services.AddKernel();

// Configure OpenAI (get from configuration or environment variables)
var openAIApiKey = builder.Configuration["OpenAI:ApiKey"] ?? 
                   Environment.GetEnvironmentVariable("OPENAI_API_KEY") ?? 
                   "your-openai-api-key-here";

var openAIModelId = builder.Configuration["OpenAI:ModelId"] ?? "gpt-4";

if (openAIApiKey != "your-openai-api-key-here")
{
    builder.Services.AddOpenAIChatCompletion(openAIModelId, openAIApiKey);
}

// Add plugins to the kernel
builder.Services.AddSingleton<ContentDiscoveryPlugin>();
builder.Services.AddSingleton<LearningJourneyPlugin>();
builder.Services.AddSingleton<MicrosoftLearnMCPPlugin>();

// Add HttpClient for MCP plugin
builder.Services.AddHttpClient<MicrosoftLearnMCPPlugin>();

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
    var mcpPlugin = scope.ServiceProvider.GetRequiredService<MicrosoftLearnMCPPlugin>();
    
    kernel.Plugins.AddFromObject(contentPlugin, "ContentDiscovery");
    kernel.Plugins.AddFromObject(journeyPlugin, "LearningJourney");
    kernel.Plugins.AddFromObject(mcpPlugin, "MicrosoftLearnMCP");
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

app.UseHttpsRedirection();
app.UseCors("AllowAll");
app.UseRouting();

app.MapControllers();

// Health check endpoint
app.MapGet("/health", () => new { 
    status = "healthy", 
    timestamp = DateTime.UtcNow,
    service = "Microsoft Learn Content Discovery - Semantic Kernel C#",
    version = "1.0.0"
});

app.Run();
