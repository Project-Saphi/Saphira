using System.Text.Json.Serialization;

namespace Saphira.Saphi.Core.Entity.Reference;

public class GameMode
{
    public const int TimeTrialId = 1;

    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("slug")]
    public string Slug { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("is_ranked")]
    public bool IsRanked { get; set; }

    [JsonPropertyName("supports_standards")]
    public bool SupportsStandards { get; set; }

    /// <summary><c>asc</c> where the lowest score wins, <c>desc</c> where the highest does.</summary>
    [JsonPropertyName("score_order")]
    public string ScoreOrder { get; set; } = "asc";

    /// <summary><c>time</c> for centiseconds, <c>points</c> for a count.</summary>
    [JsonPropertyName("score_unit")]
    public string ScoreUnit { get; set; } = "time";

    [JsonPropertyName("track_type_ids")]
    public List<int> TrackTypeIds { get; set; } = [];

    [JsonPropertyName("category_ids")]
    public List<int> CategoryIds { get; set; } = [];

    public bool IsScoredInPoints => ScoreUnit == "points";

    public bool IsPlayableOn(int trackTypeId) => TrackTypeIds.Contains(trackTypeId);
}
