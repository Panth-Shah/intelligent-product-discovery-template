using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Logging;
using ProductDiscovery.Contracts.Models;

namespace ProductDiscovery.Persistence.Repositories;

public sealed class SessionRepository
{
    private readonly Container _container;
    private readonly ILogger<SessionRepository> _logger;

    public SessionRepository(CosmosDbService cosmos, ILogger<SessionRepository> logger)
    {
        _container = cosmos.GetContainer(CosmosDbService.SessionsContainer);
        _logger = logger;
    }

    public async Task<Session?> GetAsync(string userId, string sessionId, CancellationToken ct = default)
    {
        try
        {
            var response = await _container.ReadItemAsync<Session>(sessionId, new PartitionKey(userId), cancellationToken: ct);
            return response.Resource;
        }
        catch (CosmosException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task<Session> CreateAsync(string tenantId, string userId, string? channel = "web", CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow;
        var session = new Session
        {
            Id = $"s-{Guid.NewGuid():N}",
            TenantId = tenantId,
            UserId = userId,
            Status = "active",
            Channel = channel,
            StartedAt = now,
            LastMessageAt = now,
            UpdatedAt = now
        };
        session.SessionId = session.Id;

        await _container.CreateItemAsync(session, new PartitionKey(userId), cancellationToken: ct);
        _logger.LogInformation("Created session {SessionId} for user {UserId}", session.SessionId, userId);
        return session;
    }

    public async Task<Session> UpsertAsync(Session session, CancellationToken ct = default)
    {
        session.UpdatedAt = DateTimeOffset.UtcNow;
        var response = await _container.UpsertItemAsync(session, new PartitionKey(session.UserId), cancellationToken: ct);
        return response.Resource;
    }

    public async Task<List<Session>> ListByUserAsync(string userId, int limit = 10, CancellationToken ct = default)
    {
        var query = new QueryDefinition("SELECT TOP @limit * FROM c WHERE c.userId = @userId ORDER BY c.lastMessageAt DESC")
            .WithParameter("@limit", limit)
            .WithParameter("@userId", userId);

        var results = new List<Session>();
        using var feed = _container.GetItemQueryIterator<Session>(query, requestOptions: new QueryRequestOptions
        {
            PartitionKey = new PartitionKey(userId)
        });

        while (feed.HasMoreResults)
        {
            var response = await feed.ReadNextAsync(ct);
            results.AddRange(response);
        }
        return results;
    }
}
