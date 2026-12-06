using Saphira.Discord.Interaction.Formatting;
using Saphira.Saphi.Core.Entity.Ranking;
using Saphira.Saphi.Core.Entity.Reference;

namespace Saphira.Discord.Interaction.Tests;

/// <summary>Uses the real emote files in <c>resources/</c>, which the project copies next to the tests.</summary>
public class SaphiFormatTests
{
    [TestCase(null, "–")]
    [TestCase(0, "–")]
    [TestCase(1, ":first_place:")]
    [TestCase(3, ":third_place:")]
    [TestCase(4, "#4")]
    public void RanksGetMedalsOnThePodium(int? rank, string expected)
    {
        Assert.That(SaphiFormat.Rank(rank), Is.EqualTo(expected));
    }

    [Test]
    public void PointsModesShowPoints()
    {
        Assert.Multiple(() =>
        {
            Assert.That(SaphiFormat.Score("1:23.45", new GameMode { ScoreUnit = "time" }), Is.EqualTo("1:23.45"));
            Assert.That(SaphiFormat.Score("120", new GameMode { ScoreUnit = "points" }), Is.EqualTo("120 pts"));
        });
    }

    [Test]
    public void JoinAndDottedDropEmptyParts()
    {
        Assert.Multiple(() =>
        {
            Assert.That(SaphiFormat.Join("a", null, "", " ", "b"), Is.EqualTo("a b"));
            Assert.That(SaphiFormat.Dotted("a", null, "b"), Is.EqualTo("a · b"));
        });
    }

    [Test]
    public void EscapeKeepsNamesFromBecomingMarkdown()
    {
        Assert.That(SaphiFormat.Escape(@"*_~`|\"), Is.EqualTo(@"\*\_\~\`\|\\"));
    }

    [Test]
    public void NumbersAndPercentagesIgnoreTheMachineCulture()
    {
        Assert.Multiple(() =>
        {
            Assert.That(SaphiFormat.Number(1234567), Is.EqualTo("1,234,567"));
            Assert.That(SaphiFormat.Number(1.5, 2), Is.EqualTo("1.50"));
            Assert.That(SaphiFormat.Percent(0.12345), Is.EqualTo("12.35%"));
        });
    }

    [Test]
    public void TimestampsBecomeDiscordTimestamps()
    {
        Assert.Multiple(() =>
        {
            Assert.That(SaphiFormat.Relative("1970-01-01 00:01:00"), Is.EqualTo("<t:60:R>"));
            Assert.That(SaphiFormat.Date("1970-01-01 00:01:00"), Is.EqualTo("<t:60:d>"));
            Assert.That(SaphiFormat.Relative(null), Is.Empty);
            Assert.That(SaphiFormat.Date("garbage"), Is.EqualTo("–"));
        });
    }

    [Test]
    public void PlayersGetAFlagAndABoldEscapedName()
    {
        Assert.Multiple(() =>
        {
            Assert.That(SaphiFormat.Player("x_y", "Germany"), Is.EqualTo(":flag_de: **x\\_y**"));
            Assert.That(SaphiFormat.Player("x", null), Is.EqualTo(":united_nations: **x**"));
        });
    }

    [Test]
    public void CharactersAndEnginesFallBackToTheirName()
    {
        Assert.Multiple(() =>
        {
            Assert.That(SaphiFormat.Character("Crash Bandicoot"), Does.StartWith("<:crash:"));
            Assert.That(SaphiFormat.Character("Nobody"), Is.EqualTo("*Nobody*"));
            Assert.That(SaphiFormat.Character(null), Is.Empty);
            Assert.That(SaphiFormat.Engine("Speed"), Does.StartWith("<:saphi_speed:"));
            Assert.That(SaphiFormat.Engine(""), Is.Empty);
        });
    }

    [Test]
    public void StandardsUseTheTierEmote()
    {
        Assert.Multiple(() =>
        {
            Assert.That(SaphiFormat.Standard(1, "Faker"), Is.EqualTo("<:faker:1578841966811021332>"));
            Assert.That(SaphiFormat.Standard(99, "Legend"), Is.EqualTo("**Legend**"));
            Assert.That(SaphiFormat.Standard(null, "Faker"), Is.Empty);
        });
    }
}

public class SaphiIconsTests
{
    [TestCase("time_trial", "⏱️")]
    [TestCase("relic_race", "🏆")]
    [TestCase("ring_rally", "💍")]
    public void ModesAreMatchedBySlug(string slug, string expected)
    {
        Assert.That(SaphiIcons.GameMode(new GameMode { Slug = slug })!.Name, Is.EqualTo(expected));
    }

    [Test]
    public void UnknownModesAndCategoriesHaveNoIcon()
    {
        Assert.Multiple(() =>
        {
            Assert.That(SaphiIcons.GameMode(new GameMode { Slug = "adventure_mode" }), Is.Null);
            Assert.That(SaphiIcons.Category(9), Is.Null);
        });
    }

    [Test]
    public void CollectionsFallBackToAFolder()
    {
        Assert.Multiple(() =>
        {
            Assert.That(SaphiIcons.Collection(new TrackCollection { Slug = "saphi" }).Name, Is.EqualTo("💠"));
            Assert.That(SaphiIcons.Collection(new TrackCollection { Slug = "new" }).Name, Is.EqualTo("🗂️"));
            Assert.That(SaphiIcons.Collection(null).Name, Is.EqualTo("🗂️"));
        });
    }

    [Test]
    public void EveryRankingHasItsOwnIcon()
    {
        var icons = Enum.GetValues<RankingType>().Select(t => SaphiIcons.Ranking(t).Name).ToList();

        Assert.That(icons, Is.Unique);
    }
}

public class StreamingPlatformEmoteTests
{
    [Test]
    public void AKnownPlatformHasItsEmote()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Saphira.Discord.Messaging.EmoteMapper.StreamingPlatformEmoteMapper.MapStreamingPlatformToEmote("Twitch"), Does.StartWith("<:twitch:"));
            Assert.That(Saphira.Discord.Messaging.EmoteMapper.StreamingPlatformEmoteMapper.MapStreamingPlatformToEmote("Kick"), Is.Null);
        });
    }
}
