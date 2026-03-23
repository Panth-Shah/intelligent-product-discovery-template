using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Logging;
using ProductDiscovery.Contracts.Models;

namespace ProductDiscovery.Persistence.Repositories;

public sealed class UserProfileRepository
{
    private readonly Container _container;
    private readonly ILogger<UserProfileRepository> _logger;

    public UserProfileRepository(CosmosDbService cosmos, ILogger<UserProfileRepository> logger)
    {
        _container = cosmos.GetContainer(CosmosDbService.UsersContainer);
        _logger = logger;
    }

    public async Task<UserProfile?> GetAsync(string tenantId, string userId, CancellationToken ct = default)
    {
        var id = $"{tenantId}:{userId}";
        try
        {
            var response = await _container.ReadItemAsync<UserProfile>(id, new PartitionKey(tenantId), cancellationToken: ct);
            return response.Resource;
        }
        catch (CosmosException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task<UserProfile> UpsertAsync(UserProfile profile, CancellationToken ct = default)
    {
        profile.Id = $"{profile.TenantId}:{profile.UserId}";
        profile.UpdatedAt = DateTimeOffset.UtcNow;
        var response = await _container.UpsertItemAsync(profile, new PartitionKey(profile.TenantId), cancellationToken: ct);
        _logger.LogInformation("Upserted user profile {UserId} in tenant {TenantId}", profile.UserId, profile.TenantId);
        return response.Resource;
    }

    public async Task UpdatePreferencesAsync(string tenantId, string userId,
        List<InferredPreference> inferred, CancellationToken ct = default)
    {
        var profile = await GetAsync(tenantId, userId, ct);
        if (profile is null) return;

        profile.InferredPreferences = inferred;
        profile.ProfileVersion++;
        await UpsertAsync(profile, ct);
    }
}
