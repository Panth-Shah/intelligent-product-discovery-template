namespace ProductDiscovery.McpServer.Tools;

public static class RankingPolicyTools
{
    public static void MapEndpoints(WebApplication app)
    {
        var group = app.MapGroup("/mcp/ranking-policy").WithTags("Ranking Policy MCP");

        group.MapGet("/policy/{version}", (string version) =>
        {
            var policy = new
            {
                version,
                weights = new
                {
                    retrievalScore = 0.3,
                    preferenceScore = 0.35,
                    businessScore = 0.35
                },
                guardrails = new
                {
                    maxResultsPerQuery = 10,
                    minConfidenceThreshold = 0.1,
                    requireInStock = true
                },
                tieBreakers = new[] { "rating", "shipping_speed", "price_ascending" },
                featureToggles = new
                {
                    enableSemanticBoost = true,
                    enableBrandAffinity = true,
                    enableShippingBoost = true
                }
            };
            return Results.Ok(policy);
        });

        group.MapGet("/reason-codes/{version}", (string version) =>
        {
            var mapping = new Dictionary<string, string>
            {
                ["BRAND_PREFERENCE"] = "Matches your preferred brand",
                ["PRICE_MATCH"] = "Within your specified budget",
                ["HIGH_RATING"] = "Highly rated by customers (4.5+ stars)",
                ["FAST_SHIPPING"] = "Ships within 2 days",
                ["IN_STOCK"] = "Currently available",
                ["PREF_LIGHTWEIGHT"] = "Lightweight design matches your preference",
                ["PREF_PORTABLE"] = "Highly portable as you prefer",
                ["PREF_PREMIUM"] = "Premium build quality",
                ["PREF_GAMING"] = "Optimized for gaming",
                ["PREF_PROFESSIONAL"] = "Suited for professional use",
                ["CATEGORY_MATCH"] = "Matches your requested product category"
            };
            return Results.Ok(mapping);
        });

        group.MapPost("/score", (ScoreCandidatesRequest request) =>
        {
            var scored = request.Candidates.Select((c, i) => new
            {
                c.ProductId,
                retrievalScore = c.RawScore,
                businessScore = (c.Rating ?? 4.0) / 5.0,
                preferenceScore = c.MatchedAttributes?.Count > 0 ? 0.8 : 0.4,
                finalScore = c.RawScore * 0.3 + ((c.Rating ?? 4.0) / 5.0) * 0.35 + 0.35 * (c.MatchedAttributes?.Count > 0 ? 0.8 : 0.4),
                rank = i + 1
            }).OrderByDescending(x => x.finalScore);
            return Results.Ok(scored);
        });

        group.MapGet("/validate/{version}", (string version) =>
        {
            return Results.Ok(new { version, valid = true, warnings = Array.Empty<string>() });
        });
    }

    public record ScoreCandidate(string ProductId, double RawScore, double? Rating, List<string>? MatchedAttributes);
    public record ScoreCandidatesRequest(List<ScoreCandidate> Candidates, string PolicyVersion);
}
