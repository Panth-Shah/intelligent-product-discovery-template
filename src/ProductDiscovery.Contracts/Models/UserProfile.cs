using System.Text.Json.Serialization;

namespace ProductDiscovery.Contracts.Models;

public sealed class UserProfile
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = default!;

    [JsonPropertyName("tenantId")]
    public string TenantId { get; set; } = default!;

    [JsonPropertyName("userId")]
    public string UserId { get; set; } = default!;

    [JsonPropertyName("profileVersion")]
    public int ProfileVersion { get; set; } = 1;

    [JsonPropertyName("explicitPreferences")]
    public ExplicitPreferences? ExplicitPreferences { get; set; }

    [JsonPropertyName("inferredPreferences")]
    public List<InferredPreference>? InferredPreferences { get; set; }

    [JsonPropertyName("dislikedAttributes")]
    public List<DislikedAttribute>? DislikedAttributes { get; set; }

    [JsonPropertyName("preferredCategories")]
    public List<string>? PreferredCategories { get; set; }

    [JsonPropertyName("priceSensitivity")]
    public string? PriceSensitivity { get; set; }

    [JsonPropertyName("shippingPreferences")]
    public ShippingPreferences? ShippingPreferences { get; set; }

    [JsonPropertyName("lastInteractionAt")]
    public DateTimeOffset LastInteractionAt { get; set; }

    [JsonPropertyName("createdAt")]
    public DateTimeOffset CreatedAt { get; set; }

    [JsonPropertyName("updatedAt")]
    public DateTimeOffset UpdatedAt { get; set; }

    [JsonPropertyName("_etag")]
    public string? ETag { get; set; }
}

public sealed class ExplicitPreferences
{
    [JsonPropertyName("brands")]
    public List<string>? Brands { get; set; }

    [JsonPropertyName("maxBudget")]
    public decimal? MaxBudget { get; set; }

    [JsonPropertyName("preferredScreenSizes")]
    public List<string>? PreferredScreenSizes { get; set; }
}

public sealed class InferredPreference
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = default!;

    [JsonPropertyName("weight")]
    public double Weight { get; set; }

    [JsonPropertyName("confidence")]
    public double Confidence { get; set; }

    [JsonPropertyName("source")]
    public string? Source { get; set; }
}

public sealed class DislikedAttribute
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = default!;

    [JsonPropertyName("confidence")]
    public double Confidence { get; set; }
}

public sealed class ShippingPreferences
{
    [JsonPropertyName("maxDeliveryDays")]
    public int? MaxDeliveryDays { get; set; }
}
