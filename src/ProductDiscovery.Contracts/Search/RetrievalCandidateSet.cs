namespace ProductDiscovery.Contracts.Search;

public sealed class RetrievalCandidateSet
{
    public List<RetrievalCandidate> Candidates { get; set; } = [];
    public string RetrievalMode { get; set; } = "hybrid";
    public string ProviderName { get; set; } = default!;
    public int TotalMatches { get; set; }
    public long LatencyMs { get; set; }
}

public sealed class RetrievalCandidate
{
    public string ProductId { get; set; } = default!;
    public string Title { get; set; } = default!;
    public string? Brand { get; set; }
    public string? Category { get; set; }
    public decimal Price { get; set; }
    public double RawScore { get; set; }
    public double NormalizedScore { get; set; }
    public List<string> MatchedAttributes { get; set; } = [];
    public bool InStock { get; set; }
    public double? Rating { get; set; }
    public int? ShippingDays { get; set; }
    public string? Description { get; set; }
    public Dictionary<string, object>? Attributes { get; set; }
    public List<string>? Tags { get; set; }
}
