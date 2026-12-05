using System.Text.Json.Serialization;

namespace Saphira.Saphi.Api.Response;

public class SiteRecordHistoryMeta : PaginationMeta
{
    [JsonPropertyName("track_id")]
    public int TrackId { get; set; }

    [JsonPropertyName("track_name")]
    public string? TrackName { get; set; }

    [JsonPropertyName("game_mode_id")]
    public int GameModeId { get; set; }

    [JsonPropertyName("category_id")]
    public int CategoryId { get; set; }

    [JsonPropertyName("has_records")]
    public bool HasRecords { get; set; }

    /// <summary>
    /// Timeline events affecting the track, kept apart from the records so they can be marked on a timeline.
    /// Already limited to the requested category and to site-wide events.
    /// </summary>
    [JsonPropertyName("events")]
    public List<SiteRecordHistoryEvent> Events { get; set; } = [];
}

/// <summary>A timeline event as the site record history carries it: a slimmer shape than <c>/events</c>, without ids.</summary>
public class SiteRecordHistoryEvent
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("type")]
    public string? Type { get; set; }

    [JsonPropertyName("color")]
    public string? Color { get; set; }

    [JsonPropertyName("date")]
    public string? Date { get; set; }
}
