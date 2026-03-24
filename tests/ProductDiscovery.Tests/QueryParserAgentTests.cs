using Microsoft.Extensions.Logging.Abstractions;
using ProductDiscovery.Agents;
using ProductDiscovery.Contracts.Models;
using ProductDiscovery.Contracts.Workflow;

namespace ProductDiscovery.Tests;

public sealed class QueryParserAgentTests
{
    [Fact]
    public async Task ParseAsync_UsesRuleFallback_WhenAiIsUnavailable()
    {
        var agent = new QueryParserAgent(new StubAgentFactory(), NullLogger<QueryParserAgent>.Instance);
        var context = CreateSessionContext();

        var result = await agent.ParseAsync("Show me lightweight Dell laptops under $1200", context);

        Assert.Equal("laptops", result.CategoryIntent);
        Assert.Equal("Dell", result.HardConstraints["brand"]);
        Assert.Equal(1200m, result.HardConstraints["maxPrice"]);
        Assert.Contains("lightweight", result.SoftPreferences);
        Assert.False(result.NeedsClarification);
    }

    [Fact]
    public async Task ParseAsync_RequestsClarification_WhenIntentIsAmbiguous()
    {
        var agent = new QueryParserAgent(new StubAgentFactory(), NullLogger<QueryParserAgent>.Instance);
        var context = CreateSessionContext();

        var result = await agent.ParseAsync("I need something for work", context);

        Assert.True(result.NeedsClarification);
        Assert.NotNull(result.AmbiguityNote);
    }

    private static SessionContext CreateSessionContext()
    {
        return new SessionContext
        {
            Session = new Session
            {
                SessionId = "s1",
                TenantId = "contoso",
                UserId = "u1"
            },
            UserProfile = new UserProfile
            {
                Id = "contoso:u1",
                TenantId = "contoso",
                UserId = "u1"
            }
        };
    }

    private sealed class StubAgentFactory : IProductDiscoveryAgentFactory
    {
        public bool IsConfigured => false;

        public OpenAI.OpenAIChatClientAgent? TryCreateAgent(string name, string instructions) => null;
    }
}
