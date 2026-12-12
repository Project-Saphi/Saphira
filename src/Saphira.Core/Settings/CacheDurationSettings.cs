using Microsoft.Extensions.Configuration;

namespace Saphira.Core.Settings;

/// <summary>How long the Saphi API's answers are cached, by kind of data.</summary>
public class CacheDurationSettings
{
    /// <summary>Game modes, collections, track types, characters, countries and metric definitions.</summary>
    [ConfigurationKeyName("reference_data")]
    public TimeSpan ReferenceData { get; set; } = TimeSpan.FromHours(6);

    [ConfigurationKeyName("track")]
    public TimeSpan Track { get; set; } = TimeSpan.FromHours(1);

    [ConfigurationKeyName("leaderboard")]
    public TimeSpan Leaderboard { get; set; } = TimeSpan.FromMinutes(5);

    [ConfigurationKeyName("matchup")]
    public TimeSpan Matchup { get; set; } = TimeSpan.FromMinutes(10);

    [ConfigurationKeyName("player_pb")]
    public TimeSpan PlayerPB { get; set; } = TimeSpan.FromMinutes(5);

    [ConfigurationKeyName("player_search")]
    public TimeSpan PlayerSearch { get; set; } = TimeSpan.FromMinutes(30);

    /// <summary>Which player a Discord account is linked to; short, so a fresh /verify link shows up soon.</summary>
    [ConfigurationKeyName("discord_link")]
    public TimeSpan DiscordLink { get; set; } = TimeSpan.FromMinutes(1);

    [ConfigurationKeyName("ranking")]
    public TimeSpan Ranking { get; set; } = TimeSpan.FromMinutes(15);

    [ConfigurationKeyName("submission")]
    public TimeSpan Submission { get; set; } = TimeSpan.FromMinutes(1);

    [ConfigurationKeyName("site_record")]
    public TimeSpan SiteRecord { get; set; } = TimeSpan.FromMinutes(5);

    [ConfigurationKeyName("event")]
    public TimeSpan Event { get; set; } = TimeSpan.FromMinutes(30);

    [ConfigurationKeyName("user_profile")]
    public TimeSpan UserProfile { get; set; } = TimeSpan.FromMinutes(10);

    [ConfigurationKeyName("player_standards")]
    public TimeSpan PlayerStandards { get; set; } = TimeSpan.FromMinutes(10);

    [ConfigurationKeyName("player_metrics")]
    public TimeSpan PlayerMetrics { get; set; } = TimeSpan.FromMinutes(10);

    [ConfigurationKeyName("player_unlockables")]
    public TimeSpan PlayerUnlockables { get; set; } = TimeSpan.FromMinutes(10);

    /// <summary>Paintjobs, skins and wheels.</summary>
    [ConfigurationKeyName("cosmetic")]
    public TimeSpan Cosmetic { get; set; } = TimeSpan.FromMinutes(30);

    /// <summary>The unlockables that exist, with their unlock conditions.</summary>
    [ConfigurationKeyName("unlockable")]
    public TimeSpan Unlockable { get; set; } = TimeSpan.FromHours(1);

    [ConfigurationKeyName("wiki_search")]
    public TimeSpan WikiSearch { get; set; } = TimeSpan.FromMinutes(10);
}
