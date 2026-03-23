using System.Diagnostics;
using Microsoft.Extensions.Logging;
using ProductDiscovery.Contracts.Models;
using ProductDiscovery.Contracts.Search;
using ProductDiscovery.Persistence.Repositories;

namespace ProductDiscovery.Search.Providers;

public sealed class CosmosDbSearchProvider : ISearchProvider
{
    private readonly ProductRepository _productRepository;
    private readonly ILogger<CosmosDbSearchProvider> _logger;

    public string ProviderName => "CosmosDb";

    public CosmosDbSearchProvider(ProductRepository productRepository, ILogger<CosmosDbSearchProvider> logger)
    {
        _productRepository = productRepository;
        _logger = logger;
    }

    public async Task<RetrievalCandidateSet> SearchAsync(SearchCriteria criteria, SearchOptions options,
        CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();

        decimal? maxPrice = null;
        if (criteria.StructuredFilters.TryGetValue("maxPrice", out var mp))
            maxPrice = Convert.ToDecimal(mp);

        string? brand = null;
        if (criteria.StructuredFilters.TryGetValue("brand", out var b))
            brand = b.ToString();

        var products = await _productRepository.SearchAsync(
            category: criteria.CategoryIntent,
            maxPrice: maxPrice,
            brand: brand,
            inStock: true,
            top: options.CandidatePoolSize,
            ct: ct);

        if (!string.IsNullOrWhiteSpace(criteria.SemanticQueryText))
        {
            products = RankByKeywordRelevance(products, criteria.SemanticQueryText);
        }

        sw.Stop();

        var candidates = products.Select((p, i) => new RetrievalCandidate
        {
            ProductId = p.ProductId,
            Title = p.Title,
            Brand = p.Brand,
            Category = p.Category,
            Price = p.Price,
            RawScore = products.Count > 0 ? 1.0 - (i / (double)products.Count) : 0,
            NormalizedScore = products.Count > 0 ? 1.0 - (i / (double)products.Count) : 0,
            MatchedAttributes = GetMatchedAttributes(p, criteria),
            InStock = p.Availability.InStock,
            Rating = p.Rating,
            ShippingDays = p.Shipping?.EstimatedDays,
            Description = p.Description,
            Attributes = p.Attributes,
            Tags = p.Tags
        }).ToList();

        return new RetrievalCandidateSet
        {
            Candidates = candidates,
            RetrievalMode = "structured_keyword",
            ProviderName = ProviderName,
            TotalMatches = candidates.Count,
            LatencyMs = sw.ElapsedMilliseconds
        };
    }

    public Task<ProviderCapabilities> GetCapabilitiesAsync(CancellationToken ct = default)
    {
        return Task.FromResult(new ProviderCapabilities
        {
            ProviderName = ProviderName,
            SupportsKeywordSearch = true,
            SupportsSemanticSearch = false,
            SupportsVectorSearch = false,
            SupportsHybridSearch = false,
            SupportsFacets = false,
            SupportsExplainabilityMetadata = false
        });
    }

    public Task<bool> IsHealthyAsync(CancellationToken ct = default) => Task.FromResult(true);

    private static List<Product> RankByKeywordRelevance(List<Product> products, string queryText)
    {
        var keywords = queryText.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);

        return products
            .Select(p =>
            {
                var text = $"{p.Title} {p.Description} {string.Join(" ", p.Tags ?? [])}".ToLowerInvariant();
                var score = keywords.Count(k => text.Contains(k));
                return (Product: p, Score: score);
            })
            .OrderByDescending(x => x.Score)
            .ThenByDescending(x => x.Product.Rating)
            .Select(x => x.Product)
            .ToList();
    }

    private static List<string> GetMatchedAttributes(Product product, SearchCriteria criteria)
    {
        var matched = new List<string>();
        if (criteria.CategoryIntent != null &&
            product.Category.Equals(criteria.CategoryIntent, StringComparison.OrdinalIgnoreCase))
            matched.Add("CATEGORY_MATCH");
        if (criteria.StructuredFilters.ContainsKey("maxPrice") && product.Price <= Convert.ToDecimal(criteria.StructuredFilters["maxPrice"]))
            matched.Add("PRICE_WITHIN_BUDGET");
        if (product.Availability.InStock)
            matched.Add("IN_STOCK");
        return matched;
    }
}
