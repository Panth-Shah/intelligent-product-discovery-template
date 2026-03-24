using Microsoft.Extensions.Logging;
using ProductDiscovery.Contracts.Models;
using ProductDiscovery.Contracts.Workflow;
using ProductDiscovery.Persistence.Repositories;

namespace ProductDiscovery.Agents;

public sealed class MemoryManagementAgent
{
    private readonly SessionMessageRepository _messages;
    private readonly SessionSummaryRepository _summaries;
    private readonly SessionRepository _sessions;
    private readonly UserProfileRepository _userProfiles;
    private readonly WorkflowExecutionRepository _workflows;
    private readonly RecommendationAuditRepository _auditRepo;
    private readonly ILogger<MemoryManagementAgent> _logger;

    private const int SummaryThreshold = 20;

    public MemoryManagementAgent(
        SessionMessageRepository messages,
        SessionSummaryRepository summaries,
        SessionRepository sessions,
        UserProfileRepository userProfiles,
        WorkflowExecutionRepository workflows,
        RecommendationAuditRepository auditRepo,
        ILogger<MemoryManagementAgent> logger)
    {
        _messages = messages;
        _summaries = summaries;
        _sessions = sessions;
        _userProfiles = userProfiles;
        _workflows = workflows;
        _auditRepo = auditRepo;
        _logger = logger;
    }

    public async Task PersistConversationAsync(
        SessionContext context,
        string userMessage,
        ChatResponsePayload response,
        ParsedQuery? parsedQuery,
        EnrichedSearchCriteria? enrichedCriteria,
        RankedRecommendationSet? ranked,
        string workflowInstanceId,
        string providerUsed,
        CancellationToken ct = default)
    {
        _logger.LogInformation("Persisting conversation artifacts for session {SessionId}", context.Session.SessionId);

        await _messages.AppendAsync(
            context.Session.SessionId, context.Session.TenantId, context.Session.UserId,
            "user", userMessage, workflowInstanceId, ct: ct);

        await _messages.AppendAsync(
            context.Session.SessionId, context.Session.TenantId, context.Session.UserId,
            "assistant", response.ResponseText, workflowInstanceId, ct: ct);

        context.Session.LastMessageAt = DateTimeOffset.UtcNow;
        context.Session.ActiveWorkflowInstanceId = workflowInstanceId;

        if (ranked?.Products.Count > 0)
        {
            context.Session.LastRecommendedProductIds = ranked.Products.Select(p => p.ProductId).ToList();
        }

        await _sessions.UpsertAsync(context.Session, ct);

        if (ranked != null && parsedQuery != null && enrichedCriteria != null)
        {
            var audit = new RecommendationAudit
            {
                RecommendationId = $"rec-{Guid.NewGuid():N}",
                WorkflowInstanceId = workflowInstanceId,
                TenantId = context.Session.TenantId,
                UserId = context.Session.UserId,
                SessionId = context.Session.SessionId,
                ProviderUsed = providerUsed,
                ParsedQuery = new ParsedQuerySnapshot
                {
                    Category = parsedQuery.CategoryIntent,
                    MaxPrice = parsedQuery.HardConstraints.TryGetValue("maxPrice", out var mp) ? Convert.ToDecimal(mp) : null,
                    Keywords = parsedQuery.Keywords
                },
                EnrichedCriteria = new EnrichedCriteriaSnapshot
                {
                    PreferredBrands = enrichedCriteria.PreferredBrands,
                    SoftPreferences = enrichedCriteria.PreferenceBoosts.Select(b => b.Name).ToList()
                },
                CandidateProductIds = ranked.Products.Select(p => p.ProductId).ToList(),
                TopProductIds = ranked.Products.Take(10).Select(p => p.ProductId).ToList(),
                RankingReasons = ranked.Products.Take(10).Select(p => new ProductRankingReason
                {
                    ProductId = p.ProductId,
                    ReasonCodes = p.ReasonCodes
                }).ToList()
            };

            await _auditRepo.CreateAsync(audit, ct);
        }

        await _workflows.CompleteAsync(workflowInstanceId, providerUsed, null, ct);
    }

    public async Task TriggerMemoryCompactionAsync(SessionContext context, CancellationToken ct = default)
    {
        _logger.LogInformation("Checking memory compaction for session {SessionId}", context.Session.SessionId);

        var messages = await _messages.GetRecentAsync(context.Session.SessionId, limit: 100, ct);
        if (messages.Count < SummaryThreshold)
        {
            _logger.LogInformation("Session has {Count} messages, below summary threshold", messages.Count);
            return;
        }

        var existingSummary = await _summaries.GetLatestAsync(context.Session.SessionId, ct);
        var startSeq = (existingSummary?.CoveredMessageEnd ?? 0) + 1;
        var uncovered = messages.Where(m => m.Sequence >= startSeq).ToList();

        if (uncovered.Count < SummaryThreshold)
            return;

        var conversationText = string.Join("\n", uncovered.Select(m => $"{m.Role}: {m.Content}"));
        var summaryText = $"Session covered {uncovered.Count} messages from seq {uncovered.First().Sequence} to {uncovered.Last().Sequence}. " +
                         $"Topics discussed: {string.Join(", ", uncovered.Where(m => m.Role == "user").Select(m => m.Content.Split(' ').Take(5)).Select(w => string.Join(" ", w)).Take(5))}.";

        var summary = new SessionSummary
        {
            SummaryId = $"sum-{Guid.NewGuid():N}",
            SessionId = context.Session.SessionId,
            TenantId = context.Session.TenantId,
            UserId = context.Session.UserId,
            SummaryVersion = (existingSummary?.SummaryVersion ?? 0) + 1,
            SummaryText = summaryText,
            CoveredMessageStart = uncovered.First().Sequence,
            CoveredMessageEnd = uncovered.Last().Sequence
        };

        await _summaries.WriteSummaryAsync(summary, ct);
        _logger.LogInformation("Created summary v{Version} covering messages {Start}-{End}",
            summary.SummaryVersion, summary.CoveredMessageStart, summary.CoveredMessageEnd);
    }
}
