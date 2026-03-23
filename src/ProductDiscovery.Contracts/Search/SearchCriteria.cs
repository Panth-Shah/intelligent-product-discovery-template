namespace ProductDiscovery.Contracts.Search;

public sealed class SearchCriteria
{
    public string? CategoryIntent { get; set; }
    public Dictionary<string, object> StructuredFilters { get; set; } = new();
    public string? SemanticQueryText { get; set; }
    public float[]? VectorEmbedding { get; set; }
    public List<string> PreferenceBoosts { get; set; } = [];
    public string? SortHint { get; set; }
}

public sealed class SearchOptions
{
    public int PageSize { get; set; } = 50;
    public int CandidatePoolSize { get; set; } = 100;
    public string? ProviderOverride { get; set; }
    public int TimeoutMs { get; set; } = 5000;
    public bool FallbackEnabled { get; set; } = true;
}
