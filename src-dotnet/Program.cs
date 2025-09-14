using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using AzureUpdatesGenerator.Services;
using AzureUpdatesGenerator.Plugins;
using Azure.Identity;
using Microsoft.Graph;

var host = new HostBuilder()
    .ConfigureFunctionsWorkerDefaults()
    .ConfigureServices((context, services) =>
    {
        // Configuration
        var configuration = context.Configuration;
        
        // Application Insights
        services.AddApplicationInsightsTelemetryWorkerService();
        services.ConfigureFunctionsApplicationInsights();
        
        // HTTP Client
        services.AddHttpClient();
        
        // Azure Services
        services.AddSingleton<DefaultAzureCredential>();
        
        // Microsoft Graph
        services.AddSingleton<GraphServiceClient>(provider =>
        {
            var credential = provider.GetRequiredService<DefaultAzureCredential>();
            return new GraphServiceClient(credential);
        });
        
        // Semantic Kernel
        services.AddSingleton<Kernel>(provider =>
        {
            var logger = provider.GetRequiredService<ILogger<Program>>();
            var credential = provider.GetRequiredService<DefaultAzureCredential>();
            
            var builder = Kernel.CreateBuilder();
            
            // Add Azure OpenAI
            var endpoint = configuration["AzureOpenAI:Endpoint"];
            var deploymentName = configuration["AzureOpenAI:DeploymentName"] ?? "gpt-4o";
            
            if (!string.IsNullOrEmpty(endpoint))
            {
                builder.AddAzureOpenAIChatCompletion(deploymentName, endpoint, credential);
                logger.LogInformation("Added Azure OpenAI chat completion service");
            }
            else
            {
                logger.LogWarning("Azure OpenAI endpoint not configured");
            }
            
            // Add enterprise services
            builder.Services.AddLogging(services => services.AddConsole().SetMinimumLevel(LogLevel.Information));
            
            // Add plugins
            builder.Plugins.AddFromType<RssAnalysisPlugin>();
            builder.Plugins.AddFromType<ContentEnrichmentPlugin>();
            builder.Plugins.AddFromType<PowerPointGenerationPlugin>();
            
            return builder.Build();
        });
        
        // Application Services
        services.AddScoped<IAzureUpdatesOrchestrator, AzureUpdatesOrchestrator>();
        services.AddScoped<IRssParsingService, RssParsingService>();
        services.AddScoped<IPresentationService, PresentationService>();
        services.AddScoped<INotificationService, NotificationService>();
    })
    .Build();

host.Run();