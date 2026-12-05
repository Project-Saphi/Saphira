using System.Text.Json.Serialization;

namespace Saphira.Saphi.Core.Entity.Reference;

/// <summary>
/// A leaderboard pool (saphi, community, original). Times are never compared across collections.
/// </summary>
public class TrackCollection
{
    public const string DefaultSlug = "saphi";

    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("slug")]
    public string Slug { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    /// <summary>How a collection is named to players, e.g. "Saphi Tracks".</summary>
    public string DisplayName => ToDisplayName(Name);

    public static string ToDisplayName(string name) =>
        name.EndsWith(" Tracks", StringComparison.OrdinalIgnoreCase) ? name : $"{name} Tracks";

    [JsonPropertyName("is_custom")]
    public bool IsCustom { get; set; }

    [JsonPropertyName("standards_enabled")]
    public bool StandardsEnabled { get; set; }

    [JsonPropertyName("leaderboard_follows_current_version")]
    public bool LeaderboardFollowsCurrentVersion { get; set; }
}
