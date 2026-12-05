using System.Text.Json.Serialization;

namespace Saphira.Saphi.Core.Entity.Reference;

/// <summary>
/// Every reference list in one payload. Only the lists the bot uses are mapped.
/// </summary>
public class ReferenceData
{
    [JsonPropertyName("categories")]
    public List<Category> Categories { get; set; } = [];

    [JsonPropertyName("characters")]
    public List<Character> Characters { get; set; } = [];

    [JsonPropertyName("engines")]
    public List<EngineType> Engines { get; set; } = [];

    [JsonPropertyName("standards")]
    public List<Standard> Standards { get; set; } = [];

    [JsonPropertyName("game_modes")]
    public List<GameMode> GameModes { get; set; } = [];

    [JsonPropertyName("track_collections")]
    public List<TrackCollection> TrackCollections { get; set; } = [];

    [JsonPropertyName("track_types")]
    public List<TrackType> TrackTypes { get; set; } = [];
}
