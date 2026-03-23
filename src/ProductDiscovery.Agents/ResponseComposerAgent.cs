using Microsoft.Extensions.Logging;
using ProductDiscovery.Contracts.Workflow;

namespace ProductDiscovery.Agents;

public sealed class ResponseComposerAgent
{
    private readonly ILogger<ResponseComposerAgent> _logger;

    public ResponseComposerAgent(ILogger<ResponseComposerAgent> logger)
    {
        _logger = logger;
    }

    public Task<ChatResponsePayload> ComposeAsync(
        RankedRecommendationSet ranked,
        RecommendationExplanationSet explanations,
        string sessionId,
        string workflowInstanceId,
        CancellationToken ct = default)
    {
        _logger.LogInformation("Composing response with {Count} products", ranked.Products.Count);

        var products = ranked.Products.Select(p =>
        {
            var explanation = explanations.Explanations
                .FirstOrDefault(e => e.ProductId == p.ProductId);

            return new RecommendedProduct
            {
                ProductId = p.ProductId,
                Title = p.Title,
                Brand = p.Brand,
                Price = p.Price,
                Currency = "USD",
                Score = p.FinalScore,
                Explanation = explanation?.Explanation ?? $"{p.Title} — score {p.FinalScore:F2}",
                ReasonCodes = p.ReasonCodes,
                Rank = p.Rank
            };
        }).ToList();

        var summaryParts = new List<string>();
        summaryParts.Add($"Here are my top {products.Count} recommendations for you:\n");

        foreach (var product in products)
        {
            summaryParts.Add($"{product.Rank}. {product.Explanation}");
        }

        var followUps = GenerateFollowUpPrompts(ranked);

        if (followUps.Count > 0)
        {
            summaryParts.Add($"\nWould you like to: {string.Join(" | ", followUps)}?");
        }

        var response = new ChatResponsePayload
        {
            SessionId = sessionId,
            WorkflowInstanceId = workflowInstanceId,
            ResponseText = string.Join("\n", summaryParts),
            Products = products,
            FollowUpPrompts = followUps,
            IsClarificationRequest = false
        };

        return Task.FromResult(response);
    }

    public Task<ChatResponsePayload> ComposeClarificationAsync(
        ParsedQuery parsedQuery, string sessionId, string workflowInstanceId,
        CancellationToken ct = default)
    {
        _logger.LogInformation("Composing clarification response for session {SessionId}", sessionId);

        return Task.FromResult(new ChatResponsePayload
        {
            SessionId = sessionId,
            WorkflowInstanceId = workflowInstanceId,
            ResponseText = parsedQuery.AmbiguityNote ?? "Could you please provide more details about what you're looking for? For example, what type of product, your budget, or any specific features you need.",
            Products = [],
            FollowUpPrompts =
            [
                "Show me laptops",
                "I'm looking for headphones",
                "Find me a tablet under $500"
            ],
            IsClarificationRequest = true,
            ClarificationMessage = parsedQuery.AmbiguityNote
        });
    }

    private static List<string> GenerateFollowUpPrompts(RankedRecommendationSet ranked)
    {
        var prompts = new List<string>();

        if (ranked.Products.Count >= 2)
            prompts.Add($"Compare {ranked.Products[0].Title} vs {ranked.Products[1].Title}");

        var categories = ranked.Products.Select(p => p.Tags?.FirstOrDefault()).Where(t => t != null).Distinct().Take(2);
        foreach (var cat in categories)
            prompts.Add($"Show me more {cat} options");

        prompts.Add("Adjust my budget");

        return prompts.Take(3).ToList();
    }
}
