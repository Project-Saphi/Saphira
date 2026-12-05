using System.Text.Json.Serialization;

namespace Saphira.Saphi.Api.Response;

public class PlayerStandardsMeta : PaginationMeta
{
    [JsonPropertyName("player_id")]
    public int PlayerId { get; set; }

    /// <summary>Null when the answer covers every collection that has standards.</summary>
    [JsonPropertyName("collection_id")]
    public int? CollectionId { get; set; }

    [JsonPropertyName("game_mode_id")]
    public int GameModeId { get; set; }

    [JsonPropertyName("categories")]
    public List<NamedReference> Categories { get; set; } = [];

    [JsonPropertyName("tiers")]
    public List<NamedReference> Tiers { get; set; } = [];
}

public class NamedReference
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";
}
