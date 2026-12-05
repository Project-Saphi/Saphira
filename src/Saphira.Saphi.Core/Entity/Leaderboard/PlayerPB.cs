using System.Text.Json.Serialization;

namespace Saphira.Saphi.Core.Entity.Leaderboard;

public class PlayerPB : IScore
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("track_id")]
    public int TrackId { get; set; }

    [JsonPropertyName("track_name")]
    public string TrackName { get; set; } = "";

    [JsonPropertyName("game_mode_id")]
    public int GameModeId { get; set; }

    [JsonPropertyName("category_id")]
    public int CategoryId { get; set; }

    [JsonPropertyName("category_name")]
    public string CategoryName { get; set; } = "";

    [JsonPropertyName("character_id")]
    public int CharacterId { get; set; }

    [JsonPropertyName("character_name")]
    public string CharacterName { get; set; } = "";

    /// <summary>Null on the overall best when requested with <c>per_engine</c>.</summary>
    [JsonPropertyName("engine_id")]
    public int? EngineId { get; set; }

    [JsonPropertyName("engine_name")]
    public string? EngineName { get; set; }

    [JsonPropertyName("time")]
    public int Time { get; set; }

    [JsonPropertyName("time_formatted")]
    public string TimeFormatted { get; set; } = "";

    [JsonPropertyName("stats")]
    public RunStats? Stats { get; set; }

    [JsonPropertyName("submitted_at")]
    public string? SubmittedAt { get; set; }

    [JsonPropertyName("rank")]
    public int? Rank { get; set; }

    [JsonPropertyName("standard_id")]
    public int? StandardId { get; set; }

    [JsonPropertyName("standard_name")]
    public string? StandardName { get; set; }

    [JsonPropertyName("sr_pr")]
    public double? SrPr { get; set; }

    [JsonPropertyName("points")]
    public int? Points { get; set; }

    [JsonPropertyName("percentile")]
    public double? Percentile { get; set; }
}
