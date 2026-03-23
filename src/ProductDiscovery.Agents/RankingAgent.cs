using Microsoft.Extensions.Logging;
using ProductDiscovery.Contracts.Search;
using ProductDiscovery.Contracts.Workflow;

namespace ProductDiscovery.Agents;

public sealed class RankingAgent
{
    private readonly ILogger<RankingAgent> _logger;

    private const double RetrievalScoreWeight = 0.3;
    private const double PreferenceScoreWeight = 0.35;
    private const double BusinessScoreWeight = 0.35;

    public RankingAgent(ILogger<RankingAgent> logger)
    {
        _logger = logger;
    }

    public Task<RankedRecommendationSet> RankAsync(RetrievalCandidateSet candidates,
        EnrichedSearchCriteria criteria, CancellationToken ct = default)
    {
        _logger.LogInformation("Ranking {Count} candidates", candidates.Candidates.Count);

        var scored = candidates.Candidates.Select(c =>
        {
            var retrievalScore = c.NormalizedScore;
            var preferenceScore = CalculatePreferenceScore(c, criteria);
            var businessScore = CalculateBusinessScore(c, criteria);

            var finalScore = (retrievalScore * RetrievalScoreWeight)
                + (preferenceScore * PreferenceScoreWeight)
                + (businessScore * BusinessScoreWeight);

            var reasonCodes = BuildReasonCodes(c, criteria);

            return new RankedProduct
            {
                ProductId = c.ProductId,
                Title = c.Title,
                Brand = c.Brand,
                Price = c.Price,
                FinalScore = Math.Round(finalScore, 4),
                RetrievalScore = Math.Round(retrievalScore, 4),
                BusinessScore = Math.Round(businessScore, 4),
                PreferenceScore = Math.Round(preferenceScore, 4),
                ReasonCodes = reasonCodes,
                InStock = c.InStock,
                Rating = c.Rating,
                ShippingDays = c.ShippingDays,
                Description = c.Description,
                Attributes = c.Attributes,
                Tags = c.Tags
            };
        })
        .OrderByDescending(p => p.FinalScore)
        .Take(10)
        .Select((p, i) => { p.Rank = i + 1; return p; })
        .ToList();

        _logger.LogInformation("Ranked top {Count} products, top score: {Score}",
            scored.Count, scored.FirstOrDefault()?.FinalScore);

        return Task.FromResult(new RankedRecommendationSet
        {
            Products = scored,
            PolicyVersion = "1.0"
        });
    }

    private static double CalculatePreferenceScore(RetrievalCandidate candidate, EnrichedSearchCriteria criteria)
    {
        double score = 0.5;
        int factors = 1;

        if (criteria.PreferredBrands.Any(b => b.Equals(candidate.Brand, StringComparison.OrdinalIgnoreCase)))
        {
            score += 0.3;
            factors++;
        }

        if (criteria.MaxPrice.HasValue && candidate.Price <= criteria.MaxPrice.Value)
        {
            var ratio = (double)(1 - (candidate.Price / criteria.MaxPrice.Value));
            score += 0.2 * ratio;
            factors++;
        }

        foreach (var boost in criteria.PreferenceBoosts)
        {
            var tags = candidate.Tags ?? [];
            if (tags.Any(t => t.Contains(boost.Name, StringComparison.OrdinalIgnoreCase)))
            {
                score += 0.15 * boost.Weight;
                factors++;
            }
        }

        return Math.Min(score / Math.Max(factors * 0.3, 1), 1.0);
    }

    private static double CalculateBusinessScore(RetrievalCandidate candidate, EnrichedSearchCriteria criteria)
    {
        double score = 0.5;

        if (candidate.Rating.HasValue)
            score += (candidate.Rating.Value / 5.0) * 0.3;

        if (candidate.InStock)
            score += 0.1;

        if (candidate.ShippingDays.HasValue && candidate.ShippingDays <= 3)
            score += 0.1;

        return Math.Min(score, 1.0);
    }

    private static List<string> BuildReasonCodes(RetrievalCandidate candidate, EnrichedSearchCriteria criteria)
    {
        var codes = new List<string>();

        if (criteria.PreferredBrands.Any(b => b.Equals(candidate.Brand, StringComparison.OrdinalIgnoreCase)))
            codes.Add("BRAND_PREFERENCE");

        if (criteria.MaxPrice.HasValue && candidate.Price <= criteria.MaxPrice.Value)
            codes.Add("PRICE_MATCH");

        if (candidate.Rating >= 4.5)
            codes.Add("HIGH_RATING");

        if (candidate.ShippingDays <= 2)
            codes.Add("FAST_SHIPPING");

        if (candidate.InStock)
            codes.Add("IN_STOCK");

        var tags = candidate.Tags ?? [];
        foreach (var boost in criteria.PreferenceBoosts)
        {
            if (tags.Any(t => t.Contains(boost.Name, StringComparison.OrdinalIgnoreCase)))
                codes.Add($"PREF_{boost.Name.ToUpperInvariant()}");
        }

        return codes;
    }
}
