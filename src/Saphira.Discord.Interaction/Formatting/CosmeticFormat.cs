using Saphira.Discord.Messaging;
using Saphira.Saphi.Core.Entity.Cosmetic;
using Saphira.Saphi.Core.Entity.Reference;

namespace Saphira.Discord.Interaction.Formatting;

/// <summary>How the cosmetics commands describe a paintjob, skin or set of wheels.</summary>
public static class CosmeticFormat
{
    /// <summary>
    /// Author, what the cosmetic applies to or looks like (<paramref name="detail"/>, left out when empty), what unlocks
    /// it, and its id, one per line.
    /// </summary>
    public static string Describe(Cosmetic cosmetic, string kind, string? detail, IReadOnlyDictionary<int, Unlockable> unlockables)
    {
        var lines = new List<string?>
        {
            !string.IsNullOrWhiteSpace(cosmetic.Author) ? $"by {MessageTextFormat.Bold(SaphiFormat.Escape(cosmetic.Author))}" : MessageTextFormat.Italic("unknown author"),
            detail,
            Unlock(cosmetic, unlockables),
            MessageTextFormat.Subtext($"{kind} #{cosmetic.Id}")
        };

        return string.Join("\n", lines.Where(l => !string.IsNullOrWhiteSpace(l)));
    }

    /// <summary>
    /// Free to use, or the condition that unlocks it. Hidden unlockables aren't listed by the API, so their condition
    /// stays a secret here too.
    /// </summary>
    public static string Unlock(Cosmetic cosmetic, IReadOnlyDictionary<int, Unlockable> unlockables)
    {
        if (cosmetic.UnlockableId is not { } unlockableId)
        {
            return "🔓 Free to use";
        }

        return unlockables.TryGetValue(unlockableId, out var unlockable)
            ? $"🔒 {SaphiFormat.Escape(string.IsNullOrWhiteSpace(unlockable.Description) ? unlockable.Name : unlockable.Description)}"
            : "🔒 Secret unlock";
    }

    /// <summary>The effects of the wheels' layers, e.g. "✨ Roll · Skidmarks", or null when they have none.</summary>
    public static string? Effect(WheelEffect? effect)
    {
        var layers = effect?.Layers.Select(l => Humanize(l.Type)).ToList() ?? [];

        return layers.Count > 0 ? $"✨ {SaphiFormat.Dotted([.. layers])}" : null;
    }

    /// <summary>One line per layer with an effect, e.g. "**Surface**: Roll"; empty when the wheels have none.</summary>
    public static List<string> EffectLines(WheelEffect? effect) =>
        [.. effect?.NamedLayers.Select(l => $"{MessageTextFormat.Bold(l.Name)}: {Humanize(l.Layer.Type)}") ?? []];

    /// <summary><c>color_cycle</c> becomes "Color cycle".</summary>
    public static string Humanize(string type)
    {
        var words = type.Replace('_', ' ').Trim();
        return words.Length == 0 ? words : char.ToUpperInvariant(words[0]) + words[1..];
    }
}
