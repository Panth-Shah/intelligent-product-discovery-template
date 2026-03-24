using System.ComponentModel;
using ModelContextProtocol.Server;
using ProductDiscovery.Contracts.Models;
using ProductDiscovery.Persistence.Repositories;

namespace ProductDiscovery.McpServer.Tools;

[McpServerToolType]
public sealed class UserProfileTools
{
    private readonly UserProfileRepository _repo;

    public UserProfileTools(UserProfileRepository repo)
    {
        _repo = repo;
    }

    [McpServerTool, Description("Get a user profile by tenant and user ID.")]
    public Task<UserProfile?> GetProfileAsync(
        [Description("The tenant ID.")] string tenantId,
        [Description("The user ID.")] string userId)
    {
        return _repo.GetAsync(tenantId, userId);
    }

    [McpServerTool, Description("Replace explicit preferences for a user profile.")]
    public async Task<UserProfile?> UpdateExplicitPreferencesAsync(
        [Description("The tenant ID.")] string tenantId,
        [Description("The user ID.")] string userId,
        [Description("The explicit preferences object.")] ExplicitPreferences preferences)
    {
        var profile = await _repo.GetAsync(tenantId, userId);
        if (profile is null)
        {
            return null;
        }

        profile.ExplicitPreferences = preferences;
        profile.ProfileVersion++;
        return await _repo.UpsertAsync(profile);
    }

    [McpServerTool, Description("Update inferred preferences for a user profile.")]
    public Task UpdateInferredPreferencesAsync(
        [Description("The tenant ID.")] string tenantId,
        [Description("The user ID.")] string userId,
        [Description("The inferred preferences to persist.")] List<InferredPreference> preferences)
    {
        return _repo.UpdatePreferencesAsync(tenantId, userId, preferences);
    }

    [McpServerTool, Description("Get preference history for a user profile.")]
    public async Task<object?> GetPreferenceHistoryAsync(
        [Description("The tenant ID.")] string tenantId,
        [Description("The user ID.")] string userId)
    {
        var profile = await _repo.GetAsync(tenantId, userId);
        return profile is null
            ? null
            : new
            {
                profile.ExplicitPreferences,
                profile.InferredPreferences,
                profile.DislikedAttributes,
                profile.ProfileVersion
            };
    }

    [McpServerTool, Description("Delete one inferred preference by name.")]
    public async Task<UserProfile?> DeleteInferredPreferenceAsync(
        [Description("The tenant ID.")] string tenantId,
        [Description("The user ID.")] string userId,
        [Description("The inferred preference name to remove.")] string preferenceName)
    {
        var profile = await _repo.GetAsync(tenantId, userId);
        if (profile is null)
        {
            return null;
        }

        profile.InferredPreferences?.RemoveAll(p => p.Name == preferenceName);
        profile.ProfileVersion++;
        return await _repo.UpsertAsync(profile);
    }
}
