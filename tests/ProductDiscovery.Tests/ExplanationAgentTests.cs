using Microsoft.Extensions.Logging.Abstractions;
using ProductDiscovery.Agents;
using ProductDiscovery.Contracts.Workflow;

namespace ProductDiscovery.Tests;

public sealed class ExplanationAgentTests
{
    [Fact]
    public async Task ExplainAsync_UsesFallbackExplanation_WhenAiIsUnavailable()
    {
        var agent = new ExplanationAgent(new StubAgentFactory(), NullLogger<ExplanationAgent>.Instance);
        var ranked = new RankedRecommendationSet
        {
            Products =
            [
                new RankedProduct
                {
                    ProductId = "p1",
                    Title = "Contoso Laptop 14",
                    Brand = "Contoso",
                    Price = 999m,
                    Rating = 4.7,
                    ReasonCodes = ["PRICE_MATCH", "HIGH_RATING"]
                }
            ]
        };
        var criteria = new EnrichedSearchCriteria
        {
            PreferenceBoosts =
            [
                new PreferenceBoost { Name = "lightweight", Weight = 0.8 }
            ]
        };

        var result = await agent.ExplainAsync(ranked, criteria);

        Assert.Single(result.Explanations);
        Assert.Contains("Matched preferences: lightweight", result.Explanations[0].Explanation);
        Assert.Contains("within your budget", result.Explanations[0].Explanation);
    }

    private sealed class StubAgentFactory : IProductDiscoveryAgentFactory
    {
        public bool IsConfigured => false;

        public OpenAI.OpenAIChatClientAgent? TryCreateAgent(string name, string instructions) => null;
    }
}
