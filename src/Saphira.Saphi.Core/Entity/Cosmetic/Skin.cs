using System.Text.Json.Serialization;

namespace Saphira.Saphi.Core.Entity.Cosmetic;

public class Skin : Cosmetic
{
    /// <summary>The only character the skin can be applied on.</summary>
    [JsonPropertyName("character_id")]
    public int CharacterId { get; set; }
}
