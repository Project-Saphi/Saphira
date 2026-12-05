using System.Text.Json.Serialization;

namespace Saphira.Saphi.Core.Entity.Ranking;

/// <summary>
/// One row of any ranking. Every ranking carries the identity and coverage fields;
/// only the fields of the ranking that was requested are set, the others stay null.
/// With <c>type=country</c> the row is a country: <see cref="Id"/> is null and the country is in <see cref="CountryId"/>.
/// The <c>*_by_category</c> maps are keyed by category id as a string.
/// </summary>
public class RankingEntry
{
    [JsonPropertyName("id")]
    public int? Id { get; set; }

    [JsonPropertyName("username")]
    public string? Username { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("country_id")]
    public int? CountryId { get; set; }

    [JsonPropertyName("country_name")]
    public string? CountryName { get; set; }

    [JsonPropertyName("rank")]
    public int Rank { get; set; }

    [JsonPropertyName("tracks_submitted")]
    public int TracksSubmitted { get; set; }

    [JsonPropertyName("total_tracks")]
    public int? TotalTracks { get; set; }

    // country rows only
    [JsonPropertyName("player_count")]
    public int? PlayerCount { get; set; }

    // points
    [JsonPropertyName("points")]
    public int? Points { get; set; }

    [JsonPropertyName("points_by_category")]
    public Dictionary<string, int?>? PointsByCategory { get; set; }

    // average-finish
    [JsonPropertyName("average_finish")]
    public double? AverageFinish { get; set; }

    // average-finish and average-rank
    [JsonPropertyName("average_by_category")]
    public Dictionary<string, double?>? AverageByCategory { get; set; }

    // average-rank
    [JsonPropertyName("average_rank")]
    public double? AverageRank { get; set; }

    [JsonPropertyName("standard_id")]
    public int? StandardId { get; set; }

    [JsonPropertyName("standard_name")]
    public string? StandardName { get; set; }

    [JsonPropertyName("standard_by_category")]
    public Dictionary<string, int?>? StandardByCategory { get; set; }

    [JsonPropertyName("standard_name_by_category")]
    public Dictionary<string, string?>? StandardNameByCategory { get; set; }

    // total-time
    [JsonPropertyName("total_time")]
    public long? TotalTime { get; set; }

    [JsonPropertyName("total_time_formatted")]
    public string? TotalTimeFormatted { get; set; }

    [JsonPropertyName("time_by_category")]
    public Dictionary<string, CategoryTime>? TimeByCategory { get; set; }

    // sr-pr
    [JsonPropertyName("sr_pr")]
    public double? SrPr { get; set; }

    [JsonPropertyName("sr_pr_by_category")]
    public Dictionary<string, double?>? SrPrByCategory { get; set; }

    // medal-table: keyed by finishing position ("1", "2", "3", "4_5", "6_10", ...)
    [JsonPropertyName("total_medals")]
    public Dictionary<string, int?>? TotalMedals { get; set; }

    [JsonPropertyName("medals_by_category")]
    public Dictionary<string, Dictionary<string, int?>>? MedalsByCategory { get; set; }

    // percentile
    [JsonPropertyName("percentile")]
    public double? Percentile { get; set; }

    [JsonPropertyName("percentile_by_category")]
    public Dictionary<string, double?>? PercentileByCategory { get; set; }

    /// <summary>Medals at a finishing position, overall or within one category.</summary>
    public int GetMedalCount(string position, int? categoryId = null)
    {
        var medals = categoryId.HasValue
            ? MedalsByCategory?.GetValueOrDefault(categoryId.Value.ToString())
            : TotalMedals;

        return medals?.GetValueOrDefault(position) ?? 0;
    }
}

public class CategoryTime
{
    [JsonPropertyName("total")]
    public long Total { get; set; }

    [JsonPropertyName("total_formatted")]
    public string? TotalFormatted { get; set; }

    [JsonPropertyName("tracks")]
    public int Tracks { get; set; }

    [JsonPropertyName("submitted")]
    public int Submitted { get; set; }
}
