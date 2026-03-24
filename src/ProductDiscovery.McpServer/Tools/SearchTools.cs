using System.ComponentModel;
using ModelContextProtocol.Server;
using ProductDiscovery.Contracts.Search;
using ProductDiscovery.Search;

namespace ProductDiscovery.McpServer.Tools;

[McpServerToolType]
public sealed class SearchTools
{
    private readonly SearchProviderFactory _factory;

    public SearchTools(SearchProviderFactory factory)
    {
        _factory = factory;
    }

    [McpServerTool, Description("Search products using the configured provider and structured criteria.")]
    public Task<RetrievalCandidateSet> SearchProductsAsync(
        [Description("Search criteria including category, semantic text, structured filters, and preference boosts.")]
        SearchCriteria criteria,
        [Description("Optional search execution options.")] SearchOptions? options = null)
    {
        var provider = _factory.GetConfiguredProvider();
        return provider.SearchAsync(criteria, options ?? new SearchOptions
        {
            CandidatePoolSize = 50,
            TimeoutMs = 5000,
            FallbackEnabled = true
        });
    }

    [McpServerTool, Description("Get capabilities for the currently configured search provider.")]
    public async Task<object> GetCapabilitiesAsync()
    {
        var provider = _factory.GetConfiguredProvider();
        return await provider.GetCapabilitiesAsync();
    }

    [McpServerTool, Description("Check whether the currently configured search provider is healthy.")]
    public async Task<object> GetHealthAsync()
    {
        var provider = _factory.GetConfiguredProvider();
        var healthy = await provider.IsHealthyAsync();
        return new { provider = provider.ProviderName, healthy, timestamp = DateTimeOffset.UtcNow };
    }
}
