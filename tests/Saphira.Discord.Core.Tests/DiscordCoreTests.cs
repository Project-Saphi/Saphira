using Discord;
using Discord.Interactions;
using Moq;
using Saphira.Discord.Core.Entity.Guild.Role;
using Saphira.Discord.Core.Entity.Presence;
using Saphira.Discord.Core.Interaction.Autocompletion.ValueProvider;
using Saphira.Discord.Core.Interaction.TypeConverter;

using CtrActivity = Saphira.Discord.Core.Entity.Presence.Activity;

namespace Saphira.Discord.Core.Tests;

public class ActivityTests
{
    private static IActivity Activity(ActivityType type, string name, string? details = null)
    {
        var activity = new Mock<IActivity>();
        activity.SetupGet(a => a.Type).Returns(type);
        activity.SetupGet(a => a.Name).Returns(name);
        activity.SetupGet(a => a.Details).Returns(details!);
        return activity.Object;
    }

    [TestCase("Crash Team Racing Nitro-Fueled")]
    [TestCase("CTR speedruns")]
    [TestCase("project saphi grind")]
    public void AStreamNamingCtrIsACtrStream(string name)
    {
        Assert.That(CtrActivity.IsCTRStream(Activity(ActivityType.Streaming, name)), Is.True);
    }

    [Test]
    public void TheDetailsCountToo()
    {
        Assert.That(CtrActivity.IsCTRStream(Activity(ActivityType.Streaming, "Twitch", "Crash Racing time trials")), Is.True);
    }

    [Test]
    public void OtherStreamsAndActivitiesAreNot()
    {
        Assert.Multiple(() =>
        {
            Assert.That(CtrActivity.IsCTRStream(Activity(ActivityType.Streaming, "Mario Kart")), Is.False);
            Assert.That(CtrActivity.IsCTRStream(Activity(ActivityType.Playing, "Crash Team Racing")), Is.False);
        });
    }

    [TestCase("Twitch", StreamingPlatform.Twitch)]
    [TestCase("YouTube", StreamingPlatform.Youtube)]
    [TestCase("Kick", null)]
    public void ThePlatformIsReadFromTheActivityName(string name, StreamingPlatform? expected)
    {
        Assert.That(CtrActivity.GetStreamingPlatform(name), Is.EqualTo(expected));
    }
}

public class GuildRoleTests
{
    private static IRole Role(string name)
    {
        var role = new Mock<IRole>();
        role.SetupGet(r => r.Name).Returns(name);
        return role.Object;
    }

    [Test]
    public void RolesAreRecognisedByName()
    {
        Assert.Multiple(() =>
        {
            Assert.That(GuildRole.IsTeamRole(Role("Saphi Team")), Is.True);
            Assert.That(GuildRole.IsVerifiedRole(Role("Verified")), Is.True);
            Assert.That(GuildRole.IsStreamingRole(Role("Streaming")), Is.True);
            Assert.That(GuildRole.IsWRFeedRole(Role("WR Feed")), Is.True);
            Assert.That(GuildRole.IsTeamRole(Role("saphi team")), Is.False);
        });
    }
}

public class ToggleableRoleValueProviderTests
{
    [Test]
    public async Task EveryToggleableRoleIsOffered()
    {
        var values = await new ToggleableRoleValueProvider().GetValuesAsync();

        Assert.That(values.Select(v => v.Name), Is.EquivalentTo(new[] { "Saphi Updates", "Server Updates", "WR Feed", "CTE Updates" }));
    }

    [Test]
    public void RolesAreLookedUpById()
    {
        Assert.Multiple(() =>
        {
            Assert.That(ToggleableRoleValueProvider.GetToggleableRole(3), Is.EqualTo("WR Feed"));
            Assert.That(ToggleableRoleValueProvider.GetToggleableRole(99), Is.Null);
        });
    }
}

public class EmoteTypeConverterTests
{
    private static Task<TypeConverterResult> Read(string input)
    {
        var option = new Mock<IApplicationCommandInteractionDataOption>();
        option.SetupGet(o => o.Value).Returns(input);
        return new EmoteTypeConverter().ReadAsync(new Mock<IInteractionContext>().Object, option.Object, new Mock<IServiceProvider>().Object);
    }

    [Test]
    public async Task ACustomEmoteIsParsed()
    {
        var result = await Read("<:faker:1578841966811021332>");

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(((Emote) result.Value).Id, Is.EqualTo(1578841966811021332));
        });
    }

    [Test]
    public async Task AnEmojiIsParsed()
    {
        var result = await Read("🏆");

        Assert.That(result.Value, Is.InstanceOf<Emoji>());
    }

    [Test]
    public async Task EmptyInputIsAnError()
    {
        var result = await Read(" ");

        Assert.That(result.IsSuccess, Is.False);
    }
}
