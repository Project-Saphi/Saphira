using Saphira.Saphi.Core.Entity.Event;
using System.Text.Json.Serialization;

namespace Saphira.Saphi.Core.Entity.Track;

public class Track
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("author_id")]
    public int? AuthorId { get; set; }

    [JsonPropertyName("author")]
    public string? Author { get; set; }

    [JsonPropertyName("lap_count")]
    public int? LapCount { get; set; }

    [JsonPropertyName("difficulty")]
    public int? Difficulty { get; set; }

    [JsonPropertyName("is_active")]
    public bool IsActive { get; set; }

    [JsonPropertyName("collection_id")]
    public int CollectionId { get; set; }

    [JsonPropertyName("collection")]
    public string Collection { get; set; } = "";

    [JsonPropertyName("type_id")]
    public int TypeId { get; set; }

    [JsonPropertyName("type")]
    public string Type { get; set; } = "";

    /// <summary>Site-relative path of the track's preview image, or null when it has none.</summary>
    [JsonPropertyName("thumbnail_url")]
    public string? ThumbnailUrl { get; set; }

    /// <summary>Site-relative path of the track's wide banner image, or null when it has none.</summary>
    [JsonPropertyName("banner_url")]
    public string? BannerUrl { get; set; }

    [JsonPropertyName("target_times")]
    public List<TargetTime> TargetTimes { get; set; } = [];

    [JsonPropertyName("ctr_token_id")]
    public int? CtrTokenId { get; set; }

    [JsonPropertyName("ctr_token_color")]
    public string? CtrTokenColor { get; set; }

    [JsonPropertyName("submission_count")]
    public int SubmissionCount { get; set; }

    [JsonPropertyName("average_rating")]
    public double? AverageRating { get; set; }

    [JsonPropertyName("rating_count")]
    public int RatingCount { get; set; }

    [JsonPropertyName("created_at")]
    public string? CreatedAt { get; set; }

    /// <summary>Only present when requested with <c>include_standards</c>.</summary>
    [JsonPropertyName("standards")]
    public List<TrackStandard>? Standards { get; set; }

    /// <summary>Only present when requested with <c>include_events</c>.</summary>
    [JsonPropertyName("events")]
    public List<TimelineEvent>? Events { get; set; }
}

public class TrackStandard
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("track_id")]
    public int TrackId { get; set; }

    [JsonPropertyName("tier_id")]
    public int TierId { get; set; }

    [JsonPropertyName("tier_name")]
    public string TierName { get; set; } = "";

    [JsonPropertyName("tier_numeric_value")]
    public int? TierNumericValue { get; set; }

    [JsonPropertyName("game_mode_id")]
    public int GameModeId { get; set; }

    [JsonPropertyName("category_id")]
    public int CategoryId { get; set; }

    [JsonPropertyName("category_name")]
    public string CategoryName { get; set; } = "";

    [JsonPropertyName("time")]
    public int Time { get; set; }

    [JsonPropertyName("time_formatted")]
    public string TimeFormatted { get; set; } = "";
}

public class TargetTime
{
    public const string RelicSapphire = "relic_sapphire";
    public const string RelicGold = "relic_gold";
    public const string RelicPlatinum = "relic_platinum";
    public const string CrystalChallenge = "crystal_challenge";

    [JsonPropertyName("kind")]
    public string Kind { get; set; } = "";

    [JsonPropertyName("time")]
    public int Time { get; set; }

    [JsonPropertyName("time_formatted")]
    public string TimeFormatted { get; set; } = "";
}
