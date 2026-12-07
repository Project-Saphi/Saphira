using System.Text.Json.Serialization;

namespace Saphira.Saphi.Core.Entity.Reference;

/// <summary>A reward players earn on the site. Hidden unlockables are left out of the list until asked for.</summary>
public class Unlockable
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("key")]
    public string Key { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    /// <summary>The unlock condition, e.g. "Play Saphi for 1 hour".</summary>
    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("type")]
    public string Type { get; set; } = "";

    [JsonPropertyName("type_label")]
    public string TypeLabel { get; set; } = "";

    [JsonPropertyName("hidden")]
    public bool Hidden { get; set; }
}
