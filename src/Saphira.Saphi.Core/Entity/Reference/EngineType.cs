using System.Text.Json.Serialization;

namespace Saphira.Saphi.Core.Entity.Reference;

public class EngineType
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("game_id")]
    public int GameId { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("submission_count")]
    public int SubmissionCount { get; set; }
}
