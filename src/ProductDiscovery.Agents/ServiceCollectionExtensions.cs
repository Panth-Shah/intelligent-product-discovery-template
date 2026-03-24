using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ProductDiscovery.Agents;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAgents(this IServiceCollection services)
    {
        services.TryAddSingleton<IProductDiscoveryAgentFactory, ProductDiscoveryAgentFactory>();
        services.AddSingleton<SessionContextAgent>();
        services.AddSingleton<QueryParserAgent>();
        services.AddSingleton<PreferenceEnrichmentAgent>();
        services.AddSingleton<RetrievalAgent>();
        services.AddSingleton<RankingAgent>();
        services.AddSingleton<ExplanationAgent>();
        services.AddSingleton<ResponseComposerAgent>();
        services.AddSingleton<MemoryManagementAgent>();
        return services;
    }
}
