using Saphira.Saphi.Core.Entity.Ranking;
using Saphira.Saphi.Core.Entity.Reference;
using Saphira.Saphi.Core.Entity.User;

namespace Saphira.Saphi.Core.Tests;

public class RankingEntryTests
{
    [Test]
    public void GetMedalCountReadsTheTotalsWithoutACategory()
    {
        var entry = new RankingEntry { TotalMedals = new() { ["gold"] = 3, ["silver"] = null } };

        Assert.Multiple(() =>
        {
            Assert.That(entry.GetMedalCount("gold"), Is.EqualTo(3));
            Assert.That(entry.GetMedalCount("silver"), Is.Zero);
            Assert.That(entry.GetMedalCount("bronze"), Is.Zero);
        });
    }

    [Test]
    public void GetMedalCountReadsTheCategoryWhenOneIsGiven()
    {
        var entry = new RankingEntry
        {
            TotalMedals = new() { ["gold"] = 3 },
            MedalsByCategory = new() { ["2"] = new() { ["gold"] = 1 } }
        };

        Assert.Multiple(() =>
        {
            Assert.That(entry.GetMedalCount("gold", 2), Is.EqualTo(1));
            Assert.That(entry.GetMedalCount("gold", 1), Is.Zero);
        });
    }

    [Test]
    public void GetMedalCountIsZeroWithoutMedals()
    {
        Assert.That(new RankingEntry().GetMedalCount("gold"), Is.Zero);
    }
}

public class PlayerTrackStandardsTests
{
    [Test]
    public void GetTiersKeysTheTiersOfACategoryById()
    {
        var track = new PlayerTrackStandards
        {
            Standards = new()
            {
                ["1"] = new()
                {
                    ["2"] = new PlayerStandardTime { Time = 90000, Achieved = true },
                    ["3"] = new PlayerStandardTime { Time = 95000, Achieved = false }
                }
            }
        };

        var tiers = track.GetTiers(1);

        Assert.Multiple(() =>
        {
            Assert.That(tiers.Keys, Is.EquivalentTo(new[] { 2, 3 }));
            Assert.That(tiers[2].Achieved, Is.True);
        });
    }

    [Test]
    public void GetTiersSkipsTiersWithoutATimeAndKeysThatAreNoIds()
    {
        var track = new PlayerTrackStandards
        {
            Standards = new()
            {
                ["1"] = new()
                {
                    ["2"] = new PlayerStandardTime { Time = null },
                    ["meta"] = new PlayerStandardTime { Time = 1 },
                    ["4"] = new PlayerStandardTime { Time = 100 }
                }
            }
        };

        Assert.That(track.GetTiers(1).Keys, Is.EquivalentTo(new[] { 4 }));
    }

    [Test]
    public void GetTiersIsEmptyForACategoryWithoutStandards()
    {
        Assert.That(new PlayerTrackStandards().GetTiers(1), Is.Empty);
    }
}

public class TrackCollectionTests
{
    [TestCase("Saphi", "Saphi Tracks")]
    [TestCase("Community", "Community Tracks")]
    [TestCase("Bonus Tracks", "Bonus Tracks")]
    [TestCase("Bonus tracks", "Bonus tracks")]
    public void ToDisplayNameAppendsTracksOnce(string name, string expected)
    {
        Assert.That(TrackCollection.ToDisplayName(name), Is.EqualTo(expected));
    }

    [Test]
    public void DisplayNameUsesTheName()
    {
        Assert.That(new TrackCollection { Name = "Original" }.DisplayName, Is.EqualTo("Original Tracks"));
    }
}

public class GameModeTests
{
    [TestCase("points", true)]
    [TestCase("time", false)]
    public void IsScoredInPointsFollowsTheScoreUnit(string unit, bool expected)
    {
        Assert.That(new GameMode { ScoreUnit = unit }.IsScoredInPoints, Is.EqualTo(expected));
    }

    [Test]
    public void IsPlayableOnChecksTheTrackTypes()
    {
        var mode = new GameMode { TrackTypeIds = [1, 3] };

        Assert.Multiple(() =>
        {
            Assert.That(mode.IsPlayableOn(1), Is.True);
            Assert.That(mode.IsPlayableOn(2), Is.False);
        });
    }
}
