using System.Text.Json.Serialization;

namespace ProductDiscovery.Contracts.Models;

public sealed class SessionSummary
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = default!;

    [JsonPropertyName("summaryId")]
    public string SummaryId { get; set; } = default!;

    [JsonPropertyName("sessionId")]
    public string SessionId { get; set; } = default!;

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = default!;

    [JsonPropertyName("userId")]
    public string UserId { get; set; } = default!;

    [JsonPropertyName("summaryVersion")]
    public int SummaryVersion { get; set; }

    [JsonPropertyName("summaryText")]
    public string SummaryText { get; set; } = default!;

    [JsonPropertyName("coveredMessageStart")]
    public int CoveredMessageStart { get; set; }

    [JsonPropertyName("coveredMessageEnd")]
    public int CoveredMessageEnd { get; set; }

    [JsonPropertyName("extractedPreferences")]
    public List<ExtractedPreference>? ExtractedPreferences { get; set; }

    [JsonPropertyName("openQuestions")]
    public List<string>? OpenQuestions { get; set; }

    [JsonPropertyName("recommendedProductIds")]
    public List<string>? RecommendedProductIds { get; set; }

    [JsonPropertyName("createdAt")]
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class ExtractedPreference
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = default!;

    [JsonPropertyName("weight")]
    public double Weight { get; set; }
}
