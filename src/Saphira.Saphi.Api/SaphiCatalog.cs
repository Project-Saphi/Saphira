using Saphira.Saphi.Core.Entity.Reference;
using Saphira.Saphi.Core.Entity.Track;

namespace Saphira.Saphi.Api;

/// <summary>
/// Resolves the ids carried by API rows (game modes, collections, track types, categories, standards) into the
/// reference data behind them, and works out the defaults the API applies when a filter is left off.
/// Everything is read from the API rather than hard-coded, since collections and modes are configuration on the site.
/// </summary>
public class SaphiCatalog(ISaphiApiClient client)
{
    public async Task<ReferenceData> GetReferenceDataAsync()
    {
        var result = await client.GetReferenceDataAsync();
        return result.Response?.Data.FirstOrDefault() ?? new ReferenceData();
    }

    public async Task<List<GameMode>> GetGameModesAsync()
    {
        var result = await client.GetGameModesAsync();
        return result.Response?.Data ?? [];
    }

    public async Task<List<GameMode>> GetRankedGameModesAsync() =>
        [.. (await GetGameModesAsync()).Where(m => m.IsRanked)];

    public async Task<List<TrackCollection>> GetCollectionsAsync()
    {
        var result = await client.GetTrackCollectionsAsync();
        return result.Response?.Data ?? [];
    }

    public async Task<List<TrackType>> GetTrackTypesAsync()
    {
        var result = await client.GetTrackTypesAsync();
        return result.Response?.Data ?? [];
    }

    /// <summary>
    /// The game mode with the given id, or the time trial when none is given, which is what the API defaults to.
    /// Falls back to a bare time trial if the reference data is unavailable, so formatting never fails.
    /// </summary>
    public async Task<GameMode> GetGameModeAsync(int? gameModeId)
    {
        var id = gameModeId ?? GameMode.TimeTrialId;
        var modes = await GetGameModesAsync();

        return modes.FirstOrDefault(m => m.Id == id)
            ?? new GameMode { Id = id, Name = id == GameMode.TimeTrialId ? "Time Trial" : $"Mode {id}", IsRanked = true, CategoryIds = [1, 2] };
    }

    /// <summary>
    /// The requested mode if given; otherwise the first ranked mode the track can be played in, preferring the time trial.
    /// A battle arena therefore defaults to the crystal challenge instead of a time trial board that does not exist.
    /// </summary>
    public async Task<GameMode> GetGameModeForTrackAsync(Track track, int? gameModeId)
    {
        if (gameModeId.HasValue)
        {
            return await GetGameModeAsync(gameModeId);
        }

        var playable = (await GetRankedGameModesAsync())
            .Where(m => m.IsPlayableOn(track.TypeId))
            .OrderBy(m => m.Id == GameMode.TimeTrialId ? 0 : 1)
            .ThenBy(m => m.Id)
            .FirstOrDefault();

        return playable ?? await GetGameModeAsync(null);
    }

    /// <summary>
    /// The collection with the given id, or the Saphi collection when none is given, which is what the API defaults to.
    /// </summary>
    public async Task<TrackCollection?> GetCollectionAsync(int? collectionId)
    {
        var collections = await GetCollectionsAsync();

        return collectionId.HasValue
            ? collections.FirstOrDefault(c => c.Id == collectionId.Value)
            : collections.FirstOrDefault(c => c.Slug == TrackCollection.DefaultSlug) ?? collections.FirstOrDefault();
    }

    /// <summary>The collection as named to players, e.g. "Saphi Tracks".</summary>
    public async Task<string> GetCollectionNameAsync(int? collectionId) =>
        (await GetCollectionAsync(collectionId))?.DisplayName ?? TrackCollection.ToDisplayName("Saphi");

    public async Task<Dictionary<int, string>> GetCategoryNamesAsync()
    {
        var categories = (await GetReferenceDataAsync()).Categories;

        return categories.Count > 0
            ? categories.ToDictionary(c => c.Id, c => c.Name)
            : new Dictionary<int, string> { { 1, "Course" }, { 2, "Lap" } };
    }

    /// <summary>The categories a mode's times are recorded under, with their names, in the mode's own order.</summary>
    public async Task<List<Category>> GetCategoriesForModeAsync(GameMode gameMode)
    {
        var names = await GetCategoryNamesAsync();

        return [.. gameMode.CategoryIds.Select(id => new Category { Id = id, Name = names.GetValueOrDefault(id, $"Category {id}") })];
    }

    public async Task<List<Character>> GetCharactersAsync()
    {
        var result = await client.GetCharactersAsync();
        return result.Response?.Data ?? [];
    }

    public async Task<List<KartType>> GetKartTypesAsync() =>
        (await GetReferenceDataAsync()).KartTypes;

    /// <summary>The unlockables that aren't hidden, by id; empty when the API can't be reached.</summary>
    public async Task<Dictionary<int, Unlockable>> GetUnlockablesAsync()
    {
        var result = await client.GetUnlockablesAsync();
        return (result.Response?.Data ?? []).ToDictionary(u => u.Id);
    }

    /// <summary>Standard tiers ordered from the hardest to the easiest.</summary>
    public async Task<List<Standard>> GetStandardsAsync() =>
        [.. (await GetReferenceDataAsync()).Standards.OrderBy(s => s.DisplayOrder)];

    /// <summary>Thumbnail and player count of a track, which only the leaderboard overview carries.</summary>
    public async Task<LeaderboardTrack?> GetLeaderboardTrackAsync(Track track, GameMode gameMode)
    {
        var result = await client.GetLeaderboardTracksAsync(track.CollectionId, gameMode.Id);
        return result.Response?.Data.FirstOrDefault(t => t.TrackId == track.Id);
    }
}
