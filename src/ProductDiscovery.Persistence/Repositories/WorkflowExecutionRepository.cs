using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Logging;
using ProductDiscovery.Contracts.Models;
using ProductDiscovery.Contracts.Workflow;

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

    public async Task<WorkflowExecution?> GetAsync(string workflowInstanceId, CancellationToken ct = default)
    {
        try
        {
            var response = await _container.ReadItemAsync<WorkflowExecution>(
                workflowInstanceId, new PartitionKey(workflowInstanceId), cancellationToken: ct);
            return response.Resource;
        }
        catch (CosmosException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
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
        ChatResponsePayload? output = null,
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
            wf.Output = output;

            await _container.UpsertItemAsync(wf, new PartitionKey(workflowInstanceId), cancellationToken: ct);
            _logger.LogInformation("Completed workflow {WorkflowId}", workflowInstanceId);
        }
        catch (CosmosException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            _logger.LogWarning("Workflow {WorkflowId} not found for completion", workflowInstanceId);
        }
    }

    public async Task FailAsync(string workflowInstanceId, string code, string message,
        CancellationToken ct = default)
    {
        try
        {
            var response = await _container.ReadItemAsync<WorkflowExecution>(
                workflowInstanceId, new PartitionKey(workflowInstanceId), cancellationToken: ct);
            var wf = response.Resource;

            wf.Status = "failed";
            wf.UpdatedAt = DateTimeOffset.UtcNow;
            wf.Error = new WorkflowError
            {
                Code = code,
                Message = message,
                Stage = wf.CurrentStage
            };

            await _container.UpsertItemAsync(wf, new PartitionKey(workflowInstanceId), cancellationToken: ct);
        }
        catch (CosmosException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            _logger.LogWarning("Workflow {WorkflowId} not found for failure handling", workflowInstanceId);
        }
    }
}
