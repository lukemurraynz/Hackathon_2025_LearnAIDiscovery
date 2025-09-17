using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using SemanticKernel.ContentDiscovery.Services;
using SemanticKernel.ContentDiscovery.Plugins;
using SemanticKernel.ContentDiscovery.Models;

// Minimal smoke test to exercise Brave-first discovery without hosting the Web API
var services = new ServiceCollection();
var configuration = new ConfigurationBuilder()
    .AddEnvironmentVariables()
    .Build();
services.AddSingleton<IConfiguration>(configuration);
services.AddLogging(b => b.AddConsole());
services.AddKernel();

// Plugins and HttpClients
services.AddSingleton<ContentDiscoveryPlugin>();
services.AddSingleton<LearningJourneyPlugin>();
services.AddSingleton<MicrosoftLearnMCPPlugin>();
services.AddSingleton<BraveSearchPlugin>();
services.AddSingleton<MvpDirectoryPlugin>();
services.AddHttpClient<MicrosoftLearnMCPPlugin>();
services.AddHttpClient<BraveSearchPlugin>();
services.AddHttpClient<MvpDirectoryPlugin>();

// Application service
services.AddScoped<ContentDiscoveryKernelService>();

var provider = services.BuildServiceProvider();

// Register plugins with the kernel
using (var scope = provider.CreateScope())
{
    var kernel = scope.ServiceProvider.GetRequiredService<Kernel>();
    var contentPlugin = scope.ServiceProvider.GetRequiredService<ContentDiscoveryPlugin>();
    var journeyPlugin = scope.ServiceProvider.GetRequiredService<LearningJourneyPlugin>();
    var mcpPlugin = scope.ServiceProvider.GetRequiredService<MicrosoftLearnMCPPlugin>();
    var bravePlugin = scope.ServiceProvider.GetRequiredService<BraveSearchPlugin>();
    var mvpPlugin = scope.ServiceProvider.GetRequiredService<MvpDirectoryPlugin>();

    kernel.Plugins.AddFromObject(contentPlugin, "ContentDiscovery");
    kernel.Plugins.AddFromObject(journeyPlugin, "LearningJourney");
    kernel.Plugins.AddFromObject(mcpPlugin, "MicrosoftLearnMCP");
    kernel.Plugins.AddFromObject(bravePlugin, "BraveSearch");
    kernel.Plugins.AddFromObject(mvpPlugin, "MvpDirectory");

    var svc = scope.ServiceProvider.GetRequiredService<ContentDiscoveryKernelService>();
    var req = new ChatRequest
    {
        Message = "azure container apps ingress",
        Preferences = new UserPreferences { Language = "en", CulturalContext = "global" }
    };

    var resp = await svc.ProcessChatRequestAsync(req);
    Console.WriteLine("Response:\n" + resp.Response);
    Console.WriteLine("Sources:");
    foreach (var s in resp.Sources)
    {
        Console.WriteLine("- [" + s.Source + "] " + s.Title + " -> " + s.Url);
    }

    // MVP lookup smoke test
    Console.WriteLine();
    Console.WriteLine("MVP Lookup: Luke Murray");
    try
    {
        var author = await svc.DiscoverAuthorAsync("Luke Murray");
        Console.WriteLine($"IsMvp: {author.Mvp?.IsMvp}, Profile: {author.Mvp?.ProfileUrl}");
        Console.WriteLine($"Links discovered: {author.Mvp?.Links.Count}");
    }
    catch (Exception ex)
    {
        Console.WriteLine("MVP lookup failed: " + ex.Message);
    }
}
