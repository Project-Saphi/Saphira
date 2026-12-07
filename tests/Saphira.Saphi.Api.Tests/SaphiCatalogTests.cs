using Moq;
using Saphira.Saphi.Core.Entity.Reference;
using Saphira.Saphi.Core.Entity.Track;

namespace Saphira.Saphi.Api.Tests;

public class SaphiCatalogTests
{
    private static readonly GameMode TimeTrial = new() { Id = 1, Slug = "time_trial", Name = "Time Trial", IsRanked = true, TrackTypeIds = [1] };
    private static readonly GameMode Adventure = new() { Id = 7, Slug = "adventure_mode", Name = "Adventure", IsRanked = false, TrackTypeIds = [1, 2] };
    private static readonly GameMode Crystal = new() { Id = 6, Slug = "crystal_challenge", Name = "Crystal Challenge", IsRanked = true, TrackTypeIds = [2] };
    private static readonly GameMode Relic = new() { Id = 3, Slug = "relic_race", Name = "Relic Race", IsRanked = true, TrackTypeIds = [1] };

    private Mock<ISaphiApiClient> _client = null!;
    private SaphiCatalog _catalog = null!;

    [SetUp]
    public void SetUp()
    {
        _client = new Mock<ISaphiApiClient>();
        _client.Setup(c => c.GetGameModesAsync(It.IsAny<bool>())).ReturnsAsync(ApiResults.Ok(Relic, TimeTrial, Adventure, Crystal));
        _catalog = new SaphiCatalog(_client.Object);
    }

    [Test]
    public async Task OnlyRankedModesAreRanked()
    {
        var modes = await _catalog.GetRankedGameModesAsync();

        Assert.That(modes.Select(m => m.Id), Is.EqualTo(new[] { 3, 1, 6 }));
    }

    [Test]
    public async Task NoModeMeansTheTimeTrial()
    {
        Assert.That((await _catalog.GetGameModeAsync(null)).Name, Is.EqualTo("Time Trial"));
    }

    [Test]
    public async Task AnUnknownModeStillGivesAMode()
    {
        _client.Setup(c => c.GetGameModesAsync(It.IsAny<bool>())).ReturnsAsync(ApiResults.Failed<GameMode>());

        var mode = await _catalog.GetGameModeAsync(null);
        var other = await _catalog.GetGameModeAsync(9);

        Assert.Multiple(() =>
        {
            Assert.That(mode.Name, Is.EqualTo("Time Trial"));
            Assert.That(mode.CategoryIds, Is.EqualTo(new[] { 1, 2 }));
            Assert.That(other.Name, Is.EqualTo("Mode 9"));
        });
    }

    [Test]
    public async Task ARaceTrackDefaultsToTheTimeTrial()
    {
        var mode = await _catalog.GetGameModeForTrackAsync(new Track { TypeId = 1 }, null);

        Assert.That(mode.Id, Is.EqualTo(GameMode.TimeTrialId));
    }

    [Test]
    public async Task ABattleArenaDefaultsToAModeItIsPlayedIn()
    {
        var mode = await _catalog.GetGameModeForTrackAsync(new Track { TypeId = 2 }, null);

        Assert.That(mode.Id, Is.EqualTo(Crystal.Id));
    }

    [Test]
    public async Task ARequestedModeWinsOverTheTrackDefault()
    {
        var mode = await _catalog.GetGameModeForTrackAsync(new Track { TypeId = 1 }, Relic.Id);

        Assert.That(mode.Id, Is.EqualTo(Relic.Id));
    }

    [Test]
    public async Task NoCollectionMeansTheSaphiCollection()
    {
        _client.Setup(c => c.GetTrackCollectionsAsync(It.IsAny<bool>())).ReturnsAsync(ApiResults.Ok(
            new TrackCollection { Id = 2, Slug = "community", Name = "Community" },
            new TrackCollection { Id = 1, Slug = TrackCollection.DefaultSlug, Name = "Saphi" }));

        Assert.Multiple(async () =>
        {
            Assert.That((await _catalog.GetCollectionAsync(null))!.Id, Is.EqualTo(1));
            Assert.That((await _catalog.GetCollectionAsync(2))!.Id, Is.EqualTo(2));
            Assert.That(await _catalog.GetCollectionAsync(99), Is.Null);
            Assert.That(await _catalog.GetCollectionNameAsync(2), Is.EqualTo("Community Tracks"));
        });
    }

    [Test]
    public async Task TheCollectionNameHasAFallback()
    {
        _client.Setup(c => c.GetTrackCollectionsAsync(It.IsAny<bool>())).ReturnsAsync(ApiResults.Failed<TrackCollection>());

        Assert.That(await _catalog.GetCollectionNameAsync(null), Is.EqualTo("Saphi Tracks"));
    }

    [Test]
    public async Task CategoriesFallBackToCourseAndLap()
    {
        _client.Setup(c => c.GetReferenceDataAsync(It.IsAny<bool>())).ReturnsAsync(ApiResults.Failed<ReferenceData>());

        Assert.That(await _catalog.GetCategoryNamesAsync(), Is.EqualTo(new Dictionary<int, string> { [1] = "Course", [2] = "Lap" }));
    }

    [Test]
    public async Task AModesCategoriesKeepItsOrderAndNameUnknownOnes()
    {
        _client.Setup(c => c.GetReferenceDataAsync(It.IsAny<bool>())).ReturnsAsync(ApiResults.Ok(new ReferenceData
        {
            Categories = [new Category { Id = 1, Name = "Course" }, new Category { Id = 2, Name = "Lap" }]
        }));

        var categories = await _catalog.GetCategoriesForModeAsync(new GameMode { CategoryIds = [2, 1, 5] });

        Assert.That(categories.Select(c => c.Name), Is.EqualTo(new[] { "Lap", "Course", "Category 5" }));
    }

    [Test]
    public async Task StandardsGoFromHardestToEasiest()
    {
        _client.Setup(c => c.GetReferenceDataAsync(It.IsAny<bool>())).ReturnsAsync(ApiResults.Ok(new ReferenceData
        {
            Standards = [new Standard { Id = 5, DisplayOrder = 5 }, new Standard { Id = 1, DisplayOrder = 1 }, new Standard { Id = 3, DisplayOrder = 3 }]
        }));

        var standards = await _catalog.GetStandardsAsync();

        Assert.That(standards.Select(s => s.Id), Is.EqualTo(new[] { 1, 3, 5 }));
    }

    [Test]
    public async Task TheLeaderboardTrackIsLookedUpInTheTracksCollectionAndMode()
    {
        _client.Setup(c => c.GetLeaderboardTracksAsync(4, 1, It.IsAny<bool>())).ReturnsAsync(ApiResults.Ok(
            new LeaderboardTrack { TrackId = 10 },
            new LeaderboardTrack { TrackId = 11 }));

        var track = await _catalog.GetLeaderboardTrackAsync(new Track { Id = 11, CollectionId = 4 }, TimeTrial);

        Assert.That(track!.TrackId, Is.EqualTo(11));
    }

    [Test]
    public async Task UnlockablesAreFoundByIdAndMissingWhenTheApiFails()
    {
        _client.Setup(c => c.GetUnlockablesAsync(It.IsAny<bool>())).ReturnsAsync(ApiResults.Ok(
            new Unlockable { Id = 21, Name = "Champion Paintjob", Description = "Reach Champion on every track" },
            new Unlockable { Id = 22, Name = "Saphi Blue" }));

        var unlockables = await _catalog.GetUnlockablesAsync();

        _client.Setup(c => c.GetUnlockablesAsync(It.IsAny<bool>())).ReturnsAsync(ApiResults.Failed<Unlockable>());

        Assert.Multiple(async () =>
        {
            Assert.That(unlockables.Keys, Is.EquivalentTo(new[] { 21, 22 }));
            Assert.That(unlockables[21].Description, Is.EqualTo("Reach Champion on every track"));
            Assert.That(await _catalog.GetUnlockablesAsync(), Is.Empty);
        });
    }

    [Test]
    public async Task CharactersComeFromTheirOwnEndpoint()
    {
        _client.Setup(c => c.GetCharactersAsync(It.IsAny<bool>())).ReturnsAsync(ApiResults.Ok(new Character { Id = 16, Name = "Nitros Oxide", DefaultPaintjobId = 25 }));

        var characters = await _catalog.GetCharactersAsync();

        _client.Setup(c => c.GetCharactersAsync(It.IsAny<bool>())).ReturnsAsync(ApiResults.Failed<Character>());

        Assert.Multiple(async () =>
        {
            Assert.That(characters.Single().DefaultPaintjobId, Is.EqualTo(25));
            Assert.That(await _catalog.GetCharactersAsync(), Is.Empty);
        });
    }

    [Test]
    public async Task KartTypesComeFromTheReferenceData()
    {
        _client.Setup(c => c.GetReferenceDataAsync(It.IsAny<bool>())).ReturnsAsync(ApiResults.Ok(new ReferenceData
        {
            KartTypes = [new KartType { Id = 1, Name = "Kart", HasWheels = true }, new KartType { Id = 2, Name = "Hovercraft" }]
        }));

        Assert.That((await _catalog.GetKartTypesAsync()).Select(k => k.Name), Is.EqualTo(new[] { "Kart", "Hovercraft" }));
    }
}
