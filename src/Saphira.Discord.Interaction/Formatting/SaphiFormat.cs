using Saphira.Discord.Messaging;
using Saphira.Discord.Messaging.EmoteMapper;
using Saphira.Saphi.Core;
using Saphira.Saphi.Core.Entity.Leaderboard;
using Saphira.Saphi.Core.Entity.Reference;
using System.Globalization;

namespace Saphira.Discord.Interaction.Formatting;

/// <summary>
/// The building blocks every Saphi card is made of, so a time, a player or a placement reads the same everywhere.
/// Scores and placements are set in inline code: monospace keeps them lined up from row to row.
/// </summary>
public static class SaphiFormat
{
    public const string Separator = " · ";

    /// <summary>A score in its mode's unit: a time for most modes, points for the ring rally.</summary>
    public static string Score(IScore score, GameMode gameMode) => Score(score.TimeFormatted, gameMode);

    public static string Score(string timeFormatted, GameMode gameMode) =>
        gameMode.IsScoredInPoints ? $"{timeFormatted} pts" : timeFormatted;

    /// <summary>Medals for the podium, the placement for everyone else.</summary>
    public static string Rank(int? rank)
    {
        if (rank is null or < 1)
        {
            return "–";
        }

        return rank <= 3 ? RankFormatter.ToMedalFormat(rank.Value) : $"#{rank}";
    }

    public static string Country(string? countryName) =>
        CountryEmoteMapper.MapCountryToEmote(countryName ?? "") ?? ":united_nations:";

    /// <summary>A player's flag and bold name.</summary>
    public static string Player(string name, string? countryName) =>
        $"{Country(countryName)} {MessageTextFormat.Bold(Escape(name))}";

    /// <summary>The character's emote, or its name when no emote exists for it yet.</summary>
    public static string Character(string? characterName)
    {
        if (string.IsNullOrWhiteSpace(characterName))
        {
            return "";
        }

        return CharacterEmoteMapper.MapCharacterToEmote(characterName) ?? MessageTextFormat.Italic(characterName);
    }

    public static string Engine(string? engineName)
    {
        if (string.IsNullOrWhiteSpace(engineName))
        {
            return "";
        }

        return EngineEmoteMapper.MapEngineToEmote(engineName) ?? MessageTextFormat.Italic(engineName);
    }

    /// <summary>The standard tier's emote, or its name for tiers without one. Empty when no standard was reached.</summary>
    public static string Standard(int? standardId, string? standardName)
    {
        if (standardId == null)
        {
            return "";
        }

        return TierEmoteMapper.MapTierToEmote(standardId.Value.ToString())
            ?? (string.IsNullOrWhiteSpace(standardName) ? "" : MessageTextFormat.Bold(standardName));
    }

    /// <summary>"3 days ago", rendered by Discord in the reader's time zone.</summary>
    public static string Relative(string? utcTimestamp)
    {
        var parsed = SaphiTimestamp.Parse(utcTimestamp);
        return parsed.HasValue ? MessageTextFormat.RelativeTime(parsed.Value) : "";
    }

    /// <summary>A short date, rendered by Discord in the reader's time zone.</summary>
    public static string Date(string? utcTimestamp)
    {
        var parsed = SaphiTimestamp.Parse(utcTimestamp);
        return parsed.HasValue ? MessageTextFormat.ShortDate(parsed.Value) : "–";
    }

    public static string Number(double value, int decimals = 0) =>
        value.ToString(decimals == 0 ? "N0" : $"N{decimals}", CultureInfo.InvariantCulture);

    public static string Percent(double ratio) =>
        (ratio * 100).ToString("0.00", CultureInfo.InvariantCulture) + "%";

    /// <summary>Joins the parts that are not empty with single spaces.</summary>
    public static string Join(params string?[] parts) =>
        string.Join(" ", parts.Where(p => !string.IsNullOrWhiteSpace(p)));

    /// <summary>Joins the parts that are not empty with a middle dot.</summary>
    public static string Dotted(params string?[] parts) =>
        string.Join(Separator, parts.Where(p => !string.IsNullOrWhiteSpace(p)));

    /// <summary>Keeps player-chosen names from being read as markdown.</summary>
    public static string Escape(string text) =>
        text.Replace("\\", "\\\\").Replace("*", "\\*").Replace("_", "\\_").Replace("~", "\\~").Replace("`", "\\`").Replace("|", "\\|");
}
