using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using ProductDiscovery.Agents;
using ProductDiscovery.Contracts.Search;
using ProductDiscovery.Contracts.Workflow;

namespace ProductDiscovery.Functions;

public sealed class ChatActivities
{
    private readonly SessionContextAgent _sessionContextAgent;
    private readonly QueryParserAgent _queryParserAgent;
    private readonly PreferenceEnrichmentAgent _preferenceEnrichmentAgent;
    private readonly RetrievalAgent _retrievalAgent;
    private readonly RankingAgent _rankingAgent;
    private readonly ExplanationAgent _explanationAgent;
    private readonly ResponseComposerAgent _responseComposerAgent;
    private readonly MemoryManagementAgent _memoryManagementAgent;
    private readonly ILogger<ChatActivities> _logger;

    public ChatActivities(
        SessionContextAgent sessionContextAgent,
        QueryParserAgent queryParserAgent,
        PreferenceEnrichmentAgent preferenceEnrichmentAgent,
        RetrievalAgent retrievalAgent,
        RankingAgent rankingAgent,
        ExplanationAgent explanationAgent,
        ResponseComposerAgent responseComposerAgent,
        MemoryManagementAgent memoryManagementAgent,
        ILogger<ChatActivities> logger)
    {
        _sessionContextAgent = sessionContextAgent;
        _queryParserAgent = queryParserAgent;
        _preferenceEnrichmentAgent = preferenceEnrichmentAgent;
        _retrievalAgent = retrievalAgent;
        _rankingAgent = rankingAgent;
        _explanationAgent = explanationAgent;
        _responseComposerAgent = responseComposerAgent;
        _memoryManagementAgent = memoryManagementAgent;
        _logger = logger;
    }

    [Function(nameof(ResolveSessionContext))]
    public async Task<SessionContext> ResolveSessionContext(
        [ActivityTrigger] ResolveSessionContextInput input)
    {
        _logger.LogInformation("Activity: ResolveSessionContext for user {UserId}", input.UserId);
        return await _sessionContextAgent.ResolveAsync(input.TenantId, input.UserId, input.SessionId);
    }

    [Function(nameof(ParseQuery))]
    public async Task<ParsedQuery> ParseQuery(
        [ActivityTrigger] ParseQueryInput input)
    {
        _logger.LogInformation("Activity: ParseQuery");
        return await _queryParserAgent.ParseAsync(input.Message, input.Context);
    }

    [Function(nameof(EnrichPreferences))]
    public async Task<EnrichedSearchCriteria> EnrichPreferences(
        [ActivityTrigger] EnrichPreferencesInput input)
    {
        _logger.LogInformation("Activity: EnrichPreferences");
        return await _preferenceEnrichmentAgent.EnrichAsync(input.ParsedQuery, input.UserProfile);
    }

    [Function(nameof(ExecuteRetrieval))]
    public async Task<RetrievalCandidateSet> ExecuteRetrieval(
        [ActivityTrigger] EnrichedSearchCriteria criteria)
    {
        _logger.LogInformation("Activity: ExecuteRetrieval");
        return await _retrievalAgent.RetrieveAsync(criteria);
    }

    [Function(nameof(RankCandidates))]
    public async Task<RankedRecommendationSet> RankCandidates(
        [ActivityTrigger] RankCandidatesInput input)
    {
        _logger.LogInformation("Activity: RankCandidates with {Count} candidates", input.Candidates.Candidates.Count);
        return await _rankingAgent.RankAsync(input.Candidates, input.Criteria);
    }

    [Function(nameof(GenerateExplanations))]
    public async Task<RecommendationExplanationSet> GenerateExplanations(
        [ActivityTrigger] GenerateExplanationsInput input)
    {
        _logger.LogInformation("Activity: GenerateExplanations");
        return await _explanationAgent.ExplainAsync(input.Ranked, input.Criteria);
    }

    [Function(nameof(ComposeResponse))]
    public async Task<ChatResponsePayload> ComposeResponse(
        [ActivityTrigger] ComposeResponseInput input)
    {
        _logger.LogInformation("Activity: ComposeResponse");
        return await _responseComposerAgent.ComposeAsync(
            input.Ranked, input.Explanations, input.SessionId, input.WorkflowInstanceId);
    }

    [Function(nameof(ComposeClarification))]
    public async Task<ChatResponsePayload> ComposeClarification(
        [ActivityTrigger] ComposeClarificationInput input)
    {
        _logger.LogInformation("Activity: ComposeClarification");
        return await _responseComposerAgent.ComposeClarificationAsync(
            input.ParsedQuery, input.SessionId, input.WorkflowInstanceId);
    }

    [Function(nameof(PersistConversation))]
    public async Task PersistConversation(
        [ActivityTrigger] PersistConversationInput input)
    {
        _logger.LogInformation("Activity: PersistConversation");
        await _memoryManagementAgent.PersistConversationAsync(
            input.Context, input.UserMessage, input.Response,
            input.ParsedQuery, input.EnrichedCriteria, input.Ranked,
            input.WorkflowInstanceId, input.ProviderUsed);
    }

    [Function(nameof(TriggerMemoryCompaction))]
    public async Task TriggerMemoryCompaction(
        [ActivityTrigger] SessionContext context)
    {
        _logger.LogInformation("Activity: TriggerMemoryCompaction");
        await _memoryManagementAgent.TriggerMemoryCompactionAsync(context);
    }
}
