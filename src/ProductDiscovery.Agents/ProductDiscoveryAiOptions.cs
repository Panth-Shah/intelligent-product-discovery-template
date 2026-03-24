namespace ProductDiscovery.Agents;

public sealed class ProductDiscoveryAiOptions
{
    public const string SectionName = "AzureOpenAI";

    public string? Endpoint { get; set; }

    public string DeploymentName { get; set; } = "gpt-4o-mini";

    public string? ApiKey { get; set; }

    public string CredentialMode { get; set; } = "DefaultAzureCredential";

    public bool Enabled =>
        !string.IsNullOrWhiteSpace(Endpoint) &&
        (!string.IsNullOrWhiteSpace(ApiKey) || CredentialMode.Equals("ApiKey", StringComparison.OrdinalIgnoreCase) == false);
}
