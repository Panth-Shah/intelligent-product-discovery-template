using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.SemanticKernel;
using ProductDiscovery.Agents;
using ProductDiscovery.Persistence;
using ProductDiscovery.Search;

var host = new HostBuilder()
    .ConfigureFunctionsWebApplication()
    .ConfigureServices((context, services) =>
    {
        services.AddApplicationInsightsTelemetryWorkerService();
        services.ConfigureFunctionsApplicationInsights();

        services.AddCosmosDbPersistence();
        services.AddSearchProviders();
        services.AddAgents();

        var openAiKey = context.Configuration["OpenAI:ApiKey"];
        var openAiModel = context.Configuration["OpenAI:Model"] ?? "gpt-4o-mini";

        if (!string.IsNullOrEmpty(openAiKey))
        {
            var kernelBuilder = Kernel.CreateBuilder();
            kernelBuilder.AddOpenAIChatCompletion(openAiModel, openAiKey);
            services.AddSingleton(kernelBuilder.Build());
        }
        else
        {
            services.AddSingleton<Kernel>(sp => Kernel.CreateBuilder().Build());
        }
    })
    .Build();

host.Run();
