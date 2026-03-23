using Microsoft.Extensions.DependencyInjection;

namespace ProductDiscovery.Agents;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAgents(this IServiceCollection services)
    {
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
