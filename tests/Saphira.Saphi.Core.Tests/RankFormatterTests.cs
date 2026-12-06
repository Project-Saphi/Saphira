using Saphira.Saphi.Core;

namespace Saphira.Saphi.Core.Tests;

public class RankFormatterTests
{
    [TestCase(1, ":first_place:")]
    [TestCase(2, ":second_place:")]
    [TestCase(3, ":third_place:")]
    public void ThePodiumGetsMedals(int rank, string expected)
    {
        Assert.That(RankFormatter.ToMedalFormat(rank), Is.EqualTo(expected));
    }

    [TestCase(4, "#4")]
    [TestCase(123, "#123")]
    [TestCase(0, "#0")]
    public void EveryoneElseGetsTheirPlacement(int rank, string expected)
    {
        Assert.That(RankFormatter.ToMedalFormat(rank), Is.EqualTo(expected));
    }
}
