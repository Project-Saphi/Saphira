using System.Text.Json.Serialization;

namespace Saphira.Saphi.Core.Entity.User;

public class PlayerUnlockable
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("key")]
    public string Key { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    /// <summary>The unlock condition, or null when the unlockable is hidden.</summary>
    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("type")]
    public string Type { get; set; } = "";

    [JsonPropertyName("type_label")]
    public string TypeLabel { get; set; } = "";

    [JsonPropertyName("hidden")]
    public bool Hidden { get; set; }

    [JsonPropertyName("progress")]
    public bool Progress { get; set; }

    [JsonPropertyName("unlocked")]
    public bool Unlocked { get; set; }

    [JsonPropertyName("unlocked_at")]
    public string? UnlockedAt { get; set; }
}
