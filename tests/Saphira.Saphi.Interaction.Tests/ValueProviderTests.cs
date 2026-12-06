using Discord;
using Moq;
using Saphira.Core.Logging;
using Saphira.Discord.Core.Interaction.Autocompletion.ValueProvider;
using Saphira.Saphi.Api;
using Saphira.Saphi.Core.Entity.Reference;
using Saphira.Saphi.Core.Entity.Track;
using Saphira.Saphi.Core.Entity.User;
using Saphira.Saphi.Interaction.Autocompletion.ValueProvider;

namespace Saphira.Saphi.Interaction.Tests;

public class ValueProviderTests
{
    private Mock<ISaphiApiClient> _client = null!;
    private Mock<IMessageLogger> _logger = null!;
    private SaphiCatalog _catalog = null!;

    [SetUp]
    public void SetUp()
    {
        _client = new Mock<ISaphiApiClient>();
        _logger = new Mock<IMessageLogger>();
        _catalog = new SaphiCatalog(_client.Object);
    }

    private static List<(int Id, string Name)> Pairs(List<Value> values) => [.. values.Select(v => (v.Id, v.Name))];

    [Test]
    public async Task PlayersThatStartWithTheInputComeFirstThenShorterNames()
    {
        _client.Setup(c => c.SearchPlayersAsync(null, "gar", null, 25, false)).ReturnsAsync(ApiResults.Ok(
            new Player { Id = 1, Username = "megagarma", Name = "megagarma" },
            new Player { Id = 2, Username = "garmatron", Name = "garmatron" },
            new Player { Id = 3, Username = "garma", Name = "Garma Display" }));

        var values = await new PlayerValueProvider(_client.Object, _logger.Object).SearchAsync("gar", 25);

        Assert.That(Pairs(values), Is.EqualTo(new[] { (3, "Garma Display (garma)"), (2, "garmatron"), (1, "megagarma") }));
    }

    [Test]
    public async Task AFailedPlayerSearchIsLoggedAndGivesNothing()
    {
        _client.Setup(c => c.SearchPlayersAsync(It.IsAny<int?>(), It.IsAny<string?>(), It.IsAny<ulong?>(), It.IsAny<int?>(), It.IsAny<bool>()))
            .ReturnsAsync(ApiResults.Failed<Player>());

        var values = await new PlayerValueProvider(_client.Object, _logger.Object).GetValuesAsync();

        Assert.That(values, Is.Empty);
        _logger.Verify(l => l.Log(LogSeverity.Error, It.IsAny<string>(), It.Is<string>(m => m.Contains("boom")), It.IsAny<Exception?>()), Times.Once);
    }

    [Test]
    public async Task TracksAreNamedWithTheirCollectionAndSortedByIt()
    {
        _client.Setup(c => c.GetTracksAsync(It.IsAny<bool>())).ReturnsAsync(ApiResults.Ok(
            new Track { Id = 1, Name = "Zebra Run", CollectionId = 1, Collection = "Saphi" },
            new Track { Id = 2, Name = "Apple Cove", CollectionId = 2, Collection = "Community" },
            new Track { Id = 3, Name = "Apple Cove", CollectionId = 1, Collection = "Saphi" }));
        _client.Setup(c => c.GetTrackCollectionsAsync(It.IsAny<bool>())).ReturnsAsync(ApiResults.Ok(
            new TrackCollection { Id = 1, Name = "Saphi" }));

        var values = await new TrackValueProvider(_client.Object, _catalog, _logger.Object).GetValuesAsync();

        Assert.That(Pairs(values), Is.EqualTo(new[]
        {
            (3, "Apple Cove · Saphi Tracks"),
            (1, "Zebra Run · Saphi Tracks"),
            (2, "Apple Cove · Community Tracks")
        }));
    }

    [Test]
    public async Task CountriesAreSortedByName()
    {
        _client.Setup(c => c.GetCountriesAsync(It.IsAny<bool>())).ReturnsAsync(ApiResults.Ok(
            new Country { Id = 2, Name = "Germany" },
            new Country { Id = 1, Name = "Austria" }));

        var values = await new CountryValueProvider(_client.Object, _logger.Object).GetValuesAsync();

        Assert.That(Pairs(values), Is.EqualTo(new[] { (1, "Austria"), (2, "Germany") }));
    }

    [Test]
    public async Task OnlyRankedGameModesAreOffered()
    {
        _client.Setup(c => c.GetGameModesAsync(It.IsAny<bool>())).ReturnsAsync(ApiResults.Ok(
            new GameMode { Id = 1, Name = "Time Trial", IsRanked = true },
            new GameMode { Id = 7, Name = "Adventure", IsRanked = false }));

        var values = await new GameModeValueProvider(_catalog).GetValuesAsync();

        Assert.That(Pairs(values), Is.EqualTo(new[] { (1, "Time Trial") }));
    }

    [Test]
    public async Task CollectionsUseTheirDisplayName()
    {
        _client.Setup(c => c.GetTrackCollectionsAsync(It.IsAny<bool>())).ReturnsAsync(ApiResults.Ok(
            new TrackCollection { Id = 1, Name = "Saphi" }));

        var values = await new CollectionValueProvider(_catalog).GetValuesAsync();

        Assert.That(Pairs(values), Is.EqualTo(new[] { (1, "Saphi Tracks") }));
    }

    [Test]
    public async Task ReferenceDataProvidersReadTheirList()
    {
        _client.Setup(c => c.GetReferenceDataAsync(It.IsAny<bool>())).ReturnsAsync(ApiResults.Ok(new ReferenceData
        {
            Characters = [new Character { Id = 1, Name = "Crash Bandicoot" }],
            Engines = [new EngineType { Id = 2, Name = "Speed" }]
        }));

        Assert.Multiple(async () =>
        {
            Assert.That(Pairs(await new CharacterValueProvider(_catalog).GetValuesAsync()), Is.EqualTo(new[] { (1, "Crash Bandicoot") }));
            Assert.That(Pairs(await new EngineValueProvider(_catalog).GetValuesAsync()), Is.EqualTo(new[] { (2, "Speed") }));
            Assert.That(Pairs(await new CategoryValueProvider(_catalog).GetValuesAsync()), Is.EqualTo(new[] { (1, "Course"), (2, "Lap") }));
        });
    }

    [Test]
    public async Task TrackTypesAreListed()
    {
        _client.Setup(c => c.GetTrackTypesAsync(It.IsAny<bool>())).ReturnsAsync(ApiResults.Ok(new TrackType { Id = 1, Name = "Race" }));

        var values = await new TrackTypeValueProvider(_catalog).GetValuesAsync();

        Assert.That(Pairs(values), Is.EqualTo(new[] { (1, "Race") }));
    }
}
