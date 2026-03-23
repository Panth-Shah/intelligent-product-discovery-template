using Microsoft.Extensions.DependencyInjection;
using ProductDiscovery.Persistence.Repositories;

namespace ProductDiscovery.Persistence;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddCosmosDbPersistence(this IServiceCollection services)
    {
        services.AddSingleton<CosmosDbService>();
        services.AddSingleton<UserProfileRepository>();
        services.AddSingleton<SessionRepository>();
        services.AddSingleton<SessionMessageRepository>();
        services.AddSingleton<SessionSummaryRepository>();
        services.AddSingleton<WorkflowExecutionRepository>();
        services.AddSingleton<RecommendationAuditRepository>();
        services.AddSingleton<ProductRepository>();
        return services;
    }
}
