using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using Microsoft.Azure.Cosmos;
using AzureUpdatesGenerator.Services;
using Azure.Identity;

var host = new HostBuilder()
    .ConfigureFunctionsWorkerDefaults()
    .ConfigureServices((context, services) =>
    {
        // Configuration
        var configuration = context.Configuration;
        
        // Application Insights
        services.AddApplicationInsightsTelemetryWorkerService();
        
        // HTTP Client
        services.AddHttpClient();
        
        // Azure Services
        services.AddSingleton<DefaultAzureCredential>();
        
        // Cosmos DB Client
        services.AddSingleton<CosmosClient>(provider =>
        {
            var credential = provider.GetRequiredService<DefaultAzureCredential>();
            var endpoint = configuration["CosmosDB:Endpoint"];
            
            if (string.IsNullOrEmpty(endpoint))
            {
                throw new InvalidOperationException("CosmosDB endpoint not configured");
            }
            
            var cosmosOptions = new CosmosClientOptions
            {
                ConnectionMode = ConnectionMode.Direct,
                ConsistencyLevel = ConsistencyLevel.Session,
                SerializerOptions = new CosmosSerializationOptions
                {
                    PropertyNamingPolicy = CosmosPropertyNamingPolicy.CamelCase
                }
            };
            
            return new CosmosClient(endpoint, credential, cosmosOptions);
        });
        
        // Semantic Kernel - simplified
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
            
            return builder.Build();
        });
        
        // Application Services - simplified with Semantic Kernel enhancement
        services.AddScoped<IAzureUpdatesService, AzureUpdatesService>();
        services.AddScoped<IRssParsingService, RssParsingService>();
        services.AddScoped<IContentAnalysisService, ContentAnalysisService>();
        services.AddScoped<ICosmosDbService, CosmosDbService>();
    })
    .Build();

host.Run();