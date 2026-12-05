using System.Text.Json.Serialization;

namespace Saphira.Saphi.Core.Entity.Event;

public class TimelineEvent
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("event_type_id")]
    public int EventTypeId { get; set; }

    [JsonPropertyName("event_type_name")]
    public string EventTypeName { get; set; } = "";

    [JsonPropertyName("event_type_color")]
    public string? EventTypeColor { get; set; }

    [JsonPropertyName("track_id")]
    public int? TrackId { get; set; }

    [JsonPropertyName("track_name")]
    public string? TrackName { get; set; }

    [JsonPropertyName("category_id")]
    public int? CategoryId { get; set; }

    [JsonPropertyName("category_name")]
    public string? CategoryName { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("event_date")]
    public string? EventDate { get; set; }

    [JsonPropertyName("created_at")]
    public string? CreatedAt { get; set; }
}
