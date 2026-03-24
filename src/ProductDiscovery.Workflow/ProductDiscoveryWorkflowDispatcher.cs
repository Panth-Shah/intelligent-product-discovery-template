using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using ProductDiscovery.Contracts.Workflow;

namespace ProductDiscovery.Workflow;

public sealed class ProductDiscoveryWorkflowDispatcher : IProductDiscoveryWorkflowDispatcher
{
    private readonly ProductDiscoveryWorkflowRunner _runner;
    private readonly ILogger<ProductDiscoveryWorkflowDispatcher> _logger;
    private readonly ConcurrentDictionary<string, Task<ChatResponsePayload>> _runs = new();

    public ProductDiscoveryWorkflowDispatcher(
        ProductDiscoveryWorkflowRunner runner,
        ILogger<ProductDiscoveryWorkflowDispatcher> logger)
    {
        _runner = runner;
        _logger = logger;
    }

    public Task<WorkflowRunHandle> StartAsync(ChatRequestPayload request, string workflowInstanceId,
        CancellationToken cancellationToken = default)
    {
        var task = _runs.GetOrAdd(workflowInstanceId, _ => RunTrackedAsync(request, workflowInstanceId, cancellationToken));
        return Task.FromResult(new WorkflowRunHandle(workflowInstanceId, task));
    }

    private async Task<ChatResponsePayload> RunTrackedAsync(ChatRequestPayload request, string workflowInstanceId,
        CancellationToken cancellationToken)
    {
        try
        {
            return await _runner.RunAsync(request, workflowInstanceId, cancellationToken);
        }
        finally
        {
            _runs.TryRemove(workflowInstanceId, out _);
            _logger.LogInformation("Removed in-memory handle for workflow {WorkflowInstanceId}", workflowInstanceId);
        }
    }
}
