using Microsoft.Extensions.DependencyInjection;

namespace ProductDiscovery.Workflow;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddProductDiscoveryWorkflow(this IServiceCollection services)
    {
        services.AddSingleton<ProductDiscoveryWorkflowRunner>();
        services.AddSingleton<IProductDiscoveryWorkflowDispatcher, ProductDiscoveryWorkflowDispatcher>();
        return services;
    }
}
