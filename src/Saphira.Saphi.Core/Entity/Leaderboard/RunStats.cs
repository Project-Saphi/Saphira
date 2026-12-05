using System.Text.Json.Serialization;

namespace Saphira.Saphi.Core.Entity.Leaderboard;

/// <summary>
/// Details some game modes record beside the ranked time. Fields the mode does not record are null.
/// </summary>
public class RunStats
{
    [JsonPropertyName("time_crates_broken")]
    public int? TimeCratesBroken { get; set; }

    [JsonPropertyName("elapsed_time")]
    public int? ElapsedTime { get; set; }

    [JsonPropertyName("rings_collected")]
    public int? RingsCollected { get; set; }

    [JsonPropertyName("laps_survived")]
    public int? LapsSurvived { get; set; }
}
