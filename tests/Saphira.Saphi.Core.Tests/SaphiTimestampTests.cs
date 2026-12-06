using Saphira.Saphi.Core;

namespace Saphira.Saphi.Core.Tests;

public class SaphiTimestampTests
{
    [Test]
    public void ParseReadsTheApiFormatAsUtc()
    {
        var parsed = SaphiTimestamp.Parse("2025-10-15 17:47:45");

        Assert.That(parsed, Is.EqualTo(new DateTimeOffset(2025, 10, 15, 17, 47, 45, TimeSpan.Zero)));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase("2025-10-15T17:47:45Z")]
    [TestCase("not a date")]
    public void ParseGivesNullForAnythingElse(string? value)
    {
        Assert.That(SaphiTimestamp.Parse(value), Is.Null);
    }

    [Test]
    public void ToUnixSecondsConvertsAParsedTimestamp()
    {
        Assert.That(SaphiTimestamp.ToUnixSeconds("1970-01-01 00:01:00"), Is.EqualTo(60));
    }

    [Test]
    public void ToUnixSecondsGivesNullForAnInvalidTimestamp()
    {
        Assert.That(SaphiTimestamp.ToUnixSeconds("invalid"), Is.Null);
    }
}
