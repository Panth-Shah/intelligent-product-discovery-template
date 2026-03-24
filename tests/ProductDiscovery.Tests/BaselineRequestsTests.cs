using System.Text.Json;

namespace ProductDiscovery.Tests;

public sealed class BaselineRequestsTests
{
    [Fact]
    public void SampleRequests_BaselineContainsExpectedScenarios()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Baseline", "sample-requests.json");
        var json = File.ReadAllText(path);
        var document = JsonDocument.Parse(json);
        var requests = document.RootElement.GetProperty("requests").EnumerateArray().ToList();

        Assert.True(requests.Count >= 7);
        Assert.Contains(requests, r => r.GetProperty("name").GetString() == "Ambiguous query (should trigger clarification)");
        Assert.Contains(requests, r => r.GetProperty("name").GetString() == "Brand-specific search");
    }
}
