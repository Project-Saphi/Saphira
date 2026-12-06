using Discord;
using Discord.Interactions;
using Moq;
using Saphira.Core;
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

public class ToggleableRoleValueProviderTests
{
    private readonly ToggleableRoleValueProvider _provider = new(new Configuration
    {
        Roles = { Toggleable = ["Saphi Updates", "Server Updates", "WR Feed"] }
    });

    [Test]
    public async Task EveryConfiguredRoleIsOfferedInOrder()
    {
        var values = await _provider.GetValuesAsync();

        Assert.Multiple(() =>
        {
            Assert.That(values.Select(v => v.Name), Is.EqualTo(new[] { "Saphi Updates", "Server Updates", "WR Feed" }));
            Assert.That(values.Select(v => v.Id), Is.EqualTo(new[] { 1, 2, 3 }));
        });
    }

    [TestCase(3, ExpectedResult = "WR Feed")]
    [TestCase(1, ExpectedResult = "Saphi Updates")]
    [TestCase(4, ExpectedResult = null)]
    [TestCase(0, ExpectedResult = null)]
    [TestCase(-1, ExpectedResult = null)]
    public string? RolesAreLookedUpById(int id) => _provider.GetToggleableRole(id);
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
