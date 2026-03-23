using System.Text.Json.Serialization;

namespace ProductDiscovery.Contracts.Models;

public sealed class SessionMessage
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = default!;

    [JsonPropertyName("messageId")]
    public string MessageId { get; set; } = default!;

    [JsonPropertyName("sessionId")]
    public string SessionId { get; set; } = default!;

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = default!;

    [JsonPropertyName("userId")]
    public string UserId { get; set; } = default!;

    [JsonPropertyName("role")]
    public string Role { get; set; } = default!;

    [JsonPropertyName("sequence")]
    public int Sequence { get; set; }

    [JsonPropertyName("content")]
    public string Content { get; set; } = default!;

    [JsonPropertyName("contentType")]
    public string ContentType { get; set; } = "text";

    [JsonPropertyName("metadata")]
    public Dictionary<string, string>? Metadata { get; set; }

    [JsonPropertyName("createdAt")]
    public DateTimeOffset CreatedAt { get; set; }

    [JsonPropertyName("workflowInstanceId")]
    public string? WorkflowInstanceId { get; set; }
}
