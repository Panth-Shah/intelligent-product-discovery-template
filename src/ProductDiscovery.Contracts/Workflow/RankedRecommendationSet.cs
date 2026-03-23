namespace ProductDiscovery.Contracts.Workflow;

public sealed class RankedRecommendationSet
{
    public List<RankedProduct> Products { get; set; } = [];
    public string PolicyVersion { get; set; } = "1.0";
}

public sealed class RankedProduct
{
    public string ProductId { get; set; } = default!;
    public string Title { get; set; } = default!;
    public string? Brand { get; set; }
    public decimal Price { get; set; }
    public double FinalScore { get; set; }
    public double RetrievalScore { get; set; }
    public double BusinessScore { get; set; }
    public double PreferenceScore { get; set; }
    public List<string> ReasonCodes { get; set; } = [];
    public int Rank { get; set; }
    public bool InStock { get; set; }
    public double? Rating { get; set; }
    public int? ShippingDays { get; set; }
    public string? Description { get; set; }
    public Dictionary<string, object>? Attributes { get; set; }
    public List<string>? Tags { get; set; }
}
