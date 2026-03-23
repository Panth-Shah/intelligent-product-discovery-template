using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using ProductDiscovery.Contracts.Search;

namespace ProductDiscovery.Search;

public sealed class SearchProviderFactory
{
    private readonly IConfiguration _configuration;
    private readonly IEnumerable<ISearchProvider> _providers;
    private readonly ILogger<SearchProviderFactory> _logger;

    public SearchProviderFactory(IConfiguration configuration, IEnumerable<ISearchProvider> providers,
        ILogger<SearchProviderFactory> logger)
    {
        _configuration = configuration;
        _providers = providers;
        _logger = logger;
    }

    public ISearchProvider GetConfiguredProvider(string? overrideProvider = null)
    {
        var providerName = overrideProvider
            ?? _configuration["Search:Provider"]
            ?? "CosmosDb";

        var provider = _providers.FirstOrDefault(p =>
            p.ProviderName.Equals(providerName, StringComparison.OrdinalIgnoreCase));

        if (provider is null)
        {
            _logger.LogWarning("Provider '{Provider}' not found, falling back to first available", providerName);
            provider = _providers.First();
        }

        _logger.LogInformation("Using search provider: {Provider}", provider.ProviderName);
        return provider;
    }
}
