using System.Text.Json.Serialization;

namespace Saphira.Saphi.Core.Entity.Cosmetic;

public class Wheels : Cosmetic
{
    /// <summary>The look the game renders for the wheels, or null for none.</summary>
    [JsonPropertyName("effect")]
    public WheelEffect? Effect { get; set; }
}
