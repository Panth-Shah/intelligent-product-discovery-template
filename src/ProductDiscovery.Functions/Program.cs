using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ProductDiscovery.Agents;
using ProductDiscovery.Persistence;
using ProductDiscovery.Search;
using ProductDiscovery.Workflow;

var host = new HostBuilder()
    .ConfigureFunctionsWebApplication()
    .ConfigureServices((context, services) =>
    {
        services.AddApplicationInsightsTelemetryWorkerService();
        services.ConfigureFunctionsApplicationInsights();

        services.AddCosmosDbPersistence();
        services.AddSearchProviders();
        services.Configure<ProductDiscoveryAiOptions>(
            context.Configuration.GetSection(ProductDiscoveryAiOptions.SectionName));
        services.AddAgents();
        services.AddProductDiscoveryWorkflow();
    })
    .Build();

host.Run();
