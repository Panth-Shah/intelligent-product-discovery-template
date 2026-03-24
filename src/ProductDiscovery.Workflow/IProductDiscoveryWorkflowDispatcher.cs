using ProductDiscovery.Contracts.Workflow;

namespace ProductDiscovery.Workflow;

public interface IProductDiscoveryWorkflowDispatcher
{
    Task<WorkflowRunHandle> StartAsync(ChatRequestPayload request, string workflowInstanceId,
        CancellationToken cancellationToken = default);
}
