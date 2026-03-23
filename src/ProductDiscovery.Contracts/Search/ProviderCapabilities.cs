namespace ProductDiscovery.Contracts.Search;

public sealed class ProviderCapabilities
{
    public string ProviderName { get; set; } = default!;
    public bool SupportsKeywordSearch { get; set; }
    public bool SupportsSemanticSearch { get; set; }
    public bool SupportsVectorSearch { get; set; }
    public bool SupportsHybridSearch { get; set; }
    public bool SupportsFacets { get; set; }
    public bool SupportsExplainabilityMetadata { get; set; }
}
