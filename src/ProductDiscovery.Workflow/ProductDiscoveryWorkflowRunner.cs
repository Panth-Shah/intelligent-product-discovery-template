using System.Diagnostics;
using Microsoft.Extensions.Logging;
using ProductDiscovery.Agents;
using ProductDiscovery.Contracts.Workflow;
using ProductDiscovery.Persistence.Repositories;

namespace ProductDiscovery.Workflow;

public sealed class ProductDiscoveryWorkflowRunner
{
    private readonly SessionContextAgent _sessionContextAgent;
    private readonly QueryParserAgent _queryParserAgent;
    private readonly PreferenceEnrichmentAgent _preferenceEnrichmentAgent;
    private readonly RetrievalAgent _retrievalAgent;
    private readonly RankingAgent _rankingAgent;
    private readonly ExplanationAgent _explanationAgent;
    private readonly ResponseComposerAgent _responseComposerAgent;
    private readonly MemoryManagementAgent _memoryManagementAgent;
    private readonly WorkflowExecutionRepository _workflowRepo;
    private readonly ILogger<ProductDiscoveryWorkflowRunner> _logger;

    public ProductDiscoveryWorkflowRunner(
        SessionContextAgent sessionContextAgent,
        QueryParserAgent queryParserAgent,
        PreferenceEnrichmentAgent preferenceEnrichmentAgent,
        RetrievalAgent retrievalAgent,
        RankingAgent rankingAgent,
        ExplanationAgent explanationAgent,
        ResponseComposerAgent responseComposerAgent,
        MemoryManagementAgent memoryManagementAgent,
        WorkflowExecutionRepository workflowRepo,
        ILogger<ProductDiscoveryWorkflowRunner> logger)
    {
        _sessionContextAgent = sessionContextAgent;
        _queryParserAgent = queryParserAgent;
        _preferenceEnrichmentAgent = preferenceEnrichmentAgent;
        _retrievalAgent = retrievalAgent;
        _rankingAgent = rankingAgent;
        _explanationAgent = explanationAgent;
        _responseComposerAgent = responseComposerAgent;
        _memoryManagementAgent = memoryManagementAgent;
        _workflowRepo = workflowRepo;
        _logger = logger;
    }

    public async Task<ChatResponsePayload> RunAsync(ChatRequestPayload request, string workflowInstanceId,
        CancellationToken ct = default)
    {
        var state = new ProductDiscoveryWorkflowState(request, workflowInstanceId);

        try
        {
            state.SessionContext = await ExecuteStageAsync("ResolveSessionContext",
                token => _sessionContextAgent.ResolveAsync(request.TenantId!, request.UserId!, request.SessionId, token),
                workflowInstanceId, ct);

            state.ParsedQuery = await ExecuteStageAsync("ParseQuery",
                token => _queryParserAgent.ParseAsync(request.Message, state.SessionContext, token),
                workflowInstanceId, ct);

            if (state.ParsedQuery.NeedsClarification)
            {
                state.Response = await ExecuteStageAsync("ComposeClarification",
                    token => _responseComposerAgent.ComposeClarificationAsync(
                        state.ParsedQuery, state.SessionContext.Session.SessionId, workflowInstanceId, token),
                    workflowInstanceId, ct);

                await ExecuteStageAsync("PersistConversation",
                    token => _memoryManagementAgent.PersistConversationAsync(
                        state.SessionContext, request.Message, state.Response, null, null, null,
                        workflowInstanceId, "none", token),
                    workflowInstanceId, ct);

                await _workflowRepo.CompleteAsync(workflowInstanceId, "none", state.Response, ct);
                return state.Response;
            }

            state.EnrichedCriteria = await ExecuteStageAsync("EnrichPreferences",
                token => _preferenceEnrichmentAgent.EnrichAsync(state.ParsedQuery, state.SessionContext.UserProfile, token),
                workflowInstanceId, ct);

            state.CandidateSet = await ExecuteStageAsync("ExecuteRetrieval",
                token => _retrievalAgent.RetrieveAsync(state.EnrichedCriteria, token),
                workflowInstanceId, ct);

            state.RankedSet = await ExecuteStageAsync("RankCandidates",
                token => _rankingAgent.RankAsync(state.CandidateSet, state.EnrichedCriteria, token),
                workflowInstanceId, ct);

            state.ExplanationSet = await ExecuteStageAsync("GenerateExplanations",
                token => _explanationAgent.ExplainAsync(state.RankedSet, state.EnrichedCriteria, token),
                workflowInstanceId, ct);

            state.Response = await ExecuteStageAsync("ComposeResponse",
                token => _responseComposerAgent.ComposeAsync(
                    state.RankedSet, state.ExplanationSet, state.SessionContext.Session.SessionId, workflowInstanceId, token),
                workflowInstanceId, ct);

            await ExecuteStageAsync("PersistConversation",
                token => _memoryManagementAgent.PersistConversationAsync(
                    state.SessionContext, request.Message, state.Response, state.ParsedQuery, state.EnrichedCriteria,
                    state.RankedSet, workflowInstanceId, state.CandidateSet.ProviderName, token),
                workflowInstanceId, ct);

            _ = Task.Run(async () =>
            {
                try
                {
                    await ExecuteStageAsync("TriggerMemoryCompaction",
                        token => _memoryManagementAgent.TriggerMemoryCompactionAsync(state.SessionContext, token),
                        workflowInstanceId, CancellationToken.None);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Memory compaction failed for workflow {WorkflowInstanceId}", workflowInstanceId);
                }
            }, CancellationToken.None);

            await _workflowRepo.CompleteAsync(workflowInstanceId, state.CandidateSet.ProviderName, state.Response, ct);
            return state.Response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Workflow {WorkflowInstanceId} failed", workflowInstanceId);
            await _workflowRepo.FailAsync(workflowInstanceId, "workflow_failed", ex.Message, ct);
            throw;
        }
    }

    private async Task<T> ExecuteStageAsync<T>(string stage, Func<CancellationToken, Task<T>> operation,
        string workflowInstanceId, CancellationToken ct)
    {
        var stopwatch = Stopwatch.StartNew();
        await _workflowRepo.UpdateStageAsync(workflowInstanceId, stage, "running", 0, ct);
        var result = await operation(ct);
        stopwatch.Stop();
        await _workflowRepo.UpdateStageAsync(workflowInstanceId, stage, "completed", stopwatch.ElapsedMilliseconds, ct);
        return result;
    }

    private async Task ExecuteStageAsync(string stage, Func<CancellationToken, Task> operation,
        string workflowInstanceId, CancellationToken ct)
    {
        var stopwatch = Stopwatch.StartNew();
        await _workflowRepo.UpdateStageAsync(workflowInstanceId, stage, "running", 0, ct);
        await operation(ct);
        stopwatch.Stop();
        await _workflowRepo.UpdateStageAsync(workflowInstanceId, stage, "completed", stopwatch.ElapsedMilliseconds, ct);
    }
}
