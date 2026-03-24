using Azure;
using Azure.AI.OpenAI;
using Azure.Core;
using Azure.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenAI;

namespace ProductDiscovery.Agents;

public sealed class ProductDiscoveryAgentFactory : IProductDiscoveryAgentFactory
{
    private readonly ProductDiscoveryAiOptions _options;
    private readonly ILoggerFactory _loggerFactory;
    private readonly ILogger<ProductDiscoveryAgentFactory> _logger;

    public ProductDiscoveryAgentFactory(
        IOptions<ProductDiscoveryAiOptions> options,
        ILoggerFactory loggerFactory,
        ILogger<ProductDiscoveryAgentFactory> logger)
    {
        _options = options.Value;
        _loggerFactory = loggerFactory;
        _logger = logger;
    }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_options.Endpoint);

    public OpenAIChatClientAgent? TryCreateAgent(string name, string instructions)
    {
        if (string.IsNullOrWhiteSpace(_options.Endpoint))
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(_options.DeploymentName))
        {
            _logger.LogWarning("Azure OpenAI deployment name is not configured. Falling back to deterministic logic.");
            return null;
        }

        var client = CreateClient();
        return new OpenAIChatClientAgent(
            client.GetChatClient(_options.DeploymentName),
            new Microsoft.Agents.AI.ChatClientAgentOptions
            {
                Name = name,
                Instructions = instructions
            },
            _loggerFactory);
    }

    private AzureOpenAIClient CreateClient()
    {
        if (_options.CredentialMode.Equals("ApiKey", StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(_options.ApiKey))
            {
                throw new InvalidOperationException("AzureOpenAI:ApiKey must be configured when CredentialMode is ApiKey.");
            }

            return new AzureOpenAIClient(new Uri(_options.Endpoint!), new AzureKeyCredential(_options.ApiKey));
        }

        if (!string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            return new AzureOpenAIClient(new Uri(_options.Endpoint!), new AzureKeyCredential(_options.ApiKey));
        }

        TokenCredential credential = new DefaultAzureCredential();
        return new AzureOpenAIClient(new Uri(_options.Endpoint!), credential);
    }
}
