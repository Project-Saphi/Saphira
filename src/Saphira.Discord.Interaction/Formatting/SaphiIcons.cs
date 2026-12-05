using Discord;
using Saphira.Saphi.Core.Entity.Ranking;
using Saphira.Saphi.Core.Entity.Reference;

namespace Saphira.Discord.Interaction.Formatting;

/// <summary>
/// Icons for the switcher buttons. Modes are matched by slug, which is stable, rather than by name or id.
/// </summary>
public static class SaphiIcons
{
    private static readonly Dictionary<string, string> GameModes = new()
    {
        { "time_trial", "⏱️" },
        { "relic_race", "🏆" },
        { "ctr_challenge", "🪙" },
        { "arcade", "🎁" },
        { "crystal_challenge", "💎" },
        { "ring_rally", "💍" }
    };

    // category ids are fixed by the API: 1 is Course, 2 is Lap
    private static readonly Dictionary<int, string> Categories = new()
    {
        { 1, "🏁" },
        { 2, "🔁" }
    };

    private static readonly Dictionary<string, string> Collections = new()
    {
        { "saphi", "💠" },
        { "community", "🌍" },
        { "original", "💿" }
    };

    public static readonly IEmote AllCategories = new Emoji("📋");
    public static readonly IEmote Players = new Emoji("👥");

    public static IEmote Collection(TrackCollection? collection) =>
        new Emoji(collection != null && Collections.TryGetValue(collection.Slug, out var emoji) ? emoji : "🗂️");
    public static readonly IEmote Unlocked = new Emoji("✅");
    public static readonly IEmote Locked = new Emoji("🔒");

    public static IEmote? GameMode(GameMode gameMode) =>
        GameModes.TryGetValue(gameMode.Slug, out var emoji) ? new Emoji(emoji) : null;

    public static IEmote? Category(int categoryId) =>
        Categories.TryGetValue(categoryId, out var emoji) ? new Emoji(emoji) : null;

    public static IEmote Ranking(RankingType rankingType) => new Emoji(rankingType switch
    {
        RankingType.Points => "⭐",
        RankingType.AverageFinish => "📈",
        RankingType.AverageRank => "🎖️",
        RankingType.TotalTime => "⏱️",
        RankingType.SrPr => "🎯",
        RankingType.MedalTable => "🏅",
        RankingType.Percentile => "📊",
        _ => "🏆"
    });
}
