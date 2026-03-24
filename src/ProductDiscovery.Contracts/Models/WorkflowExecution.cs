using System.Text.Json.Serialization;
using ProductDiscovery.Contracts.Workflow;

namespace ProductDiscovery.Contracts.Models;

public sealed class WorkflowExecution
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = default!;

    [JsonPropertyName("workflowInstanceId")]
    public string WorkflowInstanceId { get; set; } = default!;

    [JsonPropertyName("workflowVersion")]
    public string WorkflowVersion { get; set; } = "1.0.0";

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = default!;

    [JsonPropertyName("userId")]
    public string UserId { get; set; } = default!;

    [JsonPropertyName("sessionId")]
    public string SessionId { get; set; } = default!;

    [JsonPropertyName("status")]
    public string Status { get; set; } = "running";

    [JsonPropertyName("currentStage")]
    public string CurrentStage { get; set; } = default!;

    [JsonPropertyName("stageHistory")]
    public List<StageHistoryEntry>? StageHistory { get; set; }

    [JsonPropertyName("providerUsed")]
    public string? ProviderUsed { get; set; }

    [JsonPropertyName("correlationId")]
    public string CorrelationId { get; set; } = default!;

    [JsonPropertyName("error")]
    public WorkflowError? Error { get; set; }

    [JsonPropertyName("startedAt")]
    public DateTimeOffset StartedAt { get; set; }

    [JsonPropertyName("completedAt")]
    public DateTimeOffset? CompletedAt { get; set; }

    [JsonPropertyName("updatedAt")]
    public DateTimeOffset UpdatedAt { get; set; }

    [JsonPropertyName("output")]
    public ChatResponsePayload? Output { get; set; }
}

public sealed class StageHistoryEntry
{
    [JsonPropertyName("stage")]
    public string Stage { get; set; } = default!;

    [JsonPropertyName("status")]
    public string Status { get; set; } = default!;

    [JsonPropertyName("durationMs")]
    public long DurationMs { get; set; }
}

public sealed class WorkflowError
{
    [JsonPropertyName("code")]
    public string? Code { get; set; }

    [JsonPropertyName("message")]
    public string? Message { get; set; }

    [JsonPropertyName("stage")]
    public string? Stage { get; set; }
}
