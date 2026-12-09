using Discord;
using Microsoft.Extensions.Time.Testing;
using Moq;
using Saphira.Core;
using Saphira.Core.Logging;
using Saphira.Discord.Messaging;
using Saphira.Discord.Moderation;
using Saphira.Discord.Moderation.Policy;

namespace Saphira.Discord.Tests;

public class BotTrapPolicyTests
{
    private static readonly Configuration Trapped = new() { Channels = { BotTrap = "do-not-post" } };

    private static PolicyVerdict Evaluate(Configuration configuration, string channelName)
    {
        var channel = FakeDiscord.TextChannel(channelName);
        return new BotTrapPolicy(configuration).Evaluate(FakeDiscord.Message(FakeDiscord.Member(id: 5), channel, "free nitro"), channel);
    }

    [Test]
    public void PostingInTheTrapChannelBansTheAuthor()
    {
        var verdict = Evaluate(Trapped, "do-not-post");

        Assert.Multiple(() =>
        {
            Assert.That(verdict.Action, Is.EqualTo(MessageAction.Ban));
            Assert.That(verdict.Warning, Is.EqualTo("**user5** was banned for posting in this channel."));
        });
    }

    [Test]
    public void OtherChannelsAreLeftAlone()
    {
        Assert.That(Evaluate(Trapped, "general"), Is.EqualTo(PolicyVerdict.Allow));
    }

    /// <summary>A thread titled <paramref name="title"/> in the channel <paramref name="parentName"/>, or in an uncached one.</summary>
    private static ITextChannel Thread(string title, string? parentName)
    {
        var guild = new Mock<IGuild>();
        var parent = new Mock<IGuildChannel>();
        parent.SetupGet(c => c.Name).Returns(parentName!);
        guild.Setup(g => g.GetChannelAsync(42, CacheMode.CacheOnly, null))
            .ReturnsAsync(parentName == null ? null! : parent.Object);

        var thread = new Mock<IThreadChannel>();
        thread.SetupGet(t => t.Name).Returns(title);
        thread.SetupGet(t => t.CategoryId).Returns(42);
        thread.SetupGet(t => t.Guild).Returns(guild.Object);
        return thread.Object;
    }

    private static PolicyVerdict EvaluateIn(ITextChannel channel) =>
        new BotTrapPolicy(Trapped).Evaluate(FakeDiscord.Message(FakeDiscord.Member(id: 5), channel, "free nitro"), channel);

    [Test]
    public void PostingInAThreadOfTheTrapChannelBans()
    {
        Assert.That(EvaluateIn(Thread("Free nitro here", "do-not-post")).Action, Is.EqualTo(MessageAction.Ban));
    }

    [Test]
    public void AThreadTitledLikeTheTrapElsewhereIsNoTrap()
    {
        Assert.That(EvaluateIn(Thread("do-not-post", "general")), Is.EqualTo(PolicyVerdict.Allow));
    }

    [Test]
    public void AThreadWhoseChannelIsUnknownIsNoTrap()
    {
        Assert.That(EvaluateIn(Thread("do-not-post", null)), Is.EqualTo(PolicyVerdict.Allow));
    }

    [Test]
    public void TheTrapNameIgnoresCase()
    {
        Assert.That(Evaluate(new Configuration { Channels = { BotTrap = "Do-Not-Post" } }, "do-not-post").Action, Is.EqualTo(MessageAction.Ban));
    }

    [TestCase("")]
    [TestCase(" ")]
    public void WithoutATrapChannelNobodyIsBanned(string trap)
    {
        Assert.That(Evaluate(new Configuration { Channels = { BotTrap = trap } }, trap), Is.EqualTo(PolicyVerdict.Allow));
    }

    [Test]
    public void TheBanWinsOverEveryOtherPolicyAndTheTeamIsExempt()
    {
        var time = new FakeTimeProvider();
        var moderator = new MessageModerator(
        [
            new InviteLinkPolicy(new InviteLinkDetector()),
            new NewMemberMediaPolicy(new RestrictedContentDetector(), time, Trapped),
            new BotTrapPolicy(Trapped)
        ], Trapped);
        var trap = FakeDiscord.TextChannel("do-not-post");
        var newcomer = FakeDiscord.Member(joinedAt: time.GetUtcNow());
        var team = FakeDiscord.Member(roles: ["Saphi Team"]);

        Assert.Multiple(() =>
        {
            Assert.That(moderator.Decide(FakeDiscord.Message(newcomer, trap, "https://discord.gg/abc")).Ban, Is.True);
            Assert.That(moderator.Decide(FakeDiscord.Message(team, trap, "Don't post here, it bans you.")), Is.EqualTo(ModerationDecision.None));
        });
    }
}

public class BotTrapTests
{
    private const string Announcement = "**user5** was banned for posting in this channel.";

    private FakeTimeProvider _time = null!;
    private Mock<IMessageLogger> _logger = null!;
    private Mock<IGuild> _guild = null!;
    private Mock<ITextChannel> _channel = null!;
    private Configuration _configuration = null!;
    private BotTrap _trap = null!;

    [SetUp]
    public void SetUp()
    {
        _time = new FakeTimeProvider();
        _logger = new Mock<IMessageLogger>();
        _guild = new Mock<IGuild>();
        _channel = new Mock<ITextChannel>();
        _channel.SetupGet(c => c.Name).Returns("do-not-post");
        _channel.SetupGet(c => c.Guild).Returns(_guild.Object);
        _configuration = new Configuration { Channels = { BotTrap = "do-not-post" } };
        _trap = new BotTrap(_configuration, _logger.Object, _time);
    }

    private (IUserMessage Message, Mock<IUserMessage> Mock) Bait(ulong authorId = 5)
    {
        var message = FakeDiscord.Message(FakeDiscord.Member(id: authorId), _channel.Object, "free nitro");
        return (message, Mock.Get(message));
    }

    private int Bans(ulong userId) =>
        _guild.Invocations.Count(i => i.Method.Name == nameof(IGuild.AddBanAsync) && ((IUser) i.Arguments[0]!).Id == userId);

    private List<Embed> Announcements() =>
        [.. _channel.Invocations
            .Where(i => i.Method.Name == nameof(ITextChannel.SendMessageAsync))
            .Select(i => (Embed) i.Arguments[Array.FindIndex(i.Method.GetParameters(), p => p.Name == "embed")]!)];

    [Test]
    public async Task TheAuthorIsBannedWithTheirRecentMessagesAndTheBanIsAnnounced()
    {
        var (message, bait) = Bait();

        await _trap.BanAsync(message, _channel.Object, Announcement);

        _guild.Verify(g => g.AddBanAsync(message.Author, 1, "Posted in the bot trap channel #do-not-post", null));
        bait.Verify(m => m.DeleteAsync(It.IsAny<RequestOptions>()), Times.Never, "the ban deletes the message");
        Assert.That(Announcements().Single().Fields.Single().Value, Is.EqualTo(Announcement));
    }

    [Test]
    public async Task WithoutDeletingMessagesTheBaitIsDeletedByHand()
    {
        _configuration.BotTrap.DeleteMessageDays = 0;
        var (message, bait) = Bait();

        await _trap.BanAsync(message, _channel.Object, Announcement);

        _guild.Verify(g => g.AddBanAsync(message.Author, 0, It.IsAny<string>(), null));
        bait.Verify(m => m.DeleteAsync(It.IsAny<RequestOptions>()));
    }

    [Test]
    public async Task SeveralMessagesAtOnceBanAndAnnounceOnce()
    {
        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => _trap.BanAsync(Bait().Message, _channel.Object, Announcement)));

        Assert.Multiple(() =>
        {
            Assert.That(Bans(5), Is.EqualTo(1));
            Assert.That(Announcements(), Has.Count.EqualTo(1));
        });
    }

    [Test]
    public async Task SomeoneWhoReturnsLaterIsBannedAgain()
    {
        await _trap.BanAsync(Bait().Message, _channel.Object, Announcement);
        _time.Advance(TimeSpan.FromMinutes(1));

        await _trap.BanAsync(Bait().Message, _channel.Object, Announcement);

        Assert.That(Bans(5), Is.EqualTo(2));
    }

    [Test]
    public async Task OtherUsersAreBannedToo()
    {
        await _trap.BanAsync(Bait(authorId: 5).Message, _channel.Object, Announcement);
        await _trap.BanAsync(Bait(authorId: 6).Message, _channel.Object, Announcement);

        Assert.That((Bans(5), Bans(6)), Is.EqualTo((1, 1)));
    }

    [Test]
    public async Task AFailedBanIsLoggedTheBaitDeletedAndNothingAnnounced()
    {
        _guild.Setup(g => g.AddBanAsync(It.IsAny<IUser>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<RequestOptions>()))
            .ThrowsAsync(new InvalidOperationException("Missing Permissions"));
        var (message, bait) = Bait();

        await _trap.BanAsync(message, _channel.Object, Announcement);

        Assert.That(Announcements(), Is.Empty);
        bait.Verify(m => m.DeleteAsync(It.IsAny<RequestOptions>()));
        _logger.Verify(l => l.Log(LogSeverity.Error, "Saphira", It.Is<string>(s => s.Contains("Failed to ban user5 (5)") && s.Contains("Missing Permissions")), It.IsAny<Exception?>()));
    }

    [Test]
    public async Task AFailedAnnouncementIsLoggedAndTheBanStands()
    {
        _channel.Setup(c => c.SendMessageAsync(It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<Embed>(), It.IsAny<RequestOptions>(),
                It.IsAny<AllowedMentions>(), It.IsAny<MessageReference>(), It.IsAny<MessageComponent>(), It.IsAny<ISticker[]>(),
                It.IsAny<Embed[]>(), It.IsAny<MessageFlags>(), It.IsAny<PollProperties>()))
            .ThrowsAsync(new InvalidOperationException("Missing Access"));

        Assert.That(() => _trap.BanAsync(Bait().Message, _channel.Object, Announcement), Throws.Nothing);
        Assert.That(Bans(5), Is.EqualTo(1));
        _logger.Verify(l => l.Log(LogSeverity.Error, "Saphira", It.Is<string>(s => s.Contains("Failed to announce the ban of user5 (5)") && s.Contains("Missing Access")), It.IsAny<Exception?>()));
    }

    [Test]
    public async Task AfterAFailedBanTheNextMessageTriesAgain()
    {
        _guild.SetupSequence(g => g.AddBanAsync(It.IsAny<IUser>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<RequestOptions>()))
            .ThrowsAsync(new InvalidOperationException("Missing Permissions"))
            .Returns(Task.CompletedTask);

        await _trap.BanAsync(Bait().Message, _channel.Object, Announcement);
        await _trap.BanAsync(Bait().Message, _channel.Object, Announcement);

        Assert.Multiple(() =>
        {
            Assert.That(Bans(5), Is.EqualTo(2));
            Assert.That(Announcements(), Has.Count.EqualTo(1));
        });
    }
}
