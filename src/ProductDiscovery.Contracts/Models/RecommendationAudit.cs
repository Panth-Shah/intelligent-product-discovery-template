using System.Text.Json.Serialization;

namespace ProductDiscovery.Contracts.Models;

public sealed class RecommendationAudit
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = default!;

    [JsonPropertyName("recommendationId")]
    public string RecommendationId { get; set; } = default!;

    [JsonPropertyName("workflowInstanceId")]
    public string WorkflowInstanceId { get; set; } = default!;

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = default!;

    [JsonPropertyName("userId")]
    public string UserId { get; set; } = default!;

    [JsonPropertyName("sessionId")]
    public string SessionId { get; set; } = default!;

    [JsonPropertyName("providerUsed")]
    public string ProviderUsed { get; set; } = default!;

    [JsonPropertyName("parsedQuery")]
    public ParsedQuerySnapshot? ParsedQuery { get; set; }

    [JsonPropertyName("enrichedCriteria")]
    public EnrichedCriteriaSnapshot? EnrichedCriteria { get; set; }

    [JsonPropertyName("candidateProductIds")]
    public List<string> CandidateProductIds { get; set; } = [];

    [JsonPropertyName("topProductIds")]
    public List<string> TopProductIds { get; set; } = [];

    [JsonPropertyName("rankingReasons")]
    public List<ProductRankingReason> RankingReasons { get; set; } = [];

    [JsonPropertyName("responseSummary")]
    public string? ResponseSummary { get; set; }

    [JsonPropertyName("createdAt")]
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class ParsedQuerySnapshot
{
    [JsonPropertyName("category")]
    public string? Category { get; set; }

    [JsonPropertyName("maxPrice")]
    public decimal? MaxPrice { get; set; }

    [JsonPropertyName("keywords")]
    public List<string>? Keywords { get; set; }
}

public sealed class EnrichedCriteriaSnapshot
{
    [JsonPropertyName("preferredBrands")]
    public List<string>? PreferredBrands { get; set; }

    [JsonPropertyName("softPreferences")]
    public List<string>? SoftPreferences { get; set; }
}

public sealed class ProductRankingReason
{
    [JsonPropertyName("productId")]
    public string ProductId { get; set; } = default!;

    [JsonPropertyName("reasonCodes")]
    public List<string> ReasonCodes { get; set; } = [];
}
