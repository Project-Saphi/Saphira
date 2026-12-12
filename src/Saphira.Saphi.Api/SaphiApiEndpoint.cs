namespace Saphira.Saphi.Api;

/// <summary>
/// v3 is preferred wherever an endpoint exists there. The v2 endpoints below have no v3 counterpart yet.
/// </summary>
public static class SaphiApiEndpoint
{
    // v3
    public const string ReferenceData = "api/v3/reference-data";
    public const string GameModes = "api/v3/game-modes";
    public const string TrackCollections = "api/v3/track-collections";
    public const string TrackTypes = "api/v3/track-types";
    public const string Tracks = "api/v3/tracks";
    public const string Leaderboards = "api/v3/leaderboards";
    public const string Pbs = "api/v3/pbs";
    public const string Matchups = "api/v3/matchups";
    public const string Submissions = "api/v3/submissions";
    public const string Players = "api/v3/players";
    public const string SiteRecords = "api/v3/site-records";
    public const string Events = "api/v3/events";
    public const string Rankings = "api/v3/rankings";
    public const string MetricDefinitions = "api/v3/metrics";
    public const string Characters = "api/v3/characters";
    public const string Paintjobs = "api/v3/paintjobs";
    public const string Skins = "api/v3/skins";
    public const string Wheels = "api/v3/wheels";
    public const string WikiSearch = "api/v3/wiki/search";

    public static string Track(int trackId) => $"{Tracks}/{trackId}";
    public static string TrackLeaderboard(int trackId) => $"{Leaderboards}/{trackId}";
    public static string TrackSiteRecords(int trackId) => $"{Tracks}/{trackId}/site-records";
    public static string Player(int userId) => $"{Players}/{userId}";
    public static string PlayerStandards(int userId) => $"{Players}/{userId}/standards";
    public static string PlayerMetrics(int userId) => $"{Players}/{userId}/metrics";
    public static string Ranking(string rankingPath) => $"{Rankings}/{rankingPath}";

    public const string PlayerSearch = "api/v2/players";
    public const string Countries = "api/v2/countries";
    public const string Unlockables = "api/v2/unlockables";

    public static string PlayerUnlockables(int userId) => $"api/v2/profiles/{userId}/unlockables";
}
