namespace ProductDiscovery.Contracts.Search;

public interface ISearchProvider
{
    string ProviderName { get; }
    Task<RetrievalCandidateSet> SearchAsync(SearchCriteria criteria, SearchOptions options, CancellationToken ct = default);
    Task<ProviderCapabilities> GetCapabilitiesAsync(CancellationToken ct = default);
    Task<bool> IsHealthyAsync(CancellationToken ct = default);
}
