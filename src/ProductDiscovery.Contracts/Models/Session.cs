using System.Text.Json.Serialization;

namespace ProductDiscovery.Contracts.Models;

public sealed class Session
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = default!;

    [JsonPropertyName("sessionId")]
    public string SessionId { get; set; } = default!;

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = default!;

    [JsonPropertyName("userId")]
    public string UserId { get; set; } = default!;

    [JsonPropertyName("status")]
    public string Status { get; set; } = "active";

    [JsonPropertyName("channel")]
    public string? Channel { get; set; }

    [JsonPropertyName("startedAt")]
    public DateTimeOffset StartedAt { get; set; }

    [JsonPropertyName("lastMessageAt")]
    public DateTimeOffset LastMessageAt { get; set; }

    [JsonPropertyName("updatedAt")]
    public DateTimeOffset UpdatedAt { get; set; }

    [JsonPropertyName("currentSummaryId")]
    public string? CurrentSummaryId { get; set; }

    [JsonPropertyName("activeWorkflowInstanceId")]
    public string? ActiveWorkflowInstanceId { get; set; }

    [JsonPropertyName("lastRecommendedProductIds")]
    public List<string>? LastRecommendedProductIds { get; set; }

    [JsonPropertyName("unresolvedIntent")]
    public string? UnresolvedIntent { get; set; }

    [JsonPropertyName("sessionAttributes")]
    public Dictionary<string, string>? SessionAttributes { get; set; }

    [JsonPropertyName("_etag")]
    public string? ETag { get; set; }
}
