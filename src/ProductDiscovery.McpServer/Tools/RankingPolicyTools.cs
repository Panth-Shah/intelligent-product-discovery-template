using System.ComponentModel;
using ModelContextProtocol.Server;

namespace ProductDiscovery.McpServer.Tools;

[McpServerToolType]
public sealed class RankingPolicyTools
{
    [McpServerTool, Description("Get the ranking policy for a given version.")]
    public object GetPolicy(
        [Description("The policy version.")] string version)
    {
        return new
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
    }

    [McpServerTool, Description("Get reason-code descriptions for a ranking policy version.")]
    public Dictionary<string, string> GetReasonCodes(
        [Description("The policy version.")] string version)
    {
        _ = version;
        return new Dictionary<string, string>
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
    }

    [McpServerTool, Description("Score candidate products using the current ranking policy.")]
    public IEnumerable<object> Score(List<ScoreCandidate> candidates, string policyVersion)
    {
        _ = policyVersion;
        return candidates.Select((candidate, index) => new
        {
            candidate.ProductId,
            retrievalScore = candidate.RawScore,
            businessScore = (candidate.Rating ?? 4.0) / 5.0,
            preferenceScore = candidate.MatchedAttributes?.Count > 0 ? 0.8 : 0.4,
            finalScore = candidate.RawScore * 0.3 + ((candidate.Rating ?? 4.0) / 5.0) * 0.35 +
                         0.35 * (candidate.MatchedAttributes?.Count > 0 ? 0.8 : 0.4),
            rank = index + 1
        }).OrderByDescending(x => x.finalScore);
    }

    [McpServerTool, Description("Validate whether a ranking policy version is supported.")]
    public object Validate(
        [Description("The policy version.")] string version)
    {
        return new { version, valid = true, warnings = Array.Empty<string>() };
    }

    public sealed record ScoreCandidate(string ProductId, double RawScore, double? Rating, List<string>? MatchedAttributes);
}
