using Microsoft.Extensions.Logging;
using ProductDiscovery.Contracts.Models;
using ProductDiscovery.Contracts.Workflow;
using ProductDiscovery.Persistence.Repositories;

namespace ProductDiscovery.Agents;

public sealed class SessionContextAgent
{
    private readonly SessionRepository _sessions;
    private readonly SessionMessageRepository _messages;
    private readonly SessionSummaryRepository _summaries;
    private readonly UserProfileRepository _userProfiles;
    private readonly ILogger<SessionContextAgent> _logger;

    public SessionContextAgent(
        SessionRepository sessions,
        SessionMessageRepository messages,
        SessionSummaryRepository summaries,
        UserProfileRepository userProfiles,
        ILogger<SessionContextAgent> logger)
    {
        _sessions = sessions;
        _messages = messages;
        _summaries = summaries;
        _userProfiles = userProfiles;
        _logger = logger;
    }

    public async Task<SessionContext> ResolveAsync(string tenantId, string userId, string? sessionId,
        CancellationToken ct = default)
    {
        _logger.LogInformation("Resolving session context for user {UserId}, session {SessionId}", userId, sessionId);

        Session? session = null;
        if (sessionId != null)
        {
            session = await _sessions.GetAsync(userId, sessionId, ct);
        }

        session ??= await _sessions.CreateAsync(tenantId, userId, "web", ct);

        var userProfile = await _userProfiles.GetAsync(tenantId, userId, ct);
        if (userProfile is null)
        {
            userProfile = new UserProfile
            {
                Id = $"{tenantId}:{userId}",
                TenantId = tenantId,
                UserId = userId,
                CreatedAt = DateTimeOffset.UtcNow,
                LastInteractionAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            userProfile = await _userProfiles.UpsertAsync(userProfile, ct);
        }

        var recentMessages = await _messages.GetRecentAsync(session.SessionId, limit: 10, ct);
        var latestSummary = await _summaries.GetLatestAsync(session.SessionId, ct);

        _logger.LogInformation("Session context resolved: {MessageCount} recent messages, summary exists: {HasSummary}",
            recentMessages.Count, latestSummary != null);

        return new SessionContext
        {
            Session = session,
            UserProfile = userProfile,
            RecentMessages = recentMessages,
            LatestSummary = latestSummary
        };
    }
}
