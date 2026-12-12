using Discord;
using Microsoft.Extensions.Caching.Memory;
using Saphira.Core;
using Saphira.Core.Extensions.Caching;
using Saphira.Core.Logging;
using Saphira.Core.Settings;
using Saphira.Saphi.Api.Json;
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
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Web;

namespace Saphira.Saphi.Api;

public class SaphiApiClient : ISaphiApiClient
{
    private const int MaxPerPage = 500;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
        Converters = { new PhpDictionaryConverterFactory() }
    };

    private readonly HttpClient _httpClient;
    private readonly IMemoryCache _cache;
    private readonly CacheInvalidationService _cacheInvalidationService;
    private readonly IMessageLogger _logger;
    private readonly CacheDurationSettings _cacheDurations;

    public SaphiApiClient(HttpClient httpClient, Configuration configuration, IMemoryCache cache, CacheInvalidationService cacheInvalidationService, IMessageLogger logger)
    {
        _httpClient = httpClient;
        _cache = cache;
        _cacheInvalidationService = cacheInvalidationService;
        _logger = logger;
        _cacheDurations = configuration.SaphiApi.CacheDurations;

        if (!string.IsNullOrWhiteSpace(configuration.SaphiApi.BaseUrl))
        {
            _httpClient.BaseAddress = new Uri(configuration.SaphiApi.BaseUrl);
        }

        if (!string.IsNullOrWhiteSpace(configuration.SaphiApi.ApiKey))
        {
            _httpClient.DefaultRequestHeaders.Add("Saphi-Api-Key", configuration.SaphiApi.ApiKey);
        }

        _httpClient.Timeout = configuration.SaphiApi.Timeout;
        _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    public string? ToAbsoluteUrl(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || _httpClient.BaseAddress == null)
        {
            return null;
        }

        return Uri.TryCreate(_httpClient.BaseAddress, path, out var uri) ? uri.ToString() : null;
    }

    public Task<SaphiApiResult<SaphiApiResponse<ReferenceData>>> GetReferenceDataAsync(bool forceRefresh = false) =>
        GetAsync<SaphiApiResponse<ReferenceData>>(SaphiApiEndpoint.ReferenceData, _cacheDurations.ReferenceData, forceRefresh);

    public Task<SaphiApiResult<SaphiApiResponse<GameMode>>> GetGameModesAsync(bool forceRefresh = false) =>
        GetAsync<SaphiApiResponse<GameMode>>(SaphiApiEndpoint.GameModes, _cacheDurations.ReferenceData, forceRefresh);

    public Task<SaphiApiResult<SaphiApiResponse<TrackCollection>>> GetTrackCollectionsAsync(bool forceRefresh = false) =>
        GetAsync<SaphiApiResponse<TrackCollection>>(SaphiApiEndpoint.TrackCollections, _cacheDurations.ReferenceData, forceRefresh);

    public Task<SaphiApiResult<SaphiApiResponse<TrackType>>> GetTrackTypesAsync(bool forceRefresh = false) =>
        GetAsync<SaphiApiResponse<TrackType>>(SaphiApiEndpoint.TrackTypes, _cacheDurations.ReferenceData, forceRefresh);

    public Task<SaphiApiResult<SaphiApiResponse<Country>>> GetCountriesAsync(bool forceRefresh = false) =>
        GetAllPagesAsync<Country>(SaphiApiEndpoint.Countries, _cacheDurations.ReferenceData, forceRefresh);

    public Task<SaphiApiResult<SaphiApiResponse<MetricDefinition>>> GetMetricDefinitionsAsync(bool forceRefresh = false) =>
        GetAsync<SaphiApiResponse<MetricDefinition>>(SaphiApiEndpoint.MetricDefinitions, _cacheDurations.ReferenceData, forceRefresh);

    public Task<SaphiApiResult<SaphiApiResponse<Track>>> GetTracksAsync(bool forceRefresh = false) =>
        GetAllPagesAsync<Track>(SaphiApiEndpoint.Tracks, _cacheDurations.Track, forceRefresh,
            ("include_standards", false),
            ("include_downloads", false),
            ("include_events", false));

    public Task<SaphiApiResult<SaphiApiResponse<Track>>> GetTrackAsync(int trackId, bool forceRefresh = false) =>
        GetAsync<SaphiApiResponse<Track>>(SaphiApiEndpoint.Track(trackId), _cacheDurations.Track, forceRefresh,
            ("include_standards", true),
            ("include_downloads", false),
            ("include_events", true));

    public Task<SaphiApiResult<SaphiApiResponse<LeaderboardTrack>>> GetLeaderboardTracksAsync(int? collectionId = null, int? gameModeId = null, bool forceRefresh = false) =>
        GetAsync<SaphiApiResponse<LeaderboardTrack>>(SaphiApiEndpoint.Leaderboards, _cacheDurations.Track, forceRefresh,
            ("collection_id", collectionId),
            ("game_mode_id", gameModeId),
            ("per_page", MaxPerPage));

    public Task<SaphiApiResult<SaphiApiResponse<TrackLeaderboardEntry>>> GetTrackLeaderboardAsync(
        int trackId,
        int? gameModeId = null,
        int? categoryId = null,
        int? page = null,
        int? perPage = null,
        bool forceRefresh = false) =>
        GetAsync<SaphiApiResponse<TrackLeaderboardEntry>>(SaphiApiEndpoint.TrackLeaderboard(trackId), _cacheDurations.Leaderboard, forceRefresh,
            ("game_mode_id", gameModeId),
            ("category_id", categoryId),
            ("page", page),
            ("per_page", perPage));

    public Task<SaphiApiResult<SaphiApiResponse<PlayerPB>>> GetPlayerPBsAsync(
        int userId,
        int? collectionId = null,
        int? gameModeId = null,
        int? categoryId = null,
        int? trackId = null,
        int? page = null,
        int? perPage = null,
        bool forceRefresh = false) =>
        GetAsync<SaphiApiResponse<PlayerPB>>(SaphiApiEndpoint.Pbs, _cacheDurations.PlayerPB, forceRefresh,
            ("user_id", userId),
            ("collection_id", collectionId),
            ("game_mode_id", gameModeId),
            ("category_id", categoryId),
            ("track_id", trackId),
            ("page", page),
            ("per_page", perPage));

    public Task<SaphiApiResult<SaphiApiResponse<MatchupResult>>> GetMatchupAsync(
        int player1Id,
        int player2Id,
        int? collectionId = null,
        int? gameModeId = null,
        string? categories = null,
        bool forceRefresh = false) =>
        GetAsync<SaphiApiResponse<MatchupResult>>(SaphiApiEndpoint.Matchups, _cacheDurations.Matchup, forceRefresh,
            ("player1_id", player1Id),
            ("player2_id", player2Id),
            ("collection_id", collectionId),
            ("game_mode_id", gameModeId),
            ("categories", categories));

    public Task<SaphiApiResult<SaphiApiResponse<Submission>>> GetSubmissionsAsync(
        string? timeFilter = null,
        int? userId = null,
        int? trackId = null,
        int? collectionId = null,
        int? gameModeId = null,
        int? page = null,
        int? perPage = null,
        bool forceRefresh = false) =>
        GetAsync<SaphiApiResponse<Submission>>(SaphiApiEndpoint.Submissions, _cacheDurations.Submission, forceRefresh,
            ("time_filter", timeFilter),
            ("user_id", userId),
            ("track_id", trackId),
            ("collection_id", collectionId),
            ("game_mode_id", gameModeId),
            ("page", page),
            ("per_page", perPage));

    public Task<SaphiApiResult<SaphiApiResponse<SiteRecord>>> GetSiteRecordsAsync(
        int? collectionId = null,
        int? gameModeId = null,
        int? categoryId = null,
        int? engineId = null,
        int? countryId = null,
        bool forceRefresh = false) =>
        GetAsync<SaphiApiResponse<SiteRecord>>(SaphiApiEndpoint.SiteRecords, _cacheDurations.SiteRecord, forceRefresh,
            ("collection_id", collectionId),
            ("game_mode_id", gameModeId),
            ("category_id", categoryId),
            ("engine_id", engineId),
            ("country_id", countryId));

    public Task<SaphiApiResult<SaphiApiResponse<SiteRecordHistoryEntry, SiteRecordHistoryMeta>>> GetSiteRecordHistoryAsync(
        int trackId,
        int? gameModeId = null,
        int? categoryId = null,
        bool forceRefresh = false) =>
        GetAsync<SaphiApiResponse<SiteRecordHistoryEntry, SiteRecordHistoryMeta>>(SaphiApiEndpoint.TrackSiteRecords(trackId), _cacheDurations.SiteRecord, forceRefresh,
            ("game_mode_id", gameModeId),
            ("category_id", categoryId));

    public Task<SaphiApiResult<SaphiApiResponse<TimelineEvent>>> GetEventsAsync(
        int? trackId = null,
        string? name = null,
        int? page = null,
        int? perPage = null,
        bool forceRefresh = false) =>
        GetAsync<SaphiApiResponse<TimelineEvent>>(SaphiApiEndpoint.Events, _cacheDurations.Event, forceRefresh,
            ("track_id", trackId),
            ("name", name),
            ("page", page),
            ("per_page", perPage));

    public Task<SaphiApiResult<SaphiApiResponse<Player>>> SearchPlayersAsync(
        int? id = null,
        string? username = null,
        ulong? discordId = null,
        int? perPage = null,
        bool forceRefresh = false) =>
        GetAsync<SaphiApiResponse<Player>>(
            SaphiApiEndpoint.PlayerSearch,
            discordId.HasValue ? _cacheDurations.DiscordLink : _cacheDurations.PlayerSearch,
            forceRefresh,
            ("id", id),
            ("username", username),
            ("discord_id", discordId),
            ("per_page", perPage));

    public Task<SaphiApiResult<SaphiApiResponse<UserProfile, ScopedMeta>>> GetPlayerProfileAsync(
        int userId,
        int? collectionId = null,
        int? gameModeId = null,
        bool forceRefresh = false) =>
        GetAsync<SaphiApiResponse<UserProfile, ScopedMeta>>(SaphiApiEndpoint.Player(userId), _cacheDurations.UserProfile, forceRefresh,
            ("collection_id", collectionId),
            ("game_mode_id", gameModeId));

    public Task<SaphiApiResult<SaphiApiResponse<PlayerTrackStandards, PlayerStandardsMeta>>> GetPlayerStandardsAsync(
        int userId,
        int? collectionId = null,
        int? gameModeId = null,
        bool forceRefresh = false) =>
        GetAsync<SaphiApiResponse<PlayerTrackStandards, PlayerStandardsMeta>>(SaphiApiEndpoint.PlayerStandards(userId), _cacheDurations.PlayerStandards, forceRefresh,
            ("collection_id", collectionId),
            ("game_mode_id", gameModeId));

    public Task<SaphiApiResult<SaphiApiResponse<PlayerMetric>>> GetPlayerMetricsAsync(int userId, int? trackId = null, int? gameModeId = null, bool forceRefresh = false) =>
        GetAsync<SaphiApiResponse<PlayerMetric>>(SaphiApiEndpoint.PlayerMetrics(userId), _cacheDurations.PlayerMetrics, forceRefresh,
            ("track_id", trackId),
            ("game_mode_id", gameModeId));

    public Task<SaphiApiResult<SaphiApiResponse<PlayerUnlockable>>> GetPlayerUnlockablesAsync(int userId, bool showLocked = false, bool forceRefresh = false) =>
        GetAsync<SaphiApiResponse<PlayerUnlockable>>(SaphiApiEndpoint.PlayerUnlockables(userId), _cacheDurations.PlayerUnlockables, forceRefresh,
            ("show_locked", showLocked));

    public Task<SaphiApiResult<SaphiApiResponse<Unlockable>>> GetUnlockablesAsync(bool forceRefresh = false) =>
        GetAllPagesAsync<Unlockable>(SaphiApiEndpoint.Unlockables, _cacheDurations.Unlockable, forceRefresh);

    public Task<SaphiApiResult<SaphiApiResponse<Character>>> GetCharactersAsync(bool forceRefresh = false) =>
        GetAllPagesAsync<Character>(SaphiApiEndpoint.Characters, _cacheDurations.ReferenceData, forceRefresh);

    public Task<SaphiApiResult<SaphiApiResponse<Paintjob>>> GetPaintjobsAsync(bool forceRefresh = false) =>
        GetAllPagesAsync<Paintjob>(SaphiApiEndpoint.Paintjobs, _cacheDurations.Cosmetic, forceRefresh, ("include_downloads", false));

    public Task<SaphiApiResult<SaphiApiResponse<Skin>>> GetSkinsAsync(bool forceRefresh = false) =>
        GetAllPagesAsync<Skin>(SaphiApiEndpoint.Skins, _cacheDurations.Cosmetic, forceRefresh, ("include_downloads", false));

    public Task<SaphiApiResult<SaphiApiResponse<Wheels>>> GetWheelsAsync(bool forceRefresh = false) =>
        GetAllPagesAsync<Wheels>(SaphiApiEndpoint.Wheels, _cacheDurations.Cosmetic, forceRefresh, ("include_downloads", false));

    public Task<SaphiApiResult<SaphiApiResponse<WikiSearchResult>>> SearchWikiAsync(string query, int? page = null, int? perPage = null, bool forceRefresh = false) =>
        GetAsync<SaphiApiResponse<WikiSearchResult>>(SaphiApiEndpoint.WikiSearch, _cacheDurations.WikiSearch, forceRefresh,
            ("q", query),
            ("page", page),
            ("per_page", perPage));

    public Task<SaphiApiResult<SaphiApiResponse<RankingEntry, RankingMeta>>> GetRankingsAsync(
        RankingType rankingType,
        bool countries = false,
        int? collectionId = null,
        int? gameModeId = null,
        string? categoryName = null,
        int? countryId = null,
        int? engineId = null,
        int? page = null,
        int? perPage = null,
        bool forceRefresh = false) =>
        GetAsync<SaphiApiResponse<RankingEntry, RankingMeta>>(SaphiApiEndpoint.Ranking(rankingType.ToPath()), _cacheDurations.Ranking, forceRefresh,
            ("type", countries ? "country" : "player"),
            ("collection_id", collectionId),
            ("game_mode_id", gameModeId),
            ("category", categoryName?.ToLowerInvariant()),
            ("country_id", countryId),
            ("engine_id", engineId),
            ("page", page),
            ("per_page", perPage));

    private Task<SaphiApiResult<T>> GetAsync<T>(string endpoint, TimeSpan cacheDuration, bool forceRefresh, params (string Key, object? Value)[] query) where T : class
    {
        var url = BuildUrl(endpoint, query);

        return forceRefresh
            ? FetchAsync<T>(url)
            : GetCachedAsync($"api:{url}", () => FetchAsync<T>(url), cacheDuration);
    }

    /// <summary>
    /// Walks every page of a paginated listing at the largest page size and returns them as one response.
    /// </summary>
    private Task<SaphiApiResult<SaphiApiResponse<T>>> GetAllPagesAsync<T>(string endpoint, TimeSpan cacheDuration, bool forceRefresh, params (string Key, object? Value)[] query)
    {
        async Task<SaphiApiResult<SaphiApiResponse<T>>> FetchAllAsync()
        {
            var items = new List<T>();
            var page = 1;
            SaphiApiResult<SaphiApiResponse<T>> result;

            do
            {
                var url = BuildUrl(endpoint, [.. query, ("page", page), ("per_page", MaxPerPage)]);
                result = await FetchAsync<SaphiApiResponse<T>>(url);

                if (!result.Success || result.Response == null)
                {
                    return result;
                }

                items.AddRange(result.Response.Data);
                page++;
            }
            while (page <= result.Response.Meta.TotalPages);

            var combined = new SaphiApiResponse<T> { Data = items };
            combined.Meta.CurrentPage = 1;
            combined.Meta.PerPage = items.Count;
            combined.Meta.Total = items.Count;
            combined.Meta.TotalPages = 1;

            return new SaphiApiResult<SaphiApiResponse<T>> { Success = true, Response = combined, StatusCode = HttpStatusCode.OK };
        }

        return forceRefresh
            ? FetchAllAsync()
            : GetCachedAsync($"api:all:{BuildUrl(endpoint, query)}", FetchAllAsync, cacheDuration);
    }

    private static string BuildUrl(string endpoint, (string Key, object? Value)[] queryParams)
    {
        var query = HttpUtility.ParseQueryString(string.Empty);

        foreach (var (key, value) in queryParams)
        {
            var formatted = value switch
            {
                null => null,
                string s when string.IsNullOrWhiteSpace(s) => null,
                bool b => b ? "true" : "false",
                IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
                _ => value.ToString()
            };

            if (formatted != null)
            {
                query[key] = formatted;
            }
        }

        return query.Count == 0 ? endpoint : $"{endpoint}?{query}";
    }

    private async Task<SaphiApiResult<T>> FetchAsync<T>(string url)
    {
        var stopWatch = Stopwatch.StartNew();

        try
        {
            _logger.Log(LogSeverity.Debug, "Saphira", $"Calling Saphi API endpoint {url} ...");

            var response = await _httpClient.GetAsync(url);
            var content = await response.Content.ReadAsStringAsync();

            _logger.Log(LogSeverity.Debug, "Saphira", $"Response {(int)response.StatusCode} received from Saphi API endpoint {url} in {stopWatch.ElapsedMilliseconds}ms");

            if (!response.IsSuccessStatusCode)
            {
                var error = TryParseError(content);
                var message = response.StatusCode == HttpStatusCode.TooManyRequests
                    ? $"The Saphi API is rate limiting Saphira. Try again in {response.Headers.RetryAfter?.Delta?.TotalSeconds ?? 60} seconds."
                    : error?.Error ?? $"Saphi API returned HTTP status code {(int)response.StatusCode}.";

                _logger.Log(LogSeverity.Warning, "Saphira", $"Saphi API call {url} failed with {(int)response.StatusCode} {error?.Code}: {error?.Error ?? content}");

                return new SaphiApiResult<T>
                {
                    Success = false,
                    ErrorMessage = message,
                    ErrorCode = error?.Code,
                    StatusCode = response.StatusCode
                };
            }

            return new SaphiApiResult<T>
            {
                Success = true,
                Response = JsonSerializer.Deserialize<T>(content, JsonOptions),
                StatusCode = response.StatusCode
            };
        }
        catch (JsonException ex)
        {
            _logger.Log(LogSeverity.Error, "Saphira", $"Failed to parse response of {url}: {ex.Message}");
            return new SaphiApiResult<T> { Success = false, ErrorMessage = "The Saphi API returned data Saphira could not read." };
        }
        catch (TaskCanceledException)
        {
            return new SaphiApiResult<T> { Success = false, ErrorMessage = "The Saphi API did not respond in time." };
        }
        catch (Exception ex)
        {
            _logger.Log(LogSeverity.Error, "Saphira", $"Request to {url} failed: {ex}");
            return new SaphiApiResult<T> { Success = false, ErrorMessage = "The Saphi API could not be reached." };
        }
    }

    private static ApiError? TryParseError(string content)
    {
        try
        {
            return JsonSerializer.Deserialize<ApiError>(content, JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private async Task<SaphiApiResult<T>> GetCachedAsync<T>(
        string cacheKey,
        Func<Task<SaphiApiResult<T>>> fetchFunc,
        TimeSpan cacheDuration)
    {
        return await _cache.GetOrCreateAsync(cacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = cacheDuration;
            entry.AddExpirationToken(_cacheInvalidationService.GetInvalidationToken());

            var result = await fetchFunc();

            // it is possible that the request fails and the result is not successfull,
            // so we set the cache duration to 0 to avoid cache poisoning
            if (!result.Success)
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMicroseconds(1);
            }

            return result;
        }) ?? new SaphiApiResult<T>
        {
            Success = false,
            ErrorMessage = "Cache returned null"
        };
    }

    private class ApiError
    {
        [JsonPropertyName("error")]
        public string? Error { get; set; }

        [JsonPropertyName("code")]
        public string? Code { get; set; }
    }
}
