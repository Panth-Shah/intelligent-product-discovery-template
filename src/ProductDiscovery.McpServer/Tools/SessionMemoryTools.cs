using ProductDiscovery.Persistence.Repositories;

namespace ProductDiscovery.McpServer.Tools;

public static class SessionMemoryTools
{
    public static void MapEndpoints(WebApplication app)
    {
        var group = app.MapGroup("/mcp/session-memory").WithTags("Session Memory MCP");

        group.MapGet("/session/{sessionId}", async (string sessionId, string userId, SessionRepository repo) =>
        {
            var session = await repo.GetAsync(userId, sessionId);
            return session is null ? Results.NotFound() : Results.Ok(session);
        });

        group.MapGet("/session/{sessionId}/messages", async (string sessionId, int? limit,
            SessionMessageRepository repo) =>
        {
            var messages = await repo.GetRecentAsync(sessionId, limit ?? 20);
            return Results.Ok(messages);
        });

        group.MapPost("/session/{sessionId}/messages", async (string sessionId, AppendMessageRequest request,
            SessionMessageRepository repo) =>
        {
            var msg = await repo.AppendAsync(
                sessionId, request.TenantId, request.UserId,
                request.Role, request.Content, request.WorkflowInstanceId,
                request.Metadata);
            return Results.Created($"/mcp/session-memory/session/{sessionId}/messages/{msg.MessageId}", msg);
        });

        group.MapGet("/session/{sessionId}/summary", async (string sessionId, SessionSummaryRepository repo) =>
        {
            var summary = await repo.GetLatestAsync(sessionId);
            return summary is null ? Results.NotFound() : Results.Ok(summary);
        });

        group.MapPost("/session/{sessionId}/summary", async (string sessionId,
            WriteSummaryRequest request, SessionSummaryRepository repo) =>
        {
            var summary = new Contracts.Models.SessionSummary
            {
                SummaryId = $"sum-{Guid.NewGuid():N}",
                SessionId = sessionId,
                TenantId = request.TenantId,
                UserId = request.UserId,
                SummaryVersion = request.SummaryVersion,
                SummaryText = request.SummaryText,
                CoveredMessageStart = request.CoveredMessageStart,
                CoveredMessageEnd = request.CoveredMessageEnd
            };
            await repo.WriteSummaryAsync(summary);
            return Results.Created($"/mcp/session-memory/session/{sessionId}/summary/{summary.SummaryId}", summary);
        });

        group.MapPatch("/session/{sessionId}/status", async (string sessionId, string userId,
            UpdateStatusRequest request, SessionRepository repo) =>
        {
            var session = await repo.GetAsync(userId, sessionId);
            if (session is null) return Results.NotFound();
            session.Status = request.Status;
            await repo.UpsertAsync(session);
            return Results.Ok(session);
        });

        group.MapPatch("/session/{sessionId}/workflow", async (string sessionId, string userId,
            LinkWorkflowRequest request, SessionRepository repo) =>
        {
            var session = await repo.GetAsync(userId, sessionId);
            if (session is null) return Results.NotFound();
            session.ActiveWorkflowInstanceId = request.WorkflowInstanceId;
            await repo.UpsertAsync(session);
            return Results.Ok(session);
        });
    }

    public record AppendMessageRequest(string TenantId, string UserId, string Role, string Content,
        string? WorkflowInstanceId = null, Dictionary<string, string>? Metadata = null);

    public record WriteSummaryRequest(string TenantId, string UserId, int SummaryVersion,
        string SummaryText, int CoveredMessageStart, int CoveredMessageEnd);

    public record UpdateStatusRequest(string Status);

    public record LinkWorkflowRequest(string WorkflowInstanceId);
}
