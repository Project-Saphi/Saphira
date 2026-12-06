namespace Saphira.Core.Tests;

public class TwitchUrlTests
{
    [TestCase("not a url")]
    [TestCase("twitch.tv/garma")]
    [TestCase(null)]
    [TestCase("/garma")]
    [TestCase("ftp://twitch.tv/garma")]
    [TestCase("file:///garma")]
    public void AnythingButAnAbsoluteLinkHasNoAccount(string? url)
    {
        Assert.That(Twitch.Twitch.ExtractAccountNameFromStreamUrl(url), Is.Null);
    }
}
