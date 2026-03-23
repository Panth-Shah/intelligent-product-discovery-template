using Microsoft.Extensions.Logging;
using ProductDiscovery.Contracts.Models;
using ProductDiscovery.Contracts.Workflow;

namespace ProductDiscovery.Agents;

public sealed class PreferenceEnrichmentAgent
{
    private readonly ILogger<PreferenceEnrichmentAgent> _logger;

    public PreferenceEnrichmentAgent(ILogger<PreferenceEnrichmentAgent> logger)
    {
        _logger = logger;
    }

    public Task<EnrichedSearchCriteria> EnrichAsync(ParsedQuery parsedQuery, UserProfile userProfile,
        CancellationToken ct = default)
    {
        _logger.LogInformation("Enriching preferences for user {UserId}", userProfile.UserId);

        var criteria = new EnrichedSearchCriteria
        {
            CategoryIntent = parsedQuery.CategoryIntent,
            SemanticQueryText = parsedQuery.SemanticQueryText,
            InStockOnly = true
        };

        foreach (var (key, value) in parsedQuery.HardConstraints)
        {
            criteria.StructuredFilters[key] = value;
        }

        if (parsedQuery.HardConstraints.TryGetValue("maxPrice", out var maxPrice))
        {
            criteria.MaxPrice = Convert.ToDecimal(maxPrice);
        }
        else if (userProfile.ExplicitPreferences?.MaxBudget.HasValue == true)
        {
            criteria.MaxPrice = userProfile.ExplicitPreferences.MaxBudget;
            criteria.StructuredFilters["maxPrice"] = criteria.MaxPrice;
        }

        if (userProfile.ExplicitPreferences?.Brands?.Count > 0 &&
            !parsedQuery.HardConstraints.ContainsKey("brand"))
        {
            criteria.PreferredBrands.AddRange(userProfile.ExplicitPreferences.Brands);
        }

        if (parsedQuery.HardConstraints.TryGetValue("brand", out var brand))
        {
            criteria.PreferredBrands = [brand.ToString()!];
        }

        if (userProfile.DislikedAttributes != null)
        {
            foreach (var disliked in userProfile.DislikedAttributes)
            {
                criteria.ExcludedBrands.Add(disliked.Name);
            }
        }

        foreach (var pref in parsedQuery.SoftPreferences)
        {
            criteria.PreferenceBoosts.Add(new PreferenceBoost
            {
                Name = pref,
                Weight = 1.0,
                Source = "current_query"
            });
        }

        if (userProfile.InferredPreferences != null)
        {
            foreach (var inferred in userProfile.InferredPreferences.Where(p => p.Confidence >= 0.7))
            {
                if (!criteria.PreferenceBoosts.Any(b => b.Name == inferred.Name))
                {
                    criteria.PreferenceBoosts.Add(new PreferenceBoost
                    {
                        Name = inferred.Name,
                        Weight = inferred.Weight * 0.8,
                        Source = "inferred_memory"
                    });
                }
            }
        }

        if (userProfile.ShippingPreferences?.MaxDeliveryDays.HasValue == true)
        {
            criteria.MaxShippingDays = userProfile.ShippingPreferences.MaxDeliveryDays;
        }

        _logger.LogInformation("Enriched criteria: {BrandCount} brands, {BoostCount} boosts, maxPrice={MaxPrice}",
            criteria.PreferredBrands.Count, criteria.PreferenceBoosts.Count, criteria.MaxPrice);

        return Task.FromResult(criteria);
    }
}
