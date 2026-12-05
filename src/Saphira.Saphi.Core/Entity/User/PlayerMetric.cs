using System.Text.Json.Serialization;

namespace Saphira.Saphi.Core.Entity.User;

/// <summary>
/// One race metric of a player on one track in one game mode. Note that this endpoint uses camelCase keys.
/// </summary>
public class PlayerMetric
{
    [JsonPropertyName("trackId")]
    public int TrackId { get; set; }

    [JsonPropertyName("gameModeId")]
    public int GameModeId { get; set; }

    [JsonPropertyName("key")]
    public string Key { get; set; } = "";

    [JsonPropertyName("value")]
    public double Value { get; set; }

    [JsonPropertyName("formattedValue")]
    public string? FormattedValue { get; set; }

    [JsonPropertyName("label")]
    public string Label { get; set; } = "";

    [JsonPropertyName("updatedAt")]
    public string? UpdatedAt { get; set; }
}

/// <summary>
/// The catalogue entry describing how a metric is merged across sessions and how it is rendered.
/// </summary>
public class MetricDefinition
{
    [JsonPropertyName("key")]
    public string Key { get; set; } = "";

    [JsonPropertyName("label")]
    public string Label { get; set; } = "";

    /// <summary><c>cumulative</c>, <c>maximum</c>, <c>minimum</c>, <c>average</c> or <c>boolean</c>.</summary>
    [JsonPropertyName("type")]
    public string Type { get; set; } = "";

    /// <summary><c>integer</c>, <c>float</c>, <c>distance</c>, <c>duration</c>, <c>seconds</c>, <c>speed</c>, <c>grade</c> or <c>boolean</c>.</summary>
    [JsonPropertyName("format")]
    public string Format { get; set; } = "";
}
