using System.Text.Json.Serialization;

namespace Saphira.Saphi.Core.Entity.Track;

/// <summary>
/// A track as listed by the leaderboard overview, which is the only listing that carries a thumbnail and a player count.
/// </summary>
public class LeaderboardTrack
{
    [JsonPropertyName("track_id")]
    public int TrackId { get; set; }

    [JsonPropertyName("track_name")]
    public string TrackName { get; set; } = "";

    [JsonPropertyName("author")]
    public string? Author { get; set; }

    [JsonPropertyName("collection_id")]
    public int CollectionId { get; set; }

    [JsonPropertyName("type_id")]
    public int TypeId { get; set; }

    [JsonPropertyName("submission_count")]
    public int SubmissionCount { get; set; }

    [JsonPropertyName("player_count")]
    public int PlayerCount { get; set; }

    [JsonPropertyName("thumbnail_url")]
    public string? ThumbnailUrl { get; set; }
}
