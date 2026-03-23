using System.Diagnostics;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask;
using Microsoft.Extensions.Logging;
using ProductDiscovery.Contracts.Search;
using ProductDiscovery.Contracts.Workflow;

namespace ProductDiscovery.Functions;

public static class ChatOrchestrator
{
    [Function(nameof(RunChatWorkflow))]
    public static async Task<ChatResponsePayload> RunChatWorkflow(
        [OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var logger = context.CreateReplaySafeLogger(nameof(ChatOrchestrator));
        var input = context.GetInput<OrchestratorInput>()!;

        logger.LogInformation("Starting chat workflow for user {UserId}, session {SessionId}",
            input.Request.UserId, input.Request.SessionId);

        // Step 1: ResolveSessionContext
        var sessionContext = await context.CallActivityAsync<SessionContext>(
            nameof(ChatActivities.ResolveSessionContext),
            new ResolveSessionContextInput(input.Request.TenantId, input.Request.UserId,
                input.Request.SessionId, input.WorkflowInstanceId));

        // Step 2: ParseQuery
        var parsedQuery = await context.CallActivityAsync<ParsedQuery>(
            nameof(ChatActivities.ParseQuery),
            new ParseQueryInput(input.Request.Message, sessionContext));

        // Step 3: Check if clarification is needed
        if (parsedQuery.NeedsClarification)
        {
            var clarification = await context.CallActivityAsync<ChatResponsePayload>(
                nameof(ChatActivities.ComposeClarification),
                new ComposeClarificationInput(parsedQuery, sessionContext.Session.SessionId, input.WorkflowInstanceId));

            await context.CallActivityAsync(
                nameof(ChatActivities.PersistConversation),
                new PersistConversationInput(sessionContext, input.Request.Message, clarification,
                    null, null, null, input.WorkflowInstanceId, "none"));

            return clarification;
        }

        // Step 4: EnrichPreferences
        var enrichedCriteria = await context.CallActivityAsync<EnrichedSearchCriteria>(
            nameof(ChatActivities.EnrichPreferences),
            new EnrichPreferencesInput(parsedQuery, sessionContext.UserProfile));

        // Step 5: ExecuteHybridRetrieval
        var candidateSet = await context.CallActivityAsync<RetrievalCandidateSet>(
            nameof(ChatActivities.ExecuteRetrieval),
            enrichedCriteria);

        // Step 6: RankCandidates
        var rankedSet = await context.CallActivityAsync<RankedRecommendationSet>(
            nameof(ChatActivities.RankCandidates),
            new RankCandidatesInput(candidateSet, enrichedCriteria));

        // Step 7: GenerateExplanations
        var explanationSet = await context.CallActivityAsync<RecommendationExplanationSet>(
            nameof(ChatActivities.GenerateExplanations),
            new GenerateExplanationsInput(rankedSet, enrichedCriteria));

        // Step 8: ComposeResponse
        var response = await context.CallActivityAsync<ChatResponsePayload>(
            nameof(ChatActivities.ComposeResponse),
            new ComposeResponseInput(rankedSet, explanationSet,
                sessionContext.Session.SessionId, input.WorkflowInstanceId));

        // Step 9: PersistConversationArtifacts
        await context.CallActivityAsync(
            nameof(ChatActivities.PersistConversation),
            new PersistConversationInput(sessionContext, input.Request.Message, response,
                parsedQuery, enrichedCriteria, rankedSet, input.WorkflowInstanceId,
                candidateSet.ProviderName));

        // Step 10: TriggerAsyncMemoryCompaction (fire-and-forget per design)
        _ = context.CallActivityAsync(
            nameof(ChatActivities.TriggerMemoryCompaction),
            sessionContext);

        return response;
    }
}

public record OrchestratorInput(ChatRequestPayload Request, string WorkflowInstanceId);
public record ResolveSessionContextInput(string TenantId, string UserId, string? SessionId, string WorkflowInstanceId);
public record ParseQueryInput(string Message, SessionContext Context);
public record EnrichPreferencesInput(ParsedQuery ParsedQuery, Contracts.Models.UserProfile UserProfile);
public record RankCandidatesInput(RetrievalCandidateSet Candidates, EnrichedSearchCriteria Criteria);
public record GenerateExplanationsInput(RankedRecommendationSet Ranked, EnrichedSearchCriteria Criteria);
public record ComposeResponseInput(RankedRecommendationSet Ranked, RecommendationExplanationSet Explanations, string SessionId, string WorkflowInstanceId);
public record ComposeClarificationInput(ParsedQuery ParsedQuery, string SessionId, string WorkflowInstanceId);
public record PersistConversationInput(SessionContext Context, string UserMessage, ChatResponsePayload Response,
    ParsedQuery? ParsedQuery, EnrichedSearchCriteria? EnrichedCriteria, RankedRecommendationSet? Ranked,
    string WorkflowInstanceId, string ProviderUsed);
