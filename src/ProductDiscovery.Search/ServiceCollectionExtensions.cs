using Microsoft.Extensions.DependencyInjection;
using ProductDiscovery.Contracts.Search;
using ProductDiscovery.Search.Providers;

namespace ProductDiscovery.Search;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddSearchProviders(this IServiceCollection services)
    {
        services.AddSingleton<ISearchProvider, CosmosDbSearchProvider>();
        services.AddSingleton<ISearchProvider, AzureAISearchProvider>();
        services.AddSingleton<SearchProviderFactory>();
        return services;
    }
}
