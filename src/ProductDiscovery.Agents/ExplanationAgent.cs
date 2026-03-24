using Microsoft.Extensions.Logging;
using OpenAI.Chat;
using ProductDiscovery.Contracts.Workflow;

namespace ProductDiscovery.Agents;

public sealed class ExplanationAgent
{
    private readonly IProductDiscoveryAgentFactory _agentFactory;
    private readonly ILogger<ExplanationAgent> _logger;

    private static readonly Dictionary<string, string> ReasonCodeDescriptions = new()
    {
        ["BRAND_PREFERENCE"] = "matches your preferred brand",
        ["PRICE_MATCH"] = "within your budget",
        ["HIGH_RATING"] = "highly rated by customers",
        ["FAST_SHIPPING"] = "available with fast shipping",
        ["IN_STOCK"] = "currently in stock",
        ["PREF_LIGHTWEIGHT"] = "lightweight design",
        ["PREF_PORTABLE"] = "highly portable",
        ["PREF_PREMIUM"] = "premium build quality",
        ["PREF_GAMING"] = "optimized for gaming",
        ["PREF_PROFESSIONAL"] = "suited for professional use",
        ["PREF_COMPACT"] = "compact form factor",
        ["PREF_FAST"] = "high performance",
        ["PREF_QUIET"] = "quiet operation",
        ["PREF_DURABLE"] = "durable construction",
        ["PREF_BUDGET"] = "budget-friendly option"
    };

    public ExplanationAgent(IProductDiscoveryAgentFactory agentFactory, ILogger<ExplanationAgent> logger)
    {
        _agentFactory = agentFactory;
        _logger = logger;
    }

    public async Task<RecommendationExplanationSet> ExplainAsync(RankedRecommendationSet ranked,
        EnrichedSearchCriteria criteria, CancellationToken ct = default)
    {
        _logger.LogInformation("Generating explanations for {Count} products", ranked.Products.Count);

        var explanations = new List<ProductExplanation>();

        foreach (var product in ranked.Products)
        {
            explanations.Add(await GenerateExplanationAsync(product, criteria, ct));
        }

        return new RecommendationExplanationSet { Explanations = explanations };
    }

    private async Task<ProductExplanation> GenerateExplanationAsync(RankedProduct product,
        EnrichedSearchCriteria criteria, CancellationToken ct)
    {
        var reasonDescriptions = product.ReasonCodes
            .Where(code => ReasonCodeDescriptions.ContainsKey(code))
            .Select(code => ReasonCodeDescriptions[code])
            .ToList();

        string explanationText;

        if (_agentFactory.IsConfigured)
        {
            try
            {
                var agent = _agentFactory.TryCreateAgent(
                    name: "explanation-writer",
                    instructions: """
                        You write concise grounded product explanations.
                        Use only facts supplied in the prompt.
                        Return plain text only.
                        """);

                if (agent is null)
                {
                    explanationText = BuildFallbackExplanation(product, reasonDescriptions, criteria);
                }
                else
                {
                    var prompt = $"""
                        Write a concise 1-2 sentence product recommendation explanation.
                        Product: {product.Title} by {product.Brand} at ${product.Price}
                        Reason codes: {string.Join(", ", reasonDescriptions)}
                        Rating: {product.Rating}/5
                        Matched preferences: {string.Join(", ", criteria.PreferenceBoosts.Select(b => b.Name))}
                        Only cite facts from the provided data. Do not make claims not supported by the data.
                        """;
                    var response = await agent.RunAsync([new UserChatMessage(prompt)], cancellationToken: ct);
                    explanationText = response.ToString() ?? BuildFallbackExplanation(product, reasonDescriptions, criteria);
                }
            }
            catch
            {
                explanationText = BuildFallbackExplanation(product, reasonDescriptions, criteria);
            }
        }
        else
        {
            explanationText = BuildFallbackExplanation(product, reasonDescriptions, criteria);
        }

        return new ProductExplanation
        {
            ProductId = product.ProductId,
            Explanation = explanationText,
            MatchedPreferences = criteria.PreferenceBoosts.Select(b => b.Name).ToList(),
            HighlightedAttributes = product.ReasonCodes,
            ReasonCodes = product.ReasonCodes
        };
    }

    private static string BuildFallbackExplanation(RankedProduct product, List<string> reasons,
        EnrichedSearchCriteria criteria)
    {
        var explanation = BuildRuleBasedExplanation(product, reasons);
        if (criteria.PreferenceBoosts.Count == 0)
        {
            return explanation;
        }

        return explanation.TrimEnd('.') + $" Matched preferences: {string.Join(", ", criteria.PreferenceBoosts.Select(b => b.Name))}.";
    }

    private static string BuildRuleBasedExplanation(RankedProduct product, List<string> reasons)
    {
        var parts = new List<string> { $"**{product.Title}**" };

        if (product.Brand != null)
        {
            parts.Add($"by {product.Brand}");
        }

        parts.Add($"at ${product.Price}");

        if (reasons.Count > 0)
        {
            parts.Add("-");
            parts.Add(string.Join(", ", reasons));
        }

        if (product.Rating.HasValue)
        {
            parts.Add($"(rated {product.Rating:F1}/5)");
        }

        return string.Join(" ", parts) + ".";
    }
}
