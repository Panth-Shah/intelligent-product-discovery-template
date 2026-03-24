using ProductDiscovery.Contracts.Workflow;

namespace ProductDiscovery.Workflow;

public sealed record WorkflowRunHandle(string WorkflowInstanceId, Task<ChatResponsePayload> Completion);
