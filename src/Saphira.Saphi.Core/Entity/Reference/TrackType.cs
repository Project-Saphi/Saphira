using System.Text.Json.Serialization;

namespace Saphira.Saphi.Core.Entity.Reference;

/// <summary>
/// The shape of a level (race track, battle arena, adventure hub), which decides the game modes it can be played in.
/// </summary>
public class TrackType
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("slug")]
    public string Slug { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";
}
