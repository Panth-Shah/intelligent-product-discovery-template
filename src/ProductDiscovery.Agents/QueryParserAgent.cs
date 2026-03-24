using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using OpenAI.Chat;
using ProductDiscovery.Contracts.Workflow;

namespace ProductDiscovery.Agents;

public sealed class QueryParserAgent
{
    private readonly IProductDiscoveryAgentFactory _agentFactory;
    private readonly ILogger<QueryParserAgent> _logger;

    public QueryParserAgent(IProductDiscoveryAgentFactory agentFactory, ILogger<QueryParserAgent> logger)
    {
        _agentFactory = agentFactory;
        _logger = logger;
    }

    public async Task<ParsedQuery> ParseAsync(string userMessage, SessionContext context,
        CancellationToken ct = default)
    {
        _logger.LogInformation("Parsing query: {Message}", userMessage);

        if (_agentFactory.IsConfigured)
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
            Return only JSON with these fields:
            - categoryIntent: string or null
            - hardConstraints: object
            - softPreferences: string[]
            - semanticQueryText: string
            - keywords: string[]
            - confidence: number from 0 to 1
            - ambiguityNote: string or null
            - needsClarification: boolean

            Recent context: {JsonSerializer.Serialize(context.RecentMessages.TakeLast(3).Select(m => m.Content))}

            User query: {userMessage}
            """;

        try
        {
            var agent = _agentFactory.TryCreateAgent(
                name: "query-parser",
                instructions: """
                    You extract structured product-discovery intent.
                    Return only valid JSON and never wrap it in markdown.
                    If the request is ambiguous, set needsClarification to true and include ambiguityNote.
                    """);

            if (agent is null)
            {
                return ParseWithRules(userMessage);
            }

            var response = await agent.RunAsync([new UserChatMessage(prompt)], cancellationToken: ct);
            var text = response.ToString() ?? string.Empty;
            var parsed = JsonSerializer.Deserialize<ParsedQuery>(text, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            return parsed is null ? ParseWithRules(userMessage) : Normalize(parsed, userMessage);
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
            {
                query.SoftPreferences.Add(attr);
            }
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

    private static ParsedQuery Normalize(ParsedQuery parsed, string userMessage)
    {
        parsed.SemanticQueryText ??= userMessage;
        parsed.HardConstraints ??= [];
        parsed.SoftPreferences ??= [];
        parsed.Keywords ??= [];

        if (parsed.HardConstraints.TryGetValue("maxPrice", out var maxPrice) &&
            maxPrice is JsonElement element &&
            element.ValueKind == JsonValueKind.Number &&
            element.TryGetDecimal(out var decimalValue))
        {
            parsed.HardConstraints["maxPrice"] = decimalValue;
        }

        return parsed;
    }
}
