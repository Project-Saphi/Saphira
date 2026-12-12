using Saphira.Saphi.Core.Entity.Ranking;
using System.Web;

namespace Saphira.Saphi.Api.Tests;

/// <summary>
/// Every endpoint asks for the right path with the right query parameters. A renamed or misspelled parameter is
/// silently ignored by the API, so these are the only place it shows.
/// </summary>
public class SaphiApiEndpointTests
{
    public record EndpointCase(string Name, Func<SaphiApiClient, Task> Call, string Path, string Query)
    {
        public override string ToString() => Name;
    }

    private static IEnumerable<EndpointCase> Cases()
    {
        yield return new("reference data", c => c.GetReferenceDataAsync(), "/api/v3/reference-data", "");
        yield return new("game modes", c => c.GetGameModesAsync(), "/api/v3/game-modes", "");
        yield return new("track collections", c => c.GetTrackCollectionsAsync(), "/api/v3/track-collections", "");
        yield return new("track types", c => c.GetTrackTypesAsync(), "/api/v3/track-types", "");
        yield return new("metric definitions", c => c.GetMetricDefinitionsAsync(), "/api/v3/metrics", "");
        yield return new("countries", c => c.GetCountriesAsync(), "/api/v2/countries", "page=1&per_page=500");
        yield return new("tracks", c => c.GetTracksAsync(), "/api/v3/tracks",
            "include_standards=false&include_downloads=false&include_events=false&page=1&per_page=500");
        yield return new("track", c => c.GetTrackAsync(7), "/api/v3/tracks/7",
            "include_standards=true&include_downloads=false&include_events=true");
        yield return new("leaderboard tracks", c => c.GetLeaderboardTracksAsync(collectionId: 2, gameModeId: 3), "/api/v3/leaderboards",
            "collection_id=2&game_mode_id=3&per_page=500");
        yield return new("track leaderboard", c => c.GetTrackLeaderboardAsync(7, gameModeId: 1, categoryId: 2, page: 3, perPage: 4), "/api/v3/leaderboards/7",
            "game_mode_id=1&category_id=2&page=3&per_page=4");
        yield return new("player pbs", c => c.GetPlayerPBsAsync(9, collectionId: 1, gameModeId: 2, categoryId: 3, trackId: 4, page: 5, perPage: 6), "/api/v3/pbs",
            "user_id=9&collection_id=1&game_mode_id=2&category_id=3&track_id=4&page=5&per_page=6");
        yield return new("matchup", c => c.GetMatchupAsync(1, 2, collectionId: 3, gameModeId: 4, categories: "course,lap"), "/api/v3/matchups",
            "player1_id=1&player2_id=2&collection_id=3&game_mode_id=4&categories=course%2clap");
        yield return new("submissions", c => c.GetSubmissionsAsync("2m", userId: 1, trackId: 2, collectionId: 3, gameModeId: 4, page: 5, perPage: 6), "/api/v3/submissions",
            "time_filter=2m&user_id=1&track_id=2&collection_id=3&game_mode_id=4&page=5&per_page=6");
        yield return new("site records", c => c.GetSiteRecordsAsync(collectionId: 1, gameModeId: 2, categoryId: 3, engineId: 4, countryId: 5), "/api/v3/site-records",
            "collection_id=1&game_mode_id=2&category_id=3&engine_id=4&country_id=5");
        yield return new("site record history", c => c.GetSiteRecordHistoryAsync(7, gameModeId: 1, categoryId: 2), "/api/v3/tracks/7/site-records",
            "game_mode_id=1&category_id=2");
        yield return new("events", c => c.GetEventsAsync(trackId: 1, name: "Cup", page: 2, perPage: 3), "/api/v3/events",
            "track_id=1&name=Cup&page=2&per_page=3");
        yield return new("player search", c => c.SearchPlayersAsync(id: 1, username: "Garma", discordId: 123456789012345678, perPage: 5), "/api/v2/players",
            "id=1&username=Garma&discord_id=123456789012345678&per_page=5");
        yield return new("player profile", c => c.GetPlayerProfileAsync(9, collectionId: 1, gameModeId: 2), "/api/v3/players/9",
            "collection_id=1&game_mode_id=2");
        yield return new("player standards", c => c.GetPlayerStandardsAsync(9, collectionId: 1, gameModeId: 2), "/api/v3/players/9/standards",
            "collection_id=1&game_mode_id=2");
        yield return new("player metrics", c => c.GetPlayerMetricsAsync(9, trackId: 1, gameModeId: 2), "/api/v3/players/9/metrics",
            "track_id=1&game_mode_id=2");
        yield return new("player unlockables", c => c.GetPlayerUnlockablesAsync(9, showLocked: true), "/api/v2/profiles/9/unlockables",
            "show_locked=true");
        yield return new("characters", c => c.GetCharactersAsync(), "/api/v3/characters", "page=1&per_page=500");
        yield return new("unlockables", c => c.GetUnlockablesAsync(), "/api/v2/unlockables", "page=1&per_page=500");
        yield return new("paintjobs", c => c.GetPaintjobsAsync(), "/api/v3/paintjobs", "include_downloads=false&page=1&per_page=500");
        yield return new("skins", c => c.GetSkinsAsync(), "/api/v3/skins", "include_downloads=false&page=1&per_page=500");
        yield return new("wheels", c => c.GetWheelsAsync(), "/api/v3/wheels", "include_downloads=false&page=1&per_page=500");
        yield return new("wiki search", c => c.SearchWikiAsync("60 fps & lag?", page: 2, perPage: 3), "/api/v3/wiki/search",
            "q=60+fps+%26+lag%3f&page=2&per_page=3");
        yield return new("rankings", c => c.GetRankingsAsync(RankingType.Points, collectionId: 1, gameModeId: 2, categoryName: "Lap", countryId: 3, engineId: 4, page: 5, perPage: 6),
            "/api/v3/rankings/points", "type=player&collection_id=1&game_mode_id=2&category=lap&country_id=3&engine_id=4&page=5&per_page=6");
    }

    [TestCaseSource(nameof(Cases))]
    public async Task AsksForThePathWithItsParameters(EndpointCase endpoint)
    {
        var api = new FakeSaphiApi();

        await endpoint.Call(api.Client);

        var uri = api.Requests.Single().RequestUri!;

        Assert.Multiple(() =>
        {
            Assert.That(uri.AbsolutePath, Is.EqualTo(endpoint.Path));
            Assert.That(Parameters(uri.Query), Is.EquivalentTo(Parameters(endpoint.Query)));
        });
    }

    private static Dictionary<string, string?> Parameters(string query)
    {
        var parsed = HttpUtility.ParseQueryString(query);
        return parsed.AllKeys.ToDictionary(k => k!, k => parsed[k]);
    }
}
