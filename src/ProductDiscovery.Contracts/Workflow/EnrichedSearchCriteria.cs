namespace ProductDiscovery.Contracts.Workflow;

public sealed class EnrichedSearchCriteria
{
    public string? CategoryIntent { get; set; }
    public Dictionary<string, object> StructuredFilters { get; set; } = new();
    public string? SemanticQueryText { get; set; }
    public List<string> PreferredBrands { get; set; } = [];
    public List<string> ExcludedBrands { get; set; } = [];
    public List<PreferenceBoost> PreferenceBoosts { get; set; } = [];
    public decimal? MaxPrice { get; set; }
    public int? MaxShippingDays { get; set; }
    public bool InStockOnly { get; set; } = true;
}

public sealed class PreferenceBoost
{
    public string Name { get; set; } = default!;
    public double Weight { get; set; }
    public string Source { get; set; } = "explicit";
}
