using Microsoft.Extensions.Logging;
using ProductDiscovery.Contracts.Search;
using ProductDiscovery.Contracts.Workflow;
using ProductDiscovery.Search;

namespace ProductDiscovery.Agents;

public sealed class RetrievalAgent
{
    private readonly SearchProviderFactory _providerFactory;
    private readonly ILogger<RetrievalAgent> _logger;

    public RetrievalAgent(SearchProviderFactory providerFactory, ILogger<RetrievalAgent> logger)
    {
        _providerFactory = providerFactory;
        _logger = logger;
    }

    public async Task<RetrievalCandidateSet> RetrieveAsync(EnrichedSearchCriteria enriched,
        CancellationToken ct = default)
    {
        var provider = _providerFactory.GetConfiguredProvider();
        _logger.LogInformation("Executing retrieval with provider: {Provider}", provider.ProviderName);

        var criteria = new SearchCriteria
        {
            CategoryIntent = enriched.CategoryIntent,
            SemanticQueryText = enriched.SemanticQueryText,
            StructuredFilters = new Dictionary<string, object>(enriched.StructuredFilters),
            PreferenceBoosts = enriched.PreferenceBoosts.Select(b => b.Name).ToList()
        };

        if (enriched.InStockOnly)
            criteria.StructuredFilters["inStock"] = true;

        var options = new SearchOptions
        {
            CandidatePoolSize = 50,
            TimeoutMs = 5000,
            FallbackEnabled = true
        };

        try
        {
            var results = await provider.SearchAsync(criteria, options, ct);

            if (enriched.PreferredBrands.Count > 0)
            {
                results.Candidates = results.Candidates
                    .OrderByDescending(c => enriched.PreferredBrands
                        .Any(b => b.Equals(c.Brand, StringComparison.OrdinalIgnoreCase)) ? 1 : 0)
                    .ThenByDescending(c => c.NormalizedScore)
                    .ToList();
            }

            if (enriched.MaxShippingDays.HasValue)
            {
                results.Candidates = results.Candidates
                    .Where(c => c.ShippingDays == null || c.ShippingDays <= enriched.MaxShippingDays)
                    .ToList();
            }

            _logger.LogInformation("Retrieved {Count} candidates in {Latency}ms via {Provider}",
                results.Candidates.Count, results.LatencyMs, results.ProviderName);

            return results;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Primary search failed, attempting fallback");
            return new RetrievalCandidateSet
            {
                Candidates = [],
                RetrievalMode = "failed",
                ProviderName = provider.ProviderName,
                TotalMatches = 0,
                LatencyMs = 0
            };
        }
    }
}
