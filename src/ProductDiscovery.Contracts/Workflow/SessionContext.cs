using ProductDiscovery.Contracts.Models;

namespace ProductDiscovery.Contracts.Workflow;

public sealed class SessionContext
{
    public Session Session { get; set; } = default!;
    public UserProfile UserProfile { get; set; } = default!;
    public List<SessionMessage> RecentMessages { get; set; } = [];
    public SessionSummary? LatestSummary { get; set; }
}
