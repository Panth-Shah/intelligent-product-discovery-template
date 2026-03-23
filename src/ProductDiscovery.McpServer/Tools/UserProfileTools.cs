using ProductDiscovery.Contracts.Models;
using ProductDiscovery.Persistence.Repositories;

namespace ProductDiscovery.McpServer.Tools;

public static class UserProfileTools
{
    public static void MapEndpoints(WebApplication app)
    {
        var group = app.MapGroup("/mcp/user-profile").WithTags("User Profile MCP");

        group.MapGet("/{tenantId}/{userId}", async (string tenantId, string userId, UserProfileRepository repo) =>
        {
            var profile = await repo.GetAsync(tenantId, userId);
            return profile is null ? Results.NotFound() : Results.Ok(profile);
        });

        group.MapPut("/{tenantId}/{userId}/explicit-preferences", async (string tenantId, string userId,
            ExplicitPreferences preferences, UserProfileRepository repo) =>
        {
            var profile = await repo.GetAsync(tenantId, userId);
            if (profile is null) return Results.NotFound();

            profile.ExplicitPreferences = preferences;
            profile.ProfileVersion++;
            await repo.UpsertAsync(profile);
            return Results.Ok(profile);
        });

        group.MapPut("/{tenantId}/{userId}/inferred-preferences", async (string tenantId, string userId,
            UpdateInferredRequest request, UserProfileRepository repo) =>
        {
            await repo.UpdatePreferencesAsync(tenantId, userId, request.Preferences);
            return Results.Ok();
        });

        group.MapGet("/{tenantId}/{userId}/preference-history", async (string tenantId, string userId,
            UserProfileRepository repo) =>
        {
            var profile = await repo.GetAsync(tenantId, userId);
            if (profile is null) return Results.NotFound();
            return Results.Ok(new
            {
                profile.ExplicitPreferences,
                profile.InferredPreferences,
                profile.DislikedAttributes,
                profile.ProfileVersion
            });
        });

        group.MapDelete("/{tenantId}/{userId}/inferred-preferences/{preferenceName}", async (
            string tenantId, string userId, string preferenceName, UserProfileRepository repo) =>
        {
            var profile = await repo.GetAsync(tenantId, userId);
            if (profile is null) return Results.NotFound();

            profile.InferredPreferences?.RemoveAll(p => p.Name == preferenceName);
            profile.ProfileVersion++;
            await repo.UpsertAsync(profile);
            return Results.Ok(profile);
        });
    }

    public record UpdateInferredRequest(List<InferredPreference> Preferences);
}
