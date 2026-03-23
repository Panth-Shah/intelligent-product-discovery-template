namespace ProductDiscovery.Contracts.Workflow;

public sealed class ParsedQuery
{
    public string? CategoryIntent { get; set; }
    public Dictionary<string, object> HardConstraints { get; set; } = new();
    public List<string> SoftPreferences { get; set; } = [];
    public string? SemanticQueryText { get; set; }
    public List<string> Keywords { get; set; } = [];
    public double Confidence { get; set; } = 1.0;
    public string? AmbiguityNote { get; set; }
    public bool NeedsClarification { get; set; }
}
