using Saphira.Saphi.Api.Response;
using Saphira.Saphi.Core.Entity;
using Saphira.Saphi.Core.Entity.Cosmetic;
using Saphira.Saphi.Core.Entity.Event;
using Saphira.Saphi.Core.Entity.Leaderboard;
using Saphira.Saphi.Core.Entity.Ranking;
using Saphira.Saphi.Core.Entity.Reference;
using Saphira.Saphi.Core.Entity.Track;
using Saphira.Saphi.Core.Entity.User;
using Saphira.Saphi.Core.Entity.Wiki;

namespace Saphira.Saphi.Api;

/// <summary>
/// Endpoints that rank (leaderboards, PBs, records, rankings, player stats) are always of one collection and one game mode.
/// Leaving <c>collectionId</c> or <c>gameModeId</c> null lets the API apply its defaults: the Saphi collection and the time trial.
/// </summary>
public interface ISaphiApiClient
{
    /// <summary>Turns a site-relative path from a response, such as a thumbnail URL, into an absolute URL on the Saphi site.</summary>
    string? ToAbsoluteUrl(string? path);

    // Reference data

    Task<SaphiApiResult<SaphiApiResponse<ReferenceData>>> GetReferenceDataAsync(bool forceRefresh = false);

    Task<SaphiApiResult<SaphiApiResponse<GameMode>>> GetGameModesAsync(bool forceRefresh = false);

    Task<SaphiApiResult<SaphiApiResponse<TrackCollection>>> GetTrackCollectionsAsync(bool forceRefresh = false);

    Task<SaphiApiResult<SaphiApiResponse<TrackType>>> GetTrackTypesAsync(bool forceRefresh = false);

    Task<SaphiApiResult<SaphiApiResponse<Country>>> GetCountriesAsync(bool forceRefresh = false);

    Task<SaphiApiResult<SaphiApiResponse<MetricDefinition>>> GetMetricDefinitionsAsync(bool forceRefresh = false);

    // Tracks

    /// <summary>Every track of every collection, without the relation arrays.</summary>
    Task<SaphiApiResult<SaphiApiResponse<Track>>> GetTracksAsync(bool forceRefresh = false);

    /// <summary>One track including its standards and timeline events.</summary>
    Task<SaphiApiResult<SaphiApiResponse<Track>>> GetTrackAsync(int trackId, bool forceRefresh = false);

    Task<SaphiApiResult<SaphiApiResponse<LeaderboardTrack>>> GetLeaderboardTracksAsync(
        int? collectionId = null,
        int? gameModeId = null,
        bool forceRefresh = false);

    // Leaderboards

    Task<SaphiApiResult<SaphiApiResponse<TrackLeaderboardEntry>>> GetTrackLeaderboardAsync(
        int trackId,
        int? gameModeId = null,
        int? categoryId = null,
        int? page = null,
        int? perPage = null,
        bool forceRefresh = false);

    Task<SaphiApiResult<SaphiApiResponse<PlayerPB>>> GetPlayerPBsAsync(
        int userId,
        int? collectionId = null,
        int? gameModeId = null,
        int? categoryId = null,
        int? trackId = null,
        int? page = null,
        int? perPage = null,
        bool forceRefresh = false);

    Task<SaphiApiResult<SaphiApiResponse<MatchupResult>>> GetMatchupAsync(
        int player1Id,
        int player2Id,
        int? collectionId = null,
        int? gameModeId = null,
        string? categories = null,
        bool forceRefresh = false);

    /// <summary>
    /// <paramref name="timeFilter"/> is hours as a number, or <c>24h</c>, <c>7d</c>, <c>30d</c>. Leaving <paramref name="gameModeId"/> null spans every mode.
    /// </summary>
    Task<SaphiApiResult<SaphiApiResponse<Submission>>> GetSubmissionsAsync(
        string? timeFilter = null,
        int? userId = null,
        int? trackId = null,
        int? collectionId = null,
        int? gameModeId = null,
        int? page = null,
        int? perPage = null,
        bool forceRefresh = false);

    // Site records

    Task<SaphiApiResult<SaphiApiResponse<SiteRecord>>> GetSiteRecordsAsync(
        int? collectionId = null,
        int? gameModeId = null,
        int? categoryId = null,
        int? engineId = null,
        int? countryId = null,
        bool forceRefresh = false);

    Task<SaphiApiResult<SaphiApiResponse<SiteRecordHistoryEntry, SiteRecordHistoryMeta>>> GetSiteRecordHistoryAsync(
        int trackId,
        int? gameModeId = null,
        int? categoryId = null,
        bool forceRefresh = false);

    // Events

    Task<SaphiApiResult<SaphiApiResponse<TimelineEvent>>> GetEventsAsync(
        int? trackId = null,
        string? name = null,
        int? page = null,
        int? perPage = null,
        bool forceRefresh = false);

    // Players

    /// <summary>
    /// Searches players through v2, the only version that matches partial usernames and filters by Discord ID.
    /// </summary>
    Task<SaphiApiResult<SaphiApiResponse<Player>>> SearchPlayersAsync(
        int? id = null,
        string? username = null,
        ulong? discordId = null,
        int? perPage = null,
        bool forceRefresh = false);

    Task<SaphiApiResult<SaphiApiResponse<UserProfile, ScopedMeta>>> GetPlayerProfileAsync(
        int userId,
        int? collectionId = null,
        int? gameModeId = null,
        bool forceRefresh = false);

    Task<SaphiApiResult<SaphiApiResponse<PlayerTrackStandards, PlayerStandardsMeta>>> GetPlayerStandardsAsync(
        int userId,
        int? collectionId = null,
        int? gameModeId = null,
        bool forceRefresh = false);

    /// <summary>One row per track, game mode and metric. Leaving <paramref name="gameModeId"/> null returns every mode, unranked ones included.</summary>
    Task<SaphiApiResult<SaphiApiResponse<PlayerMetric>>> GetPlayerMetricsAsync(
        int userId,
        int? trackId = null,
        int? gameModeId = null,
        bool forceRefresh = false);

    Task<SaphiApiResult<SaphiApiResponse<PlayerUnlockable>>> GetPlayerUnlockablesAsync(
        int userId,
        bool showLocked = false,
        bool forceRefresh = false);

    /// <summary>Every unlockable that isn't hidden, with its unlock condition.</summary>
    Task<SaphiApiResult<SaphiApiResponse<Unlockable>>> GetUnlockablesAsync(bool forceRefresh = false);

    Task<SaphiApiResult<SaphiApiResponse<Character>>> GetCharactersAsync(bool forceRefresh = false);

    // Cosmetics: only the enabled ones, without their downloads

    Task<SaphiApiResult<SaphiApiResponse<Paintjob>>> GetPaintjobsAsync(bool forceRefresh = false);

    Task<SaphiApiResult<SaphiApiResponse<Skin>>> GetSkinsAsync(bool forceRefresh = false);

    Task<SaphiApiResult<SaphiApiResponse<Wheels>>> GetWheelsAsync(bool forceRefresh = false);

    // Wiki

    /// <summary>
    /// Searches the wiki and the installation guide for keywords or a whole question of at most 200 characters, best
    /// match first. Finding nothing is a success without data.
    /// </summary>
    Task<SaphiApiResult<SaphiApiResponse<WikiSearchResult>>> SearchWikiAsync(string query, int? page = null, int? perPage = null, bool forceRefresh = false);

    // Rankings

    /// <summary>
    /// The API selects a category by its name (<c>course</c>, <c>lap</c>), not its id. Setting one only re-sorts the ranking:
    /// the headline values stay overall, and the category's own values are in the entry's <c>*ByCategory</c> maps.
    /// </summary>
    Task<SaphiApiResult<SaphiApiResponse<RankingEntry, RankingMeta>>> GetRankingsAsync(
        RankingType rankingType,
        bool countries = false,
        int? collectionId = null,
        int? gameModeId = null,
        string? categoryName = null,
        int? countryId = null,
        int? engineId = null,
        int? page = null,
        int? perPage = null,
        bool forceRefresh = false);
}
