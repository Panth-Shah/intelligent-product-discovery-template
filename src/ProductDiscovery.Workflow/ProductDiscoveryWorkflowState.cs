using ProductDiscovery.Contracts.Search;
using ProductDiscovery.Contracts.Workflow;

namespace ProductDiscovery.Workflow;

public sealed class ProductDiscoveryWorkflowState
{
    public ProductDiscoveryWorkflowState(ChatRequestPayload request, string workflowInstanceId)
    {
        Request = request;
        WorkflowInstanceId = workflowInstanceId;
    }

    public ChatRequestPayload Request { get; }

    public string WorkflowInstanceId { get; }

    public SessionContext? SessionContext { get; set; }

    public ParsedQuery? ParsedQuery { get; set; }

    public EnrichedSearchCriteria? EnrichedCriteria { get; set; }

    public RetrievalCandidateSet? CandidateSet { get; set; }

    public RankedRecommendationSet? RankedSet { get; set; }

    public RecommendationExplanationSet? ExplanationSet { get; set; }

    public ChatResponsePayload? Response { get; set; }
}
