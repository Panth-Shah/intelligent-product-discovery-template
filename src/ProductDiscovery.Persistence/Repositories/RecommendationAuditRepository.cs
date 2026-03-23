using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Logging;
using ProductDiscovery.Contracts.Models;

namespace ProductDiscovery.Persistence.Repositories;

public sealed class RecommendationAuditRepository
{
    private readonly Container _container;
    private readonly ILogger<RecommendationAuditRepository> _logger;

    public RecommendationAuditRepository(CosmosDbService cosmos, ILogger<RecommendationAuditRepository> logger)
    {
        _container = cosmos.GetContainer(CosmosDbService.RecommendationAuditContainer);
        _logger = logger;
    }

    public async Task<RecommendationAudit> CreateAsync(RecommendationAudit audit, CancellationToken ct = default)
    {
        audit.Id = audit.RecommendationId;
        audit.CreatedAt = DateTimeOffset.UtcNow;
        await _container.CreateItemAsync(audit, new PartitionKey(audit.UserId), cancellationToken: ct);
        _logger.LogInformation("Created recommendation audit {AuditId} for workflow {WorkflowId}",
            audit.RecommendationId, audit.WorkflowInstanceId);
        return audit;
    }
}
