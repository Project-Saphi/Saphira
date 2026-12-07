using System.Text.Json.Serialization;

namespace Saphira.Saphi.Core.Entity.Reference;

/// <summary>The vehicle a character drives: the kart or the hovercraft. A paintjob fits every character of its kart type.</summary>
public class KartType
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("slug")]
    public string Slug { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("has_wheels")]
    public bool HasWheels { get; set; }
}
