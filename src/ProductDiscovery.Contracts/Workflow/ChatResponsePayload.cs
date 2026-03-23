namespace ProductDiscovery.Contracts.Workflow;

public sealed class ChatResponsePayload
{
    public string SessionId { get; set; } = default!;
    public string WorkflowInstanceId { get; set; } = default!;
    public string ResponseText { get; set; } = default!;
    public List<RecommendedProduct> Products { get; set; } = [];
    public List<string> FollowUpPrompts { get; set; } = [];
    public bool IsClarificationRequest { get; set; }
    public string? ClarificationMessage { get; set; }
}

public sealed class RecommendedProduct
{
    public string ProductId { get; set; } = default!;
    public string Title { get; set; } = default!;
    public string? Brand { get; set; }
    public decimal Price { get; set; }
    public string? Currency { get; set; }
    public double Score { get; set; }
    public string Explanation { get; set; } = default!;
    public List<string> ReasonCodes { get; set; } = [];
    public int Rank { get; set; }
}
