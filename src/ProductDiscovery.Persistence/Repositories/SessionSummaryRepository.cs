using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Logging;
using ProductDiscovery.Contracts.Models;

namespace ProductDiscovery.Persistence.Repositories;

public sealed class SessionSummaryRepository
{
    private readonly Container _container;
    private readonly ILogger<SessionSummaryRepository> _logger;

    public SessionSummaryRepository(CosmosDbService cosmos, ILogger<SessionSummaryRepository> logger)
    {
        _container = cosmos.GetContainer(CosmosDbService.SessionSummariesContainer);
        _logger = logger;
    }

    public async Task<SessionSummary?> GetLatestAsync(string sessionId, CancellationToken ct = default)
    {
        var query = new QueryDefinition("SELECT TOP 1 * FROM c WHERE c.sessionId = @sessionId ORDER BY c.summaryVersion DESC")
            .WithParameter("@sessionId", sessionId);

        using var feed = _container.GetItemQueryIterator<SessionSummary>(query, requestOptions: new QueryRequestOptions
        {
            PartitionKey = new PartitionKey(sessionId)
        });

        if (feed.HasMoreResults)
        {
            var response = await feed.ReadNextAsync(ct);
            return response.FirstOrDefault();
        }
        return null;
    }

    public async Task<SessionSummary> WriteSummaryAsync(SessionSummary summary, CancellationToken ct = default)
    {
        summary.Id = summary.SummaryId;
        summary.CreatedAt = DateTimeOffset.UtcNow;
        await _container.CreateItemAsync(summary, new PartitionKey(summary.SessionId), cancellationToken: ct);
        _logger.LogInformation("Wrote summary v{Version} for session {SessionId}", summary.SummaryVersion, summary.SessionId);
        return summary;
    }
}
