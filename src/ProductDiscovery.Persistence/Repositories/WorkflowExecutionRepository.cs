using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Logging;
using ProductDiscovery.Contracts.Models;

namespace ProductDiscovery.Persistence.Repositories;

public sealed class WorkflowExecutionRepository
{
    private readonly Container _container;
    private readonly ILogger<WorkflowExecutionRepository> _logger;

    public WorkflowExecutionRepository(CosmosDbService cosmos, ILogger<WorkflowExecutionRepository> logger)
    {
        _container = cosmos.GetContainer(CosmosDbService.WorkflowExecutionsContainer);
        _logger = logger;
    }

    public async Task<WorkflowExecution> CreateAsync(string tenantId, string userId, string sessionId,
        string correlationId, CancellationToken ct = default)
    {
        var wf = new WorkflowExecution
        {
            Id = $"wf-{Guid.NewGuid():N}",
            WorkflowInstanceId = $"wf-{Guid.NewGuid():N}",
            TenantId = tenantId,
            UserId = userId,
            SessionId = sessionId,
            Status = "running",
            CurrentStage = "ResolveSessionContext",
            StageHistory = [],
            CorrelationId = correlationId,
            StartedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        wf.WorkflowInstanceId = wf.Id;

        await _container.CreateItemAsync(wf, new PartitionKey(wf.WorkflowInstanceId), cancellationToken: ct);
        _logger.LogInformation("Created workflow {WorkflowId} for session {SessionId}", wf.WorkflowInstanceId, sessionId);
        return wf;
    }

    public async Task UpdateStageAsync(string workflowInstanceId, string stage, string status,
        long durationMs, CancellationToken ct = default)
    {
        try
        {
            var response = await _container.ReadItemAsync<WorkflowExecution>(
                workflowInstanceId, new PartitionKey(workflowInstanceId), cancellationToken: ct);
            var wf = response.Resource;

            wf.CurrentStage = stage;
            wf.StageHistory ??= [];
            wf.StageHistory.Add(new StageHistoryEntry { Stage = stage, Status = status, DurationMs = durationMs });
            wf.UpdatedAt = DateTimeOffset.UtcNow;

            if (status == "failed") wf.Status = "failed";

            await _container.UpsertItemAsync(wf, new PartitionKey(workflowInstanceId), cancellationToken: ct);
        }
        catch (CosmosException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            _logger.LogWarning("Workflow {WorkflowId} not found for stage update", workflowInstanceId);
        }
    }

    public async Task CompleteAsync(string workflowInstanceId, string? providerUsed = null,
        CancellationToken ct = default)
    {
        try
        {
            var response = await _container.ReadItemAsync<WorkflowExecution>(
                workflowInstanceId, new PartitionKey(workflowInstanceId), cancellationToken: ct);
            var wf = response.Resource;

            wf.Status = "completed";
            wf.CompletedAt = DateTimeOffset.UtcNow;
            wf.UpdatedAt = DateTimeOffset.UtcNow;
            if (providerUsed != null) wf.ProviderUsed = providerUsed;

            await _container.UpsertItemAsync(wf, new PartitionKey(workflowInstanceId), cancellationToken: ct);
            _logger.LogInformation("Completed workflow {WorkflowId}", workflowInstanceId);
        }
        catch (CosmosException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            _logger.LogWarning("Workflow {WorkflowId} not found for completion", workflowInstanceId);
        }
    }
}
