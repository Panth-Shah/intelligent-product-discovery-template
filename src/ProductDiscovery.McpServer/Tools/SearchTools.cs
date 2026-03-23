using ProductDiscovery.Contracts.Search;
using ProductDiscovery.Search;

namespace ProductDiscovery.McpServer.Tools;

public static class SearchTools
{
    public static void MapEndpoints(WebApplication app)
    {
        var group = app.MapGroup("/mcp/search").WithTags("Search MCP");

        group.MapPost("/products", async (SearchProductsRequest request, SearchProviderFactory factory) =>
        {
            var provider = factory.GetConfiguredProvider(request.Options?.ProviderOverride);

            var criteria = new SearchCriteria
            {
                CategoryIntent = request.Criteria.CategoryIntent,
                StructuredFilters = request.Criteria.StructuredFilters,
                SemanticQueryText = request.Criteria.SemanticQueryText,
                PreferenceBoosts = request.Criteria.PreferenceBoosts
            };

            var options = new SearchOptions
            {
                CandidatePoolSize = request.Options?.CandidatePoolSize ?? 50,
                TimeoutMs = request.Options?.TimeoutMs ?? 5000,
                FallbackEnabled = request.Options?.FallbackEnabled ?? true
            };

            var results = await provider.SearchAsync(criteria, options);
            return Results.Ok(results);
        });

        group.MapGet("/capabilities", async (SearchProviderFactory factory) =>
        {
            var provider = factory.GetConfiguredProvider();
            var capabilities = await provider.GetCapabilitiesAsync();
            return Results.Ok(capabilities);
        });

        group.MapGet("/health", async (SearchProviderFactory factory) =>
        {
            var provider = factory.GetConfiguredProvider();
            var healthy = await provider.IsHealthyAsync();
            return Results.Ok(new { provider = provider.ProviderName, healthy, timestamp = DateTimeOffset.UtcNow });
        });
    }

    public record SearchProductsRequest(SearchCriteria Criteria, SearchOptions? Options = null);
}
