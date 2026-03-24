namespace ProductDiscovery.Agents;

public interface IProductDiscoveryAgentFactory
{
    bool IsConfigured { get; }

    OpenAI.OpenAIChatClientAgent? TryCreateAgent(string name, string instructions);
}
