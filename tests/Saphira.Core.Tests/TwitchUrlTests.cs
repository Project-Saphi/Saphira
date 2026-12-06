namespace Saphira.Core.Tests;

public class TwitchUrlTests
{
    [TestCase("not a url")]
    [TestCase("twitch.tv/garma")]
    [TestCase(null)]
    public void AnythingButAnAbsoluteLinkHasNoAccount(string? url)
    {
        Assert.That(Twitch.Twitch.ExtractAccountNameFromStreamUrl(url), Is.Null);
    }
}
