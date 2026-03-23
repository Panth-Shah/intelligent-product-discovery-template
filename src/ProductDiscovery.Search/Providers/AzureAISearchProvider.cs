using System.Diagnostics;
using Azure;
using Azure.Search.Documents;
using Azure.Search.Documents.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using ProductDiscovery.Contracts.Search;

namespace ProductDiscovery.Search.Providers;

public sealed class AzureAISearchProvider : ISearchProvider
{
    private readonly SearchClient? _searchClient;
    private readonly ILogger<AzureAISearchProvider> _logger;
    private readonly bool _isConfigured;

    public string ProviderName => "AzureAISearch";

    public AzureAISearchProvider(IConfiguration configuration, ILogger<AzureAISearchProvider> logger)
    {
        _logger = logger;

        var endpoint = configuration["Search:AzureAISearch:Endpoint"];
        var apiKey = configuration["Search:AzureAISearch:ApiKey"];
        var indexName = configuration["Search:AzureAISearch:IndexName"] ?? "products";

        if (!string.IsNullOrEmpty(endpoint) && !string.IsNullOrEmpty(apiKey))
        {
            _searchClient = new SearchClient(new Uri(endpoint), indexName, new AzureKeyCredential(apiKey));
            _isConfigured = true;
        }
        else
        {
            _logger.LogWarning("Azure AI Search is not configured. Provider will return empty results.");
        }
    }

    public async Task<RetrievalCandidateSet> SearchAsync(SearchCriteria criteria,
        Contracts.Search.SearchOptions options, CancellationToken ct = default)
    {
        if (!_isConfigured || _searchClient is null)
        {
            _logger.LogWarning("Azure AI Search not configured, returning empty result set");
            return new RetrievalCandidateSet
            {
                Candidates = [],
                RetrievalMode = "none",
                ProviderName = ProviderName,
                TotalMatches = 0,
                LatencyMs = 0
            };
        }

        var sw = Stopwatch.StartNew();

        var searchText = criteria.SemanticQueryText ?? "*";
        var searchOptions = new Azure.Search.Documents.SearchOptions
        {
            Size = options.CandidatePoolSize,
            IncludeTotalCount = true,
            QueryType = SearchQueryType.Simple
        };

        if (criteria.StructuredFilters.Count > 0)
        {
            var filterParts = new List<string>();
            if (criteria.StructuredFilters.TryGetValue("category", out var cat))
                filterParts.Add($"category eq '{cat}'");
            if (criteria.StructuredFilters.TryGetValue("maxPrice", out var price))
                filterParts.Add($"price le {price}");
            if (criteria.StructuredFilters.TryGetValue("brand", out var brand))
                filterParts.Add($"brand eq '{brand}'");

            filterParts.Add("availability/inStock eq true");
            searchOptions.Filter = string.Join(" and ", filterParts);
        }

        searchOptions.OrderBy.Add("rating desc");

        var response = await _searchClient.SearchAsync<SearchDocument>(searchText, searchOptions, ct);
        var candidates = new List<RetrievalCandidate>();

        await foreach (var result in response.Value.GetResultsAsync())
        {
            candidates.Add(new RetrievalCandidate
            {
                ProductId = result.Document.GetString("productId"),
                Title = result.Document.GetString("title"),
                Brand = result.Document.ContainsKey("brand") ? result.Document.GetString("brand") : null,
                Category = result.Document.GetString("category"),
                Price = (decimal)(result.Document.GetDouble("price") ?? 0),
                RawScore = result.Score ?? 0,
                NormalizedScore = result.Score ?? 0,
                InStock = true,
                MatchedAttributes = ["AZURE_AI_SEARCH"]
            });
        }

        sw.Stop();

        return new RetrievalCandidateSet
        {
            Candidates = candidates,
            RetrievalMode = "hybrid",
            ProviderName = ProviderName,
            TotalMatches = (int)(response.Value.TotalCount ?? candidates.Count),
            LatencyMs = sw.ElapsedMilliseconds
        };
    }

    public Task<ProviderCapabilities> GetCapabilitiesAsync(CancellationToken ct = default)
    {
        return Task.FromResult(new ProviderCapabilities
        {
            ProviderName = ProviderName,
            SupportsKeywordSearch = true,
            SupportsSemanticSearch = _isConfigured,
            SupportsVectorSearch = _isConfigured,
            SupportsHybridSearch = _isConfigured,
            SupportsFacets = _isConfigured,
            SupportsExplainabilityMetadata = _isConfigured
        });
    }

    public Task<bool> IsHealthyAsync(CancellationToken ct = default) => Task.FromResult(_isConfigured);
}
