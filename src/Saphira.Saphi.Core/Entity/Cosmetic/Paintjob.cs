using System.Text.Json.Serialization;

namespace Saphira.Saphi.Core.Entity.Cosmetic;

public class Paintjob : Cosmetic
{
    /// <summary>The kart type the paintjob fits; it can be applied on every character of that kart type.</summary>
    [JsonPropertyName("kart_type_id")]
    public int KartTypeId { get; set; }
}
