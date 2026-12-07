using System.Text.Json.Serialization;

namespace Saphira.Saphi.Core.Entity.Cosmetic;

/// <summary>
/// The effects of a set of wheels, one per layer. Only the type of each layer is mapped: its settings (colours,
/// speeds and so on) depend on the type.
/// </summary>
public class WheelEffect
{
    [JsonPropertyName("surface")]
    public WheelEffectLayer? Surface { get; set; }

    [JsonPropertyName("marks")]
    public WheelEffectLayer? Marks { get; set; }

    [JsonPropertyName("impact")]
    public WheelEffectLayer? Impact { get; set; }

    /// <summary>The layers that have an effect, in the order surface, marks, impact.</summary>
    [JsonIgnore]
    public IEnumerable<WheelEffectLayer> Layers => NamedLayers.Select(l => l.Layer);

    /// <summary>The layers that have an effect with the name of the layer, in the order surface, marks, impact.</summary>
    [JsonIgnore]
    public IEnumerable<(string Name, WheelEffectLayer Layer)> NamedLayers =>
        new (string Name, WheelEffectLayer? Layer)[] { ("Surface", Surface), ("Marks", Marks), ("Impact", Impact) }
            .Where(l => l.Layer != null && !string.IsNullOrWhiteSpace(l.Layer.Type) && l.Layer.Type != WheelEffectLayer.NoEffect)
            .Select(l => (l.Name, l.Layer!));
}

public class WheelEffectLayer
{
    public const string NoEffect = "none";

    /// <summary>The effect's type, e.g. <c>roll</c> or <c>skidmarks</c>; <c>none</c> for no effect.</summary>
    [JsonPropertyName("type")]
    public string Type { get; set; } = NoEffect;
}
