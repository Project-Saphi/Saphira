using System.Text.Json.Serialization;

namespace Saphira.Saphi.Core.Entity.User;

/// <summary>
/// The standard times of one track together with whether a given player has reached each of them.
/// </summary>
public class PlayerTrackStandards
{
    [JsonPropertyName("track_id")]
    public int TrackId { get; set; }

    [JsonPropertyName("track_name")]
    public string TrackName { get; set; } = "";

    [JsonPropertyName("track_author")]
    public string? TrackAuthor { get; set; }

    /// <summary>Keyed by category id, then by standard tier id.</summary>
    [JsonPropertyName("standards")]
    public Dictionary<string, Dictionary<string, PlayerStandardTime>> Standards { get; set; } = [];

    /// <summary>The tiers of a category that have a standard time on this track, keyed by tier id.</summary>
    public Dictionary<int, PlayerStandardTime> GetTiers(int categoryId)
    {
        if (!Standards.TryGetValue(categoryId.ToString(), out var tiers))
        {
            return [];
        }

        return tiers
            .Where(t => int.TryParse(t.Key, out _) && t.Value.Time.HasValue)
            .ToDictionary(t => int.Parse(t.Key), t => t.Value);
    }
}

public class PlayerStandardTime
{
    /// <summary>Null when the track has no standard time for this tier; every tier is listed regardless.</summary>
    [JsonPropertyName("time")]
    public int? Time { get; set; }

    [JsonPropertyName("time_formatted")]
    public string? TimeFormatted { get; set; }

    [JsonPropertyName("achieved")]
    public bool Achieved { get; set; }
}
