using Discord;
using Moq;
using Saphira.Discord.Event;
using Saphira.Discord.Livestream;
using Saphira.Discord.Moderation;

namespace Saphira.Discord.Tests;

public class DirectMessageLogTests
{
    [Test]
    public void OnlyDirectMessagesFromPeopleAreLogged()
    {
        var dm = new Mock<IDMChannel>().Object;

        Assert.Multiple(() =>
        {
            Assert.That(DirectMessageLog.ShouldLog(FakeDiscord.Message(FakeDiscord.Member(), dm, "hi")), Is.True);
            Assert.That(DirectMessageLog.ShouldLog(FakeDiscord.Message(FakeDiscord.Member(isBot: true), dm, "hi")), Is.False);
            Assert.That(DirectMessageLog.ShouldLog(FakeDiscord.Message(FakeDiscord.Member(), FakeDiscord.TextChannel("general"), "hi")), Is.False);
        });
    }

    [Test]
    public void TheLogNamesTheSenderQuotesTheMessageAndLinksAttachments()
    {
        var message = FakeDiscord.Message(FakeDiscord.Member(id: 7), new Mock<IDMChannel>().Object, "hello", attachments: 1);

        Assert.That(DirectMessageLog.Format(message), Is.EqualTo(
            "DM received by <@7> (`user7` - `7`)\n" +
            ">>> hello\n" +
            "\n" +
            "Attachments:\n" +
            "[file0.png](https://cdn.example/file0.png)"));
    }
}

public class LivestreamAnnouncementTests
{
    private static readonly StreamingGame CtrStream = new("Crash Team Racing", "https://twitch.tv/garma");

    [Test]
    public void AStreamIsAnnouncedWhenItStarts()
    {
        Assert.That(LivestreamAnnouncement.FindNewStream(FakeDiscord.Presence(), FakeDiscord.Presence(CtrStream)), Is.SameAs(CtrStream));
    }

    [Test]
    public void ARunningStreamIsNotAnnouncedAgain()
    {
        Assert.That(LivestreamAnnouncement.FindNewStream(FakeDiscord.Presence(CtrStream), FakeDiscord.Presence(CtrStream)), Is.Null);
    }

    [Test]
    public void OtherStreamsAreNotAnnounced()
    {
        Assert.That(LivestreamAnnouncement.FindNewStream(null, FakeDiscord.Presence(new StreamingGame("Mario Kart", "https://twitch.tv/x"))), Is.Null);
    }

    [Test]
    public void APreviewIsOnlyFetchedFromTwitch()
    {
        Assert.Multiple(() =>
        {
            Assert.That(LivestreamAnnouncement.FindTwitchAccount(new StreamingGame("Twitch", "https://www.twitch.tv/garma")), Is.EqualTo("garma"));
            Assert.That(LivestreamAnnouncement.FindTwitchAccount(new StreamingGame("YouTube", "https://youtube.com/@garma")), Is.Null);
        });
    }

    [Test]
    public void TheEmbedNamesTheStreamerAndTheChannel()
    {
        var now = new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);
        var embed = LivestreamAnnouncement.BuildEmbed(FakeDiscord.Member(id: 7), new StreamingGame("Twitch", "https://twitch.tv/garma"), now).Build();

        Assert.Multiple(() =>
        {
            Assert.That(embed.Author!.Value.Name, Is.EqualTo("New Livestream on Twitch"));
            Assert.That(embed.Color!.Value.RawValue, Is.EqualTo(7689143u));
            Assert.That(embed.Timestamp, Is.EqualTo(now));
            Assert.That(embed.Fields.Single().Value, Does.Contain("<@7>").And.Contain("https://twitch.tv/garma"));
        });
    }
}

public class StreamingRoleRuleTests
{
    private static readonly StreamingGame CtrStream = new("Crash Team Racing", "https://twitch.tv/garma");

    [Test]
    public void TheRoleFollowsTheStream()
    {
        Assert.Multiple(() =>
        {
            Assert.That(StreamingRoleRule.Decide(FakeDiscord.Presence(CtrStream), hasRole: false), Is.EqualTo(RoleChange.Add));
            Assert.That(StreamingRoleRule.Decide(FakeDiscord.Presence(CtrStream), hasRole: true), Is.EqualTo(RoleChange.None));
            Assert.That(StreamingRoleRule.Decide(FakeDiscord.Presence(), hasRole: true), Is.EqualTo(RoleChange.Remove));
            Assert.That(StreamingRoleRule.Decide(FakeDiscord.Presence(), hasRole: false), Is.EqualTo(RoleChange.None));
        });
    }
}

public class MemberMilestoneTests
{
    [TestCase(100, 100, "We just reached 100 members. :partying_face:")]
    [TestCase(1200, 100, "We just reached 1200 members. :partying_face:")]
    [TestCase(101, 100, null)]
    [TestCase(0, 100, null)]
    [TestCase(250, 50, "We just reached 250 members. :partying_face:")]
    [TestCase(250, 100, null)]
    public void EveryMemberCountDivisibleByTheStepIsCelebrated(int count, int step, string? expected)
    {
        Assert.That(MemberMilestone.Announcement(count, step), Is.EqualTo(expected));
    }
}
