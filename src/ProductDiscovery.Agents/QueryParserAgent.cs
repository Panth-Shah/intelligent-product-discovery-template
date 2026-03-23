using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using ProductDiscovery.Contracts.Workflow;

namespace ProductDiscovery.Agents;

public sealed class QueryParserAgent
{
    private readonly Kernel _kernel;
    private readonly ILogger<QueryParserAgent> _logger;

    public QueryParserAgent(Kernel kernel, ILogger<QueryParserAgent> logger)
    {
        _kernel = kernel;
        _logger = logger;
    }

    public async Task<ParsedQuery> ParseAsync(string userMessage, SessionContext context,
        CancellationToken ct = default)
    {
        _logger.LogInformation("Parsing query: {Message}", userMessage);

        if (_kernel.GetAllServices<Microsoft.SemanticKernel.ChatCompletion.IChatCompletionService>().Any())
        {
            return await ParseWithLlmAsync(userMessage, context, ct);
        }

        return ParseWithRules(userMessage);
    }

    private async Task<ParsedQuery> ParseWithLlmAsync(string userMessage, SessionContext context,
        CancellationToken ct)
    {
        var prompt = $"""
            Analyze this product search query and extract structured intent.
            Return JSON with: categoryIntent, hardConstraints (maxPrice, brand, etc.), 
            softPreferences (list of strings), semanticQueryText, keywords, confidence (0-1).
            
            Recent context: {JsonSerializer.Serialize(context.RecentMessages.TakeLast(3).Select(m => m.Content))}
            
            User query: {userMessage}
            """;

        try
        {
            var result = await _kernel!.InvokePromptAsync(prompt, cancellationToken: ct);
            var text = result.GetValue<string>() ?? "";
            return JsonSerializer.Deserialize<ParsedQuery>(text) ?? ParseWithRules(userMessage);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "LLM parsing failed, falling back to rule-based parsing");
            return ParseWithRules(userMessage);
        }
    }

    private ParsedQuery ParseWithRules(string userMessage)
    {
        var query = new ParsedQuery
        {
            SemanticQueryText = userMessage,
            Confidence = 0.8
        };

        var lower = userMessage.ToLowerInvariant();

        var categories = new[] { "laptops", "tablets", "phones", "headphones", "monitors", "keyboards", "mice", "cameras" };
        foreach (var cat in categories)
        {
            if (lower.Contains(cat) || lower.Contains(cat.TrimEnd('s')))
            {
                query.CategoryIntent = cat;
                break;
            }
        }

        var priceMatch = Regex.Match(lower, @"under\s*\$?\s*(\d+)|below\s*\$?\s*(\d+)|max\s*\$?\s*(\d+)|less\s*than\s*\$?\s*(\d+)|\$(\d+)\s*(?:budget|max)");
        if (priceMatch.Success)
        {
            var priceStr = priceMatch.Groups.Cast<Group>().Skip(1).First(g => g.Success).Value;
            if (decimal.TryParse(priceStr, out var price))
            {
                query.HardConstraints["maxPrice"] = price;
            }
        }

        var brands = new[] { "Lenovo", "Dell", "HP", "Apple", "Samsung", "Sony", "Asus", "Acer", "Microsoft", "Logitech", "Bose" };
        foreach (var brand in brands)
        {
            if (lower.Contains(brand.ToLowerInvariant()))
            {
                query.HardConstraints["brand"] = brand;
                break;
            }
        }

        var softAttrs = new[] { "lightweight", "portable", "fast", "quiet", "premium", "budget", "durable", "compact", "gaming", "professional" };
        foreach (var attr in softAttrs)
        {
            if (lower.Contains(attr))
                query.SoftPreferences.Add(attr);
        }

        query.Keywords = lower.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w.Length > 3)
            .Distinct()
            .ToList();

        if (query.CategoryIntent == null && query.HardConstraints.Count == 0 && query.SoftPreferences.Count == 0)
        {
            query.NeedsClarification = true;
            query.AmbiguityNote = "Could not determine product category or specific requirements. Please clarify what type of product you're looking for.";
            query.Confidence = 0.3;
        }

        _logger.LogInformation("Parsed query: category={Category}, constraints={Constraints}, confidence={Confidence}",
            query.CategoryIntent, query.HardConstraints.Count, query.Confidence);

        return query;
    }
}
