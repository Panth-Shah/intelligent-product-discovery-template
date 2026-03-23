namespace ProductDiscovery.Contracts.Workflow;

public sealed class ChatRequestPayload
{
    public string UserId { get; set; } = default!;
    public string TenantId { get; set; } = default!;
    public string? SessionId { get; set; }
    public string Message { get; set; } = default!;
    public string? Channel { get; set; } = "web";
    public Dictionary<string, string>? Metadata { get; set; }
}
