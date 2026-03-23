namespace ProductDiscovery.Contracts.Workflow;

public sealed class RecommendationExplanationSet
{
    public List<ProductExplanation> Explanations { get; set; } = [];
}

public sealed class ProductExplanation
{
    public string ProductId { get; set; } = default!;
    public string Explanation { get; set; } = default!;
    public List<string> MatchedPreferences { get; set; } = [];
    public List<string> HighlightedAttributes { get; set; } = [];
    public List<string> ReasonCodes { get; set; } = [];
}
