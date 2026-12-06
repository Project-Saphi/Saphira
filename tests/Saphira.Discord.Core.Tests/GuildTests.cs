using Discord;
using Discord.Interactions;
using Microsoft.Extensions.Time.Testing;
using Moq;
using Saphira.Core;
using Saphira.Core.Logging;
using Saphira.Core.Security.Cooldown;
using Saphira.Core.Settings;
using Saphira.Discord.Core.Entity.Guild;
using Saphira.Discord.Core.Entity.Guild.Member;
using Saphira.Discord.Core.Interaction.Precondition;

namespace Saphira.Discord.Core.Tests;

/// <summary>Builds mocked guild members: their roles are looked up in their guild by id, as Discord does it.</summary>
public static class FakeGuild
{
    public static IGuildUser Member(ulong id = 1, DateTimeOffset? joinedAt = null, params string[] roles)
    {
        var guild = new Mock<IGuild>();
        var roleIds = new List<ulong>();

        for (var i = 0; i < roles.Length; i++)
        {
            var roleId = (ulong) (100 + i);
            var role = new Mock<IRole>();
            role.SetupGet(r => r.Name).Returns(roles[i]);
            guild.Setup(g => g.GetRole(roleId)).Returns(role.Object);
            roleIds.Add(roleId);
        }

        var user = new Mock<IGuildUser>();
        user.SetupGet(u => u.Id).Returns(id);
        user.SetupGet(u => u.Guild).Returns(guild.Object);
        user.SetupGet(u => u.RoleIds).Returns(roleIds);
        user.SetupGet(u => u.JoinedAt).Returns(joinedAt);
        user.SetupGet(u => u.Activities).Returns([]);
        return user.Object;
    }

    public static IGuildUser Streamer(string streamName)
    {
        var activity = new Mock<IActivity>();
        activity.SetupGet(a => a.Type).Returns(ActivityType.Streaming);
        activity.SetupGet(a => a.Name).Returns(streamName);

        var user = Mock.Get(Member());
        user.SetupGet(u => u.Activities).Returns([activity.Object]);
        return user.Object;
    }
}

public class GuildMemberTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

    private static readonly RoleSettings Roles = new();

    private static readonly TimeSpan NewUserPeriod = TimeSpan.FromHours(12);

    [Test]
    public void RolesDecideTeamAndVerified()
    {
        var team = FakeGuild.Member(roles: ["Saphi Team"]);
        var verified = FakeGuild.Member(roles: ["Verified", "Streaming"]);

        Assert.Multiple(() =>
        {
            Assert.That(GuildMember.IsTeamMember(team, Roles), Is.True);
            Assert.That(GuildMember.IsVerified(team, Roles), Is.False);
            Assert.That(GuildMember.IsVerified(verified, Roles), Is.True);
            Assert.That(GuildMember.IsTeamMember(verified, Roles), Is.False);
        });
    }

    [Test]
    public void TheRoleNamesComeFromTheSettings()
    {
        var renamed = new RoleSettings { Team = "Staff", Verified = "Linked" };
        var member = FakeGuild.Member(roles: ["Staff", "Linked"]);

        Assert.Multiple(() =>
        {
            Assert.That(GuildMember.IsTeamMember(member, renamed), Is.True);
            Assert.That(GuildMember.IsVerified(member, renamed), Is.True);
            Assert.That(GuildMember.IsTeamMember(member, Roles), Is.False);
        });
    }

    [Test]
    public void RoleNamesAreCaseSensitive()
    {
        Assert.That(GuildMember.HasRole(FakeGuild.Member(roles: ["saphi team"]), "Saphi Team"), Is.False);
    }

    [Test]
    public void AUserOutsideAGuildHasNoRoles()
    {
        Assert.That(GuildMember.IsTeamMember(new Mock<IUser>().Object, Roles), Is.False);
    }

    [Test]
    public void RolesThatNoLongerExistAreSkipped()
    {
        var user = Mock.Get(FakeGuild.Member(roles: ["Saphi Team"]));
        user.SetupGet(u => u.RoleIds).Returns([999, 100]);

        Assert.That(GuildMember.IsTeamMember(user.Object, Roles), Is.True);
    }

    [Test]
    public void SomeoneIsNewForTheConfiguredPeriodAfterJoining()
    {
        Assert.Multiple(() =>
        {
            Assert.That(GuildMember.IsNewUser(FakeGuild.Member(joinedAt: Now.AddHours(-11)), Now, NewUserPeriod), Is.True);
            Assert.That(GuildMember.IsNewUser(FakeGuild.Member(joinedAt: Now.AddHours(-12)), Now, NewUserPeriod), Is.False);
            Assert.That(GuildMember.IsNewUser(FakeGuild.Member(joinedAt: null), Now, NewUserPeriod), Is.False);
            Assert.That(GuildMember.IsNewUser(new Mock<IUser>().Object, Now, NewUserPeriod), Is.False);
        });
    }
}

public class GuildManagerTests
{
    [Test]
    public void OnlyCtrStreamersAreFound()
    {
        var ctr = FakeGuild.Streamer("Crash Team Racing");
        var other = FakeGuild.Streamer("Mario Kart");
        var idle = FakeGuild.Member();

        var streams = GuildManager.FindCTRStreamActivities([ctr, other, idle]);

        Assert.That(streams.Select(s => s.User), Is.EqualTo(new[] { ctr }));
    }
}

public class PreconditionTests
{
    private FakeTimeProvider _time = null!;
    private CooldownService _cooldowns = null!;
    private Mock<IServiceProvider> _services = null!;
    private Mock<ICommandInfo> _command = null!;
    private Configuration _configuration = null!;

    [SetUp]
    public void SetUp()
    {
        _time = new FakeTimeProvider();
        _cooldowns = new CooldownService(new Mock<IMessageLogger>().Object, _time);
        _services = new Mock<IServiceProvider>();
        _services.Setup(s => s.GetService(typeof(CooldownService))).Returns(_cooldowns);
        _configuration = new Configuration { Commands = { DefaultCooldown = TimeSpan.FromSeconds(10) } };
        _services.Setup(s => s.GetService(typeof(Configuration))).Returns(_configuration);
        _command = new Mock<ICommandInfo>();
        _command.SetupGet(c => c.Name).Returns("ping");
    }

    private static ulong _nextInteractionId = 1000;

    /// <summary>A context for a new interaction, with its own id as Discord gives every interaction.</summary>
    private static IInteractionContext Context(IUser user, IMessageChannel? channel = null, ulong? interactionId = null)
    {
        var interaction = new Mock<IDiscordInteraction>();
        interaction.SetupGet(i => i.Id).Returns(interactionId ?? Interlocked.Increment(ref _nextInteractionId));

        var context = new Mock<IInteractionContext>();
        context.SetupGet(c => c.User).Returns(user);
        context.SetupGet(c => c.Channel).Returns(channel!);
        context.SetupGet(c => c.Interaction).Returns(interaction.Object);
        return context.Object;
    }

    private Task<PreconditionResult> CheckCooldown(IUser user) =>
        new RequireCooldownExpired().CheckRequirementsAsync(Context(user), _command.Object, _services.Object);

    [Test]
    public async Task OnlyTeamMembersPassTheTeamCheck()
    {
        var check = new RequireTeamMemberRole();

        Assert.Multiple(async () =>
        {
            Assert.That((await check.CheckRequirementsAsync(Context(FakeGuild.Member(roles: ["Saphi Team"])), _command.Object, _services.Object)).IsSuccess, Is.True);
            Assert.That((await check.CheckRequirementsAsync(Context(FakeGuild.Member()), _command.Object, _services.Object)).IsSuccess, Is.False);
            Assert.That((await check.CheckRequirementsAsync(Context(new Mock<IUser>().Object), _command.Object, _services.Object)).IsSuccess, Is.False);
        });
    }

    [Test]
    public async Task ACommandOnCooldownIsRefusedUntilItPasses()
    {
        var user = FakeGuild.Member(id: 7);

        Assert.That((await CheckCooldown(user)).IsSuccess, Is.True, "passing the check starts the cooldown");
        Assert.That((await CheckCooldown(user)).IsSuccess, Is.False);

        _time.Advance(TimeSpan.FromSeconds(11));
        Assert.That((await CheckCooldown(user)).IsSuccess, Is.True);
    }

    [Test]
    public async Task ACommandCanHaveItsOwnCooldown()
    {
        _configuration.Commands.PerCommand["ping"] = new CommandOptions { Cooldown = TimeSpan.FromSeconds(30) };
        var user = FakeGuild.Member(id: 7);

        await CheckCooldown(user);
        _time.Advance(TimeSpan.FromSeconds(11));
        Assert.That((await CheckCooldown(user)).IsSuccess, Is.False, "the default of 10 seconds does not apply");

        _time.Advance(TimeSpan.FromSeconds(20));
        Assert.That((await CheckCooldown(user)).IsSuccess, Is.True);
    }

    [Test]
    public async Task SimultaneousRunsCannotAllPass()
    {
        var user = FakeGuild.Member(id: 7);

        var results = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => Task.Run(() => CheckCooldown(user))));

        Assert.That(results.Count(r => r.IsSuccess), Is.EqualTo(1));
    }

    [Test]
    public async Task ACommandStoppedByAnotherCheckGivesTheCooldownBack()
    {
        var user = FakeGuild.Member(id: 7);
        var context = Context(user, interactionId: 1);

        await new RequireCooldownExpired().CheckRequirementsAsync(context, _command.Object, _services.Object);
        _cooldowns.SettleCooldown(1, keep: false);

        Assert.That((await CheckCooldown(user)).IsSuccess, Is.True);
    }

    [Test]
    public async Task TheCooldownIsPerUserNotPerObject()
    {
        _cooldowns.EnsureRegistry("slash_command_ping", TimeSpan.FromSeconds(10));
        _cooldowns.AddActionCooldown("slash_command_ping", 7, RequireCooldownExpired.ActionName, true);

        var sameUserAgain = FakeGuild.Member(id: 7);

        Assert.That((await CheckCooldown(sameUserAgain)).IsSuccess, Is.False);
    }

    [Test]
    public async Task TeamMembersHaveNoCooldown()
    {
        var member = FakeGuild.Member(id: 7, roles: ["Saphi Team"]);
        _cooldowns.EnsureRegistry("slash_command_ping", TimeSpan.FromSeconds(10));
        _cooldowns.AddActionCooldown("slash_command_ping", 7, RequireCooldownExpired.ActionName, true);

        Assert.That((await CheckCooldown(member)).IsSuccess, Is.True);
    }

    [Test]
    public async Task CommandsWorkInAllowedChannelsOrForTheTeam()
    {
        _services.Setup(s => s.GetService(typeof(Configuration))).Returns(new Configuration { Channels = { CommandsAllowed = ["bot-commands"] } });
        var allowed = new Mock<ITextChannel>();
        allowed.SetupGet(c => c.Name).Returns("bot-commands");
        var general = new Mock<ITextChannel>();
        general.SetupGet(c => c.Name).Returns("general");
        var check = new RequireCommandAllowedChannel();

        Assert.Multiple(async () =>
        {
            Assert.That((await check.CheckRequirementsAsync(Context(FakeGuild.Member(), allowed.Object), _command.Object, _services.Object)).IsSuccess, Is.True);
            Assert.That((await check.CheckRequirementsAsync(Context(FakeGuild.Member(), general.Object), _command.Object, _services.Object)).IsSuccess, Is.False);
            Assert.That((await check.CheckRequirementsAsync(Context(FakeGuild.Member(roles: ["Saphi Team"]), general.Object), _command.Object, _services.Object)).IsSuccess, Is.True);
        });
    }
}
