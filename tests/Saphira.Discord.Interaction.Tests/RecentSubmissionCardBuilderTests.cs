using Discord;
using Moq;
using Saphira.Discord.Interaction.Cronjob;
using Saphira.Discord.Messaging;
using Saphira.Saphi.Api;
using Saphira.Saphi.Api.Response;
using Saphira.Saphi.Core.Entity.Leaderboard;
using Saphira.Saphi.Core.Entity.Reference;
using Saphira.Saphi.Core.Entity.Track;
using Saphira.Saphi.Core.Entity.User;

namespace Saphira.Discord.Interaction.Tests;

public class RecentSubmissionCardBuilderTests
{
    private static readonly GameMode TimeTrial = new() { Id = 1, Name = "Time Trial", ScoreOrder = "asc", ScoreUnit = "time" };
    private static readonly GameMode RingRally = new() { Id = 8, Name = "Ring Rally", ScoreOrder = "desc", ScoreUnit = "points" };

    private static readonly List<Standard> Tiers =
    [
        new() { Id = 1, Name = "Faker", DisplayOrder = 1 },
        new() { Id = 2, Name = "God", DisplayOrder = 2 },
        new() { Id = 5, Name = "Hero", DisplayOrder = 5 }
    ];

    private static Track TrackWithStandards() => new()
    {
        Id = 10,
        Name = "Saphi Speedway",
        Standards =
        [
            new TrackStandard { TierId = 1, TierName = "Faker", GameModeId = 1, CategoryId = 1, Time = 60000 },
            new TrackStandard { TierId = 2, TierName = "God", GameModeId = 1, CategoryId = 1, Time = 65000 },
            new TrackStandard { TierId = 5, TierName = "Hero", GameModeId = 1, CategoryId = 1, Time = 80000 },
            new TrackStandard { TierId = 1, TierName = "Faker", GameModeId = 1, CategoryId = 2, Time = 1000 }
        ]
    };

    [TestCase(59000, 1)]
    [TestCase(62000, 2)]
    [TestCase(79999, 5)]
    public void TheHardestTierBeatenIsTheStandard(int time, int expectedTier)
    {
        var submission = new Submission { GameModeId = 1, CategoryId = 1, Time = time };

        Assert.That(RecentSubmissionCardBuilder.FindStandard(TrackWithStandards(), submission, TimeTrial, Tiers)!.TierId, Is.EqualTo(expectedTier));
    }

    [Test]
    public void ATimeEqualToAStandardDoesNotReachIt()
    {
        var submission = new Submission { GameModeId = 1, CategoryId = 1, Time = 80000 };

        Assert.That(RecentSubmissionCardBuilder.FindStandard(TrackWithStandards(), submission, TimeTrial, Tiers), Is.Null);
    }

    [Test]
    public void OnlyTheSameCategoryCounts()
    {
        var submission = new Submission { GameModeId = 1, CategoryId = 2, Time = 5000 };

        Assert.That(RecentSubmissionCardBuilder.FindStandard(TrackWithStandards(), submission, TimeTrial, Tiers), Is.Null);
    }

    [Test]
    public void ModesRankedHighestFirstHaveNoStandards()
    {
        var submission = new Submission { GameModeId = 1, CategoryId = 1, Time = 1 };

        Assert.That(RecentSubmissionCardBuilder.FindStandard(TrackWithStandards(), submission, RingRally, Tiers), Is.Null);
    }

    [Test]
    public void TheColourShowsARecordOrTheStandard()
    {
        var faker = new TrackStandard { TierId = 1 };

        Assert.Multiple(() =>
        {
            Assert.That(RecentSubmissionCardBuilder.PickColor(new Submission { IsWorldRecord = true }, faker), Is.EqualTo(CardColor.Record));
            Assert.That(RecentSubmissionCardBuilder.PickColor(new Submission(), null), Is.EqualTo(CardColor.Submission));
            Assert.That(RecentSubmissionCardBuilder.PickColor(new Submission(), faker), Is.Not.EqualTo(CardColor.Submission), "tiers.json gives Faker its own colour");
        });
    }

    [Test]
    public async Task TheCardShowsTheSubmissionAvatarAndBanner()
    {
        var client = new Mock<ISaphiApiClient>();
        client.Setup(c => c.ToAbsoluteUrl(It.IsAny<string?>())).Returns((string? p) => p == null ? null : $"https://saphi.example{p}");
        client.Setup(c => c.GetGameModesAsync(It.IsAny<bool>())).ReturnsAsync(Ok(TimeTrial));
        client.Setup(c => c.GetReferenceDataAsync(It.IsAny<bool>())).ReturnsAsync(Ok(new ReferenceData { Standards = Tiers }));
        var track = TrackWithStandards();
        track.BannerUrl = "/banners/10.png";
        client.Setup(c => c.GetTrackAsync(10, It.IsAny<bool>())).ReturnsAsync(Ok(track));
        client.Setup(c => c.GetPlayerProfileAsync(927, null, null, false)).ReturnsAsync(new SaphiApiResult<SaphiApiResponse<UserProfile, ScopedMeta>>
        {
            Success = true,
            Response = new() { Data = [new UserProfile { Id = 927, AvatarUrl = "/avatars/927.png" }] }
        });

        var builder = new RecentSubmissionCardBuilder(client.Object, new SaphiCatalog(client.Object));

        var card = (await builder.WithSubmission(new Submission
        {
            Id = 42,
            UserId = 927,
            Name = "Gar_ma",
            TrackId = 10,
            TrackName = "Saphi Speedway",
            GameModeId = 1,
            CategoryId = 1,
            CategoryName = "Course",
            Time = 62000,
            TimeFormatted = "1:02.00",
            CharacterName = "Crash Bandicoot",
            EngineName = "Speed",
            CountryName = "Germany",
            SubmittedAt = "2026-12-06 12:00:00"
        }).BuildAsync());

        var text = string.Join("\n", Texts(card));
        var media = Media(card);

        Assert.Multiple(() =>
        {
            Assert.That(text, Does.Contain("### 🏁 New submission by Gar\\_ma"));
            Assert.That(text, Does.Contain("**Time**: 1:02.00"));
            Assert.That(text, Does.Contain("**Standard**: ").And.Contain("God"));
            Assert.That(text, Does.Contain("**Country**: :flag_de: Germany"));
            Assert.That(text, Does.Contain("-# Submission #42 · submitted <t:"));
            Assert.That(media, Is.EqualTo(new[] { "https://saphi.example/avatars/927.png", "https://saphi.example/banners/10.png" }));
            Assert.That(card.Components.Select(c => c.Type), Is.EqualTo(new[] { ComponentType.Container, ComponentType.ActionRow }), "the button is below the card");
            Assert.That(LinkButtons(card).Single(), Is.EqualTo(("Watch ghost", "https://saphi.example/ghost-viewer/10?submissions%5B0%5D=42&mode=time_trial&autoplay=1")));
        });
    }

    [Test]
    public void OnlyTimeTrialRunsHaveAGhostViewer()
    {
        Assert.Multiple(() =>
        {
            Assert.That(RecentSubmissionCardBuilder.GhostViewerPath(new Submission { Id = 25523, TrackId = 1, GameModeId = GameMode.TimeTrialId }),
                Is.EqualTo("/ghost-viewer/1?submissions%5B0%5D=25523&mode=time_trial&autoplay=1"));
            Assert.That(RecentSubmissionCardBuilder.GhostViewerPath(new Submission { Id = 25523, TrackId = 1, GameModeId = RingRally.Id }), Is.Null);
        });
    }

    [Test]
    public async Task ARunOfAnotherModeHasNoGhostButton()
    {
        var client = new Mock<ISaphiApiClient>();
        client.Setup(c => c.ToAbsoluteUrl(It.IsAny<string?>())).Returns((string? p) => p == null ? null : $"https://saphi.example{p}");

        var card = (await new RecentSubmissionCardBuilder(client.Object, new SaphiCatalog(client.Object))
            .WithSubmission(new Submission { Id = 1, TrackId = 10, GameModeId = RingRally.Id, Name = "Garma", Time = 30 })
            .WithGameMode(RingRally)
            .WithTrack(null)
            .WithAvatarUrl("https://cdn.example/avatar.png")
            .BuildAsync());

        Assert.That(LinkButtons(card), Is.Empty);
    }

    [Test]
    public async Task BuildingWithoutASubmissionFails()
    {
        var client = new Mock<ISaphiApiClient>();

        await Assert.ThrowsAsync<InvalidOperationException>(() => new RecentSubmissionCardBuilder(client.Object, new SaphiCatalog(client.Object)).BuildAsync());
    }

    [Test]
    public async Task GivenDataIsNotLookedUpAgain()
    {
        var client = new Mock<ISaphiApiClient>();
        client.Setup(c => c.ToAbsoluteUrl(It.IsAny<string?>())).Returns((string? p) => p == null ? null : $"https://saphi.example{p}");
        client.Setup(c => c.GetReferenceDataAsync(It.IsAny<bool>())).ReturnsAsync(Ok(new ReferenceData { Standards = Tiers }));

        var track = TrackWithStandards();
        track.BannerUrl = "/banners/10.png";

        var card = (await new RecentSubmissionCardBuilder(client.Object, new SaphiCatalog(client.Object))
            .WithSubmission(new Submission { Id = 1, UserId = 927, TrackId = 10, GameModeId = 1, CategoryId = 1, Time = 59000, TimeFormatted = "0:59.00", Name = "Garma" })
            .WithGameMode(TimeTrial)
            .WithTrack(track)
            .WithAvatarUrl("https://cdn.example/avatar.png")
            .BuildAsync());

        Assert.Multiple(() =>
        {
            Assert.That(string.Join("\n", Texts(card)), Does.Contain("**Mode**: Time Trial").And.Contain("Faker"));
            Assert.That(Media(card), Is.EqualTo(new[] { "https://cdn.example/avatar.png", "https://saphi.example/banners/10.png" }));
        });
        client.Verify(c => c.GetGameModesAsync(It.IsAny<bool>()), Times.Never);
        client.Verify(c => c.GetTrackAsync(It.IsAny<int>(), It.IsAny<bool>()), Times.Never);
        client.Verify(c => c.GetPlayerProfileAsync(It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<bool>()), Times.Never);
    }

    [Test]
    public async Task WithoutATrackTheCardHasNoStandardOrBanner()
    {
        var client = new Mock<ISaphiApiClient>();

        var card = (await new RecentSubmissionCardBuilder(client.Object, new SaphiCatalog(client.Object))
            .WithSubmission(new Submission { Id = 1, TrackName = "Gone", Name = "Garma", Time = 1 })
            .WithGameMode(TimeTrial)
            .WithTrack(null)
            .WithAvatarUrl("https://cdn.example/avatar.png")
            .BuildAsync());

        Assert.Multiple(() =>
        {
            Assert.That(string.Join("\n", Texts(card)), Does.Not.Contain("**Standard**"));
            Assert.That(Media(card), Is.EqualTo(new[] { "https://cdn.example/avatar.png" }));
        });
        client.Verify(c => c.GetTrackAsync(It.IsAny<int>(), It.IsAny<bool>()), Times.Never);
    }

    private static SaphiApiResult<SaphiApiResponse<T>> Ok<T>(params T[] items) =>
        new() { Success = true, Response = new SaphiApiResponse<T> { Data = [.. items] } };

    private static IEnumerable<string> Texts(MessageComponent message) => message.Components.SelectMany(Texts);

    private static IEnumerable<string> Media(MessageComponent message) => message.Components.SelectMany(Media);

    private static IEnumerable<(string? Label, string? Url)> LinkButtons(MessageComponent message) => message.Components.SelectMany(LinkButtons);

    private static IEnumerable<(string? Label, string? Url)> LinkButtons(IMessageComponent component) => component switch
    {
        ButtonComponent { Style: ButtonStyle.Link } button => [(button.Label, button.Url)],
        ContainerComponent container => container.Components.SelectMany(LinkButtons),
        ActionRowComponent row => row.Components.SelectMany(LinkButtons),
        _ => []
    };

    private static IEnumerable<string> Texts(IMessageComponent component) => component switch
    {
        TextDisplayComponent text => [text.Content],
        ContainerComponent container => container.Components.SelectMany(Texts),
        SectionComponent section => section.Components.SelectMany(Texts),
        _ => []
    };

    private static IEnumerable<string> Media(IMessageComponent component) => component switch
    {
        ContainerComponent container => container.Components.SelectMany(Media),
        SectionComponent section => Media(section.Accessory),
        ThumbnailComponent thumbnail => [thumbnail.Media.Url],
        MediaGalleryComponent gallery => gallery.Items.Select(i => i.Media.Url),
        _ => []
    };
}
