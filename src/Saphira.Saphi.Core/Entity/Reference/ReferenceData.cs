using System.Text.Json.Serialization;

namespace Saphira.Saphi.Core.Entity.Reference;

/// <summary>
/// Every reference list in one payload. Only the lists the bot uses are mapped. Characters aren't part of it: they
/// have an endpoint of their own.
/// </summary>
public class ReferenceData
{
    [JsonPropertyName("categories")]
    public List<Category> Categories { get; set; } = [];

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

    [JsonPropertyName("kart_types")]
    public List<KartType> KartTypes { get; set; } = [];
}
