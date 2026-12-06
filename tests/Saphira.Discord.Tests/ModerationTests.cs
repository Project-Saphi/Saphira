using Discord;
using Microsoft.Extensions.Time.Testing;
using Moq;
using Saphira.Core;
using Saphira.Discord.Messaging;
using Saphira.Discord.Moderation;
using Saphira.Discord.Moderation.Policy;

namespace Saphira.Discord.Tests;

public class MessageModeratorTests
{
    private sealed class StubPolicy(string name, PolicyVerdict verdict) : MessageContentPolicy
    {
        public int Calls { get; private set; }

        public override string Name => name;

        public override PolicyVerdict Evaluate(IMessage message, ITextChannel channel)
        {
            Calls++;
            return verdict;
        }
    }

    private static readonly ITextChannel General = FakeDiscord.TextChannel("general");

    private static IUserMessage Message(IUser? author = null, IMessageChannel? channel = null) =>
        FakeDiscord.Message(author ?? FakeDiscord.Member(), channel ?? General, "hi");

    [Test]
    public void WithoutObjectionsTheMessageStays()
    {
        var moderator = new MessageModerator([new StubPolicy("a", PolicyVerdict.Allow)], new Configuration());

        Assert.That(moderator.Decide(Message()), Is.EqualTo(ModerationDecision.None));
    }

    [Test]
    public void TheStrictestVerdictWinsAndNamesItsPolicy()
    {
        var moderator = new MessageModerator(
        [
            new StubPolicy("embeds", PolicyVerdict.SuppressEmbeds),
            new StubPolicy("spam", PolicyVerdict.Remove("no spam")),
            new StubPolicy("fine", PolicyVerdict.Allow)
        ], new Configuration());

        Assert.That(moderator.Decide(Message()), Is.EqualTo(new ModerationDecision(MessageAction.Remove, "no spam", "spam")));
    }

    [Test]
    public void BetweenEquallyStrictVerdictsTheFirstPolicyWins()
    {
        var moderator = new MessageModerator(
        [
            new StubPolicy("first", PolicyVerdict.Remove("first warning")),
            new StubPolicy("second", PolicyVerdict.Remove("second warning"))
        ], new Configuration());

        Assert.That(moderator.Decide(Message()).Policy, Is.EqualTo("first"));
    }

    [Test]
    public void BotsTheTeamAndDirectMessagesAreExemptFromEveryPolicy()
    {
        var policy = new StubPolicy("strict", PolicyVerdict.Remove("gone"));
        var moderator = new MessageModerator([policy], new Configuration());

        Assert.Multiple(() =>
        {
            Assert.That(moderator.Decide(Message(FakeDiscord.Member(isBot: true))), Is.EqualTo(ModerationDecision.None));
            Assert.That(moderator.Decide(Message(FakeDiscord.Member(roles: ["Saphi Team"]))), Is.EqualTo(ModerationDecision.None));
            Assert.That(moderator.Decide(Message(channel: new Mock<IDMChannel>().Object)), Is.EqualTo(ModerationDecision.None));
            Assert.That(policy.Calls, Is.Zero);
        });
    }

    [Test]
    public void APolicyCanBeNamedByItsType()
    {
        Assert.That(new InviteLinkPolicy(new InviteLinkDetector()).Name, Is.EqualTo("InviteLinkPolicy"));
    }
}

public class InviteLinkPolicyTests
{
    private readonly InviteLinkPolicy _policy = new(new InviteLinkDetector());

    [Test]
    public void InvitesAreRemovedWithAWarning()
    {
        var verdict = _policy.Evaluate(FakeDiscord.Message(FakeDiscord.Member(id: 3), FakeDiscord.TextChannel("general"), "join discord.gg/abc"), FakeDiscord.TextChannel("general"));

        Assert.That(verdict, Is.EqualTo(PolicyVerdict.Remove("<@3>, posting discord invite links is not allowed.")));
    }

    [Test]
    public void OtherMessagesAreAllowed()
    {
        var channel = FakeDiscord.TextChannel("general");

        Assert.That(_policy.Evaluate(FakeDiscord.Message(FakeDiscord.Member(), channel, "https://saphi.example"), channel), Is.EqualTo(PolicyVerdict.Allow));
    }
}

public class NewMemberMediaPolicyTests
{
    private static readonly ITextChannel General = FakeDiscord.TextChannel("general");

    private FakeTimeProvider _time = null!;
    private NewMemberMediaPolicy _policy = null!;

    [SetUp]
    public void SetUp()
    {
        _time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero));
        _policy = new NewMemberMediaPolicy(new RestrictedContentDetector(), _time, new Configuration());
    }

    private IGuildUser Newcomer(params string[] roles) => FakeDiscord.Member(joinedAt: _time.GetUtcNow().AddHours(-1), roles: roles);

    private PolicyVerdict Evaluate(IUser author, string content, int attachments = 0) =>
        _policy.Evaluate(FakeDiscord.Message(author, General, content, attachments), General);

    [Test]
    public void NewcomersCannotPostLinksOrAttachments()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Evaluate(Newcomer(), "https://x.example").Action, Is.EqualTo(MessageAction.Remove));
            Assert.That(Evaluate(Newcomer(), "look", attachments: 1).Action, Is.EqualTo(MessageAction.Remove));
            Assert.That(Evaluate(Newcomer(), "hi").Action, Is.EqualTo(MessageAction.Allow));
        });
    }

    [Test]
    public void TheWarningSaysHowLongToWait()
    {
        Assert.That(Evaluate(Newcomer(), "https://x.example").Warning, Does.Contain("at least 12 hours"));
    }

    [Test]
    public void VerifiedNewcomersAndRegularsMayPostMedia()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Evaluate(Newcomer("Verified"), "https://x.example").Action, Is.EqualTo(MessageAction.Allow));
            Assert.That(Evaluate(FakeDiscord.Member(joinedAt: _time.GetUtcNow().AddDays(-30)), "https://x.example").Action, Is.EqualTo(MessageAction.Allow));
        });
    }

    [Test]
    public void ANewcomerStopsBeingNewAfterTwelveHours()
    {
        var newcomer = Newcomer();
        _time.Advance(TimeSpan.FromHours(11));

        Assert.That(Evaluate(newcomer, "https://x.example").Action, Is.EqualTo(MessageAction.Allow));
    }
}

public class LivestreamEmbedPolicyTests
{
    private readonly LivestreamEmbedPolicy _policy = new(new Configuration { Channels = { Livestreams = "livestreams" } });

    [Test]
    public void EmbedsAreSuppressedOnlyInTheLivestreamsChannel()
    {
        var livestreams = FakeDiscord.TextChannel("livestreams");
        var general = FakeDiscord.TextChannel("general");

        Assert.Multiple(() =>
        {
            Assert.That(_policy.Evaluate(FakeDiscord.Message(FakeDiscord.Member(), livestreams, "https://twitch.tv/garma"), livestreams), Is.EqualTo(PolicyVerdict.SuppressEmbeds));
            Assert.That(_policy.Evaluate(FakeDiscord.Message(FakeDiscord.Member(), general, "https://twitch.tv/garma"), general), Is.EqualTo(PolicyVerdict.Allow));
        });
    }
}

/// <summary>The policies as the bot registers them, judging real messages together.</summary>
public class ServerPoliciesTests
{
    [Test]
    public void AnInviteFromANewcomerIsRemovedOnceForTheInvite()
    {
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero));
        var moderator = new MessageModerator(
        [
            new InviteLinkPolicy(new InviteLinkDetector()),
            new NewMemberMediaPolicy(new RestrictedContentDetector(), time, new Configuration()),
            new LivestreamEmbedPolicy(new Configuration { Channels = { Livestreams = "livestreams" } })
        ], new Configuration());
        var newcomer = FakeDiscord.Member(joinedAt: time.GetUtcNow().AddHours(-1));

        var decision = moderator.Decide(FakeDiscord.Message(newcomer, FakeDiscord.TextChannel("livestreams"), "https://discord.gg/abc"));

        Assert.That(decision.Policy, Is.EqualTo(nameof(InviteLinkPolicy)));
    }
}
