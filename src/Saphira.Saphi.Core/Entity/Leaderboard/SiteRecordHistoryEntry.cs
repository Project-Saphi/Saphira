using System.Text.Json.Serialization;

namespace Saphira.Saphi.Core.Entity.Leaderboard;

/// <summary>
/// One step of a track's site record progression.
/// </summary>
public class SiteRecordHistoryEntry
{
    [JsonPropertyName("index")]
    public int Index { get; set; }

    [JsonPropertyName("user_id")]
    public int UserId { get; set; }

    [JsonPropertyName("username")]
    public string Username { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("country_id")]
    public int? CountryId { get; set; }

    [JsonPropertyName("country_name")]
    public string? CountryName { get; set; }

    [JsonPropertyName("time")]
    public int Time { get; set; }

    [JsonPropertyName("time_formatted")]
    public string TimeFormatted { get; set; } = "";

    /// <summary>Null on the first record of each track version.</summary>
    [JsonPropertyName("improvement")]
    public int? Improvement { get; set; }

    [JsonPropertyName("improvement_formatted")]
    public string? ImprovementFormatted { get; set; }

    [JsonPropertyName("character_id")]
    public int CharacterId { get; set; }

    [JsonPropertyName("character_name")]
    public string CharacterName { get; set; } = "";

    [JsonPropertyName("engine_id")]
    public int EngineId { get; set; }

    [JsonPropertyName("engine_name")]
    public string EngineName { get; set; } = "";

    [JsonPropertyName("standard_tier_id")]
    public int? StandardTierId { get; set; }

    [JsonPropertyName("standard_tier_name")]
    public string? StandardTierName { get; set; }

    [JsonPropertyName("submit_date")]
    public string? SubmitDate { get; set; }

    [JsonPropertyName("submission_id")]
    public int SubmissionId { get; set; }

    [JsonPropertyName("track_media_version")]
    public string? TrackMediaVersion { get; set; }

    [JsonPropertyName("is_ranked")]
    public bool IsRanked { get; set; } = true;
}
