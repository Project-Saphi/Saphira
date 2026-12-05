namespace Saphira.Saphi.Api;

public class DefaultCacheDuration
{
    public static readonly TimeSpan ReferenceData = TimeSpan.FromHours(6);
    public static readonly TimeSpan Track = TimeSpan.FromHours(1);
    public static readonly TimeSpan Leaderboard = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan Matchup = TimeSpan.FromMinutes(10);
    public static readonly TimeSpan PlayerPB = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan PlayerSearch = TimeSpan.FromMinutes(30);
    public static readonly TimeSpan DiscordLink = TimeSpan.FromMinutes(1);
    public static readonly TimeSpan Ranking = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan Submission = TimeSpan.FromMinutes(1);
    public static readonly TimeSpan SiteRecord = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan Event = TimeSpan.FromMinutes(30);
    public static readonly TimeSpan UserProfile = TimeSpan.FromMinutes(10);
    public static readonly TimeSpan PlayerStandards = TimeSpan.FromMinutes(10);
    public static readonly TimeSpan PlayerMetrics = TimeSpan.FromMinutes(10);
    public static readonly TimeSpan PlayerUnlockables = TimeSpan.FromMinutes(10);
}
