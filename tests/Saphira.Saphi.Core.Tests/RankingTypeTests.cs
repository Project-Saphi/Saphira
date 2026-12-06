using Saphira.Saphi.Core.Entity.Ranking;

namespace Saphira.Saphi.Core.Tests;

public class RankingTypeTests
{
    [TestCase(RankingType.Points, "points")]
    [TestCase(RankingType.AverageFinish, "average-finish")]
    [TestCase(RankingType.AverageRank, "average-rank")]
    [TestCase(RankingType.TotalTime, "total-time")]
    [TestCase(RankingType.SrPr, "sr-pr")]
    [TestCase(RankingType.MedalTable, "medal-table")]
    [TestCase(RankingType.Percentile, "percentile")]
    public void ToPathGivesTheApiPath(RankingType type, string expected)
    {
        Assert.That(type.ToPath(), Is.EqualTo(expected));
    }

    [Test]
    public void ToPathRejectsAnUnknownType()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ((RankingType) 99).ToPath());
    }

    [Test]
    public void EveryTypeHasADisplayName()
    {
        foreach (var type in Enum.GetValues<RankingType>())
        {
            Assert.That(type.ToDisplayName(), Is.Not.Empty.And.Not.EqualTo(((int) type).ToString()));
        }
    }

    [Test]
    public void SrPrIsShownWithAColon()
    {
        Assert.That(RankingType.SrPr.ToDisplayName(), Is.EqualTo("SR:PR"));
    }
}
