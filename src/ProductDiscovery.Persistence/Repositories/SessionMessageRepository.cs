using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Logging;
using ProductDiscovery.Contracts.Models;

namespace ProductDiscovery.Persistence.Repositories;

public sealed class SessionMessageRepository
{
    private readonly Container _container;
    private readonly ILogger<SessionMessageRepository> _logger;

    public SessionMessageRepository(CosmosDbService cosmos, ILogger<SessionMessageRepository> logger)
    {
        _container = cosmos.GetContainer(CosmosDbService.SessionMessagesContainer);
        _logger = logger;
    }

    public async Task<List<SessionMessage>> GetRecentAsync(string sessionId, int limit = 20, CancellationToken ct = default)
    {
        var query = new QueryDefinition("SELECT TOP @limit * FROM c WHERE c.sessionId = @sessionId ORDER BY c.sequence DESC")
            .WithParameter("@limit", limit)
            .WithParameter("@sessionId", sessionId);

        var results = new List<SessionMessage>();
        using var feed = _container.GetItemQueryIterator<SessionMessage>(query, requestOptions: new QueryRequestOptions
        {
            PartitionKey = new PartitionKey(sessionId)
        });

        while (feed.HasMoreResults)
        {
            var response = await feed.ReadNextAsync(ct);
            results.AddRange(response);
        }

        results.Reverse();
        return results;
    }

    public async Task<int> GetNextSequenceAsync(string sessionId, CancellationToken ct = default)
    {
        var query = new QueryDefinition("SELECT VALUE MAX(c.sequence) FROM c WHERE c.sessionId = @sessionId")
            .WithParameter("@sessionId", sessionId);

        using var feed = _container.GetItemQueryIterator<int?>(query, requestOptions: new QueryRequestOptions
        {
            PartitionKey = new PartitionKey(sessionId)
        });

        if (feed.HasMoreResults)
        {
            var response = await feed.ReadNextAsync(ct);
            var maxSeq = response.FirstOrDefault();
            return (maxSeq ?? 0) + 1;
        }
        return 1;
    }

    public async Task<SessionMessage> AppendAsync(string sessionId, string tenantId, string userId,
        string role, string content, string? workflowInstanceId = null,
        Dictionary<string, string>? metadata = null, CancellationToken ct = default)
    {
        var sequence = await GetNextSequenceAsync(sessionId, ct);
        var msg = new SessionMessage
        {
            Id = $"msg-{Guid.NewGuid():N}",
            MessageId = $"msg-{Guid.NewGuid():N}",
            SessionId = sessionId,
            TenantId = tenantId,
            UserId = userId,
            Role = role,
            Sequence = sequence,
            Content = content,
            ContentType = "text",
            Metadata = metadata,
            CreatedAt = DateTimeOffset.UtcNow,
            WorkflowInstanceId = workflowInstanceId
        };

        await _container.CreateItemAsync(msg, new PartitionKey(sessionId), cancellationToken: ct);
        _logger.LogInformation("Appended {Role} message seq {Seq} to session {SessionId}", role, sequence, sessionId);
        return msg;
    }
}
