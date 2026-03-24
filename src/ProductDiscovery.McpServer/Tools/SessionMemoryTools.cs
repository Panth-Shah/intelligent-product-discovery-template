using System.ComponentModel;
using ModelContextProtocol.Server;
using ProductDiscovery.Contracts.Models;
using ProductDiscovery.Persistence.Repositories;

namespace ProductDiscovery.McpServer.Tools;

[McpServerToolType]
public sealed class SessionMemoryTools
{
    private readonly SessionRepository _sessionRepo;
    private readonly SessionMessageRepository _messageRepo;
    private readonly SessionSummaryRepository _summaryRepo;

    public SessionMemoryTools(
        SessionRepository sessionRepo,
        SessionMessageRepository messageRepo,
        SessionSummaryRepository summaryRepo)
    {
        _sessionRepo = sessionRepo;
        _messageRepo = messageRepo;
        _summaryRepo = summaryRepo;
    }

    [McpServerTool, Description("Get a session by session ID and user ID.")]
    public Task<Session?> GetSessionAsync(
        [Description("The session ID.")] string sessionId,
        [Description("The user ID that owns the session.")] string userId)
    {
        return _sessionRepo.GetAsync(userId, sessionId);
    }

    [McpServerTool, Description("Get recent session messages.")]
    public Task<List<SessionMessage>> GetRecentMessagesAsync(
        [Description("The session ID.")] string sessionId,
        [Description("Maximum number of messages to retrieve.")] int? limit = null)
    {
        return _messageRepo.GetRecentAsync(sessionId, limit ?? 20);
    }

    [McpServerTool, Description("Append a message to a session.")]
    public Task<SessionMessage> AppendMessageAsync(
        [Description("The session ID.")] string sessionId,
        [Description("The tenant ID.")] string tenantId,
        [Description("The user ID.")] string userId,
        [Description("The message role.")] string role,
        [Description("The message content.")] string content,
        [Description("Optional workflow instance ID associated with the message.")] string? workflowInstanceId = null,
        [Description("Optional metadata for the message.")] Dictionary<string, string>? metadata = null)
    {
        return _messageRepo.AppendAsync(sessionId, tenantId, userId, role, content, workflowInstanceId, metadata);
    }

    [McpServerTool, Description("Get the latest summary for a session.")]
    public Task<SessionSummary?> GetSummaryAsync(
        [Description("The session ID.")] string sessionId)
    {
        return _summaryRepo.GetLatestAsync(sessionId);
    }

    [McpServerTool, Description("Write a new summary for a session.")]
    public Task WriteSummaryAsync(
        [Description("The session ID.")] string sessionId,
        [Description("The tenant ID.")] string tenantId,
        [Description("The user ID.")] string userId,
        [Description("The summary version.")] int summaryVersion,
        [Description("The summary text.")] string summaryText,
        [Description("Covered start message sequence.")] int coveredMessageStart,
        [Description("Covered end message sequence.")] int coveredMessageEnd)
    {
        var summary = new SessionSummary
        {
            SummaryId = $"sum-{Guid.NewGuid():N}",
            SessionId = sessionId,
            TenantId = tenantId,
            UserId = userId,
            SummaryVersion = summaryVersion,
            SummaryText = summaryText,
            CoveredMessageStart = coveredMessageStart,
            CoveredMessageEnd = coveredMessageEnd
        };

        return _summaryRepo.WriteSummaryAsync(summary);
    }

    [McpServerTool, Description("Update the status of a session.")]
    public async Task<Session?> UpdateSessionStatusAsync(
        [Description("The session ID.")] string sessionId,
        [Description("The user ID that owns the session.")] string userId,
        [Description("The new status value.")] string status)
    {
        var session = await _sessionRepo.GetAsync(userId, sessionId);
        if (session is null)
        {
            return null;
        }

        session.Status = status;
        await _sessionRepo.UpsertAsync(session);
        return session;
    }

    [McpServerTool, Description("Link a workflow instance ID to a session.")]
    public async Task<Session?> LinkWorkflowAsync(
        [Description("The session ID.")] string sessionId,
        [Description("The user ID that owns the session.")] string userId,
        [Description("The workflow instance ID.")] string workflowInstanceId)
    {
        var session = await _sessionRepo.GetAsync(userId, sessionId);
        if (session is null)
        {
            return null;
        }

        session.ActiveWorkflowInstanceId = workflowInstanceId;
        await _sessionRepo.UpsertAsync(session);
        return session;
    }
}
