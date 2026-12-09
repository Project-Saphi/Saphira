using Discord;
using Discord.Interactions;
using Discord.Rest;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Moq;
using Saphira.Core;
using Saphira.Core.Logging;
using Saphira.Core.Security.Cooldown;
using Saphira.Discord.Core.Interaction;
using Saphira.Discord.Core.Interaction.Autocompletion;
using Saphira.Discord.Core.Interaction.Autocompletion.ValueProvider;
using Saphira.Discord.Core.Interaction.Precondition;
using Saphira.Discord.Core.Interaction.TypeConverter;

namespace Saphira.Discord.Core.Tests;

/// <summary>What the user and the log are told after a command ran, and what becomes of its cooldown.</summary>
public class InteractionHandlerTests
{
    private const string Registry = "slash_command_ping";
    private const ulong UserId = 7;

    private FakeTimeProvider _time = null!;
    private CooldownService _cooldowns = null!;
    private Mock<IMessageLogger> _logger = null!;
    private InteractionHandler _handler = null!;
    private ulong _interactionId;

    [SetUp]
    public void SetUp()
    {
        _time = new FakeTimeProvider();
        _logger = new Mock<IMessageLogger>();
        _cooldowns = new CooldownService(_logger.Object, _time);
        _cooldowns.AddRegistry(Registry, TimeSpan.FromSeconds(10));
        _interactionId = 1;

        var services = new ServiceCollection()
            .AddSingleton(_logger.Object)
            .AddSingleton(_cooldowns)
            .AddSingleton(new Application(_logger.Object))
            .AddSingleton(new InteractionService(new DiscordRestClient()))
            .BuildServiceProvider();

        _handler = new InteractionHandler(services);
    }

    private static IResult Success() => ExecuteResult.FromSuccess();

    private static IResult Refused(string reason) => PreconditionResult.FromError(reason);

    private static IResult Failed(InteractionCommandError error, string reason = "boom") => ExecuteResult.FromError(error, reason);

    /// <summary>Runs the handler for a command that started a cooldown; returns the interaction to look at.</summary>
    private async Task<Mock<IDiscordInteraction>> Handle(IResult result, Mock<IDiscordInteraction>? interaction = null, bool commandFound = true)
    {
        interaction ??= new Mock<IDiscordInteraction>();
        interaction.SetupGet(i => i.Id).Returns(_interactionId);
        _cooldowns.TryStartCooldown(Registry, UserId, "usage", _interactionId);

        var context = new Mock<IInteractionContext>();
        context.SetupGet(c => c.Interaction).Returns(interaction.Object);
        var command = new Mock<ICommandInfo>();
        command.SetupGet(c => c.Name).Returns("ping");

        await _handler.HandleInteractionExecuted(commandFound ? command.Object : null!, context.Object, result);
        return interaction;
    }

    /// <summary>The messages sent through <paramref name="method"/>, with whether only the user could see them.</summary>
    private static List<(string Text, bool Ephemeral)> Sent(Mock<IDiscordInteraction> interaction, string method) =>
        [.. interaction.Invocations
            .Where(i => i.Method.Name == method)
            .Select(i =>
            {
                var parameters = i.Method.GetParameters();
                var text = (string) i.Arguments[Array.FindIndex(parameters, p => p.Name == "text")]!;
                var ephemeral = (bool) i.Arguments[Array.FindIndex(parameters, p => p.Name == "ephemeral")]!;
                return (text, ephemeral);
            })];

    private bool OnCooldown() => !_cooldowns.CanUseActionAgain(Registry, UserId, "usage");

    [Test]
    public async Task ASuccessfulCommandKeepsItsCooldownAndSaysNothing()
    {
        var interaction = await Handle(Success());

        Assert.Multiple(() =>
        {
            Assert.That(OnCooldown(), Is.True);
            Assert.That(interaction.Invocations.Where(i => i.Method.Name.EndsWith("Async")), Is.Empty);
        });
    }

    [Test]
    public async Task ARefusedCommandTellsTheUserWhyAndGivesTheCooldownBack()
    {
        var interaction = await Handle(Refused("You cannot use commands in this channel."));

        Assert.Multiple(() =>
        {
            Assert.That(Sent(interaction, "RespondAsync"), Is.EqualTo(new[] { ("You cannot use commands in this channel.", true) }));
            Assert.That(OnCooldown(), Is.False);
        });
    }

    [Test]
    public async Task AFailedCommandKeepsItsCooldownAndHidesTheDetailsFromTheUser()
    {
        var interaction = await Handle(Failed(InteractionCommandError.Exception, "NullReferenceException"));

        Assert.Multiple(() =>
        {
            Assert.That(Sent(interaction, "RespondAsync").Single().Text, Does.StartWith("An error occurred").And.Not.Contain("NullReference"));
            Assert.That(OnCooldown(), Is.True);
        });
        _logger.Verify(l => l.Log(LogSeverity.Warning, "Saphira", "Command 'ping' failed: Command exception: NullReferenceException", It.IsAny<Exception?>()));
    }

    [TestCase(InteractionCommandError.BadArgs)]
    [TestCase(InteractionCommandError.ConvertFailed)]
    [TestCase(InteractionCommandError.ParseFailed)]
    [TestCase(InteractionCommandError.UnknownCommand)]
    public async Task ACommandThatNeverRanGivesTheCooldownBack(InteractionCommandError error)
    {
        var interaction = await Handle(Failed(error));

        Assert.Multiple(() =>
        {
            Assert.That(Sent(interaction, "RespondAsync").Single().Text, Does.StartWith("An error occurred"));
            Assert.That(OnCooldown(), Is.False, "the user can retry right away");
        });
    }

    [Test]
    public async Task AnInteractionWithoutACommandIsStillAnswered()
    {
        var interaction = await Handle(Failed(InteractionCommandError.UnknownCommand, "Unknown command"), commandFound: false);

        Assert.That(Sent(interaction, "RespondAsync"), Has.Count.EqualTo(1));
        _logger.Verify(l => l.Log(LogSeverity.Warning, "Saphira", "Command 'unknown' failed: Unknown command.", It.IsAny<Exception?>()));
    }

    [TestCase(InteractionCommandError.Exception, ExpectedResult = true)]
    [TestCase(InteractionCommandError.Unsuccessful, ExpectedResult = true)]
    [TestCase(InteractionCommandError.UnmetPrecondition, ExpectedResult = false)]
    [TestCase(InteractionCommandError.BadArgs, ExpectedResult = false)]
    [TestCase(InteractionCommandError.ConvertFailed, ExpectedResult = false)]
    [TestCase(InteractionCommandError.ParseFailed, ExpectedResult = false)]
    [TestCase(InteractionCommandError.UnknownCommand, ExpectedResult = false)]
    public bool OnlyACommandWhoseCodeRanCounts(InteractionCommandError error) =>
        InteractionHandler.CommandRan(Failed(error));

    [Test]
    public void ASuccessfulCommandRan()
    {
        Assert.That(InteractionHandler.CommandRan(Success()), Is.True);
    }

    [Test]
    public async Task ACommandThatAlreadyRespondedGetsAFollowup()
    {
        var interaction = new Mock<IDiscordInteraction>();
        interaction.SetupGet(i => i.HasResponded).Returns(true);

        await Handle(Failed(InteractionCommandError.Unsuccessful), interaction);

        Assert.Multiple(() =>
        {
            Assert.That(Sent(interaction, "RespondAsync"), Is.Empty);
            Assert.That(Sent(interaction, "FollowupAsync").Single().Ephemeral, Is.True);
        });
    }

    [Test]
    public async Task AnErrorThatCannotBeSentIsLogged()
    {
        // a strict mock throws on anything not set up, here the response
        var interaction = new Mock<IDiscordInteraction>(MockBehavior.Strict);
        interaction.SetupGet(i => i.HasResponded).Returns(false);

        await Handle(Failed(InteractionCommandError.Exception), interaction);

        _logger.Verify(l => l.Log(LogSeverity.Error, "Saphira", It.Is<string>(m => m.StartsWith("Failed to send error response")), It.IsAny<Exception?>()));
    }

    [TestCase(InteractionCommandError.UnknownCommand, "Unknown command.")]
    [TestCase(InteractionCommandError.BadArgs, "Invalid arguments provided.")]
    [TestCase(InteractionCommandError.Exception, "Command exception: boom")]
    [TestCase(InteractionCommandError.Unsuccessful, "Command could not be executed.")]
    [TestCase(InteractionCommandError.ParseFailed, "An unknown error occurred.")]
    public void EveryErrorIsDescribedForTheLog(InteractionCommandError error, string description)
    {
        Assert.That(InteractionHandler.DescribeError(Failed(error)), Is.EqualTo(description));
    }

    [Test]
    public void OnlyARefusalIsExplainedToTheUser()
    {
        Assert.Multiple(() =>
        {
            Assert.That(InteractionHandler.UserMessage(Refused("Slow down.")), Is.EqualTo("Slow down."));
            Assert.That(InteractionHandler.UserMessage(Failed(InteractionCommandError.Exception, "secret")), Does.Not.Contain("secret"));
        });
    }
}

public class AutocompleteTests
{
    private static readonly List<Value> Tracks =
    [
        new(1, "Crash Cove"),
        new(2, "Roo's Tubes"),
        new(3, "Tiger Temple"),
        new(4, "Coco Park"),
        new(5, "Cortex Castle"),
    ];

    private static IValueProvider Provider(List<Value>? values)
    {
        var provider = new Mock<IValueProvider>();
        provider.Setup(p => p.GetValuesAsync()).ReturnsAsync(values!);
        return provider.Object;
    }

    private static async Task<List<string>> Suggest(IValueProvider provider, string input, int count = 25) =>
        [.. (await GenericAutocompleteHandler<IValueProvider>.SuggestAsync(provider, input, count)).Select(r => r.Name)];

    [Test]
    public async Task NamesStartingWithTheInputComeFirst()
    {
        Assert.That(await Suggest(Provider(Tracks), "co"), Is.EqualTo(new[] { "Coco Park", "Cortex Castle", "Crash Cove" }));
    }

    [Test]
    public async Task AValueIsFoundByItsIdAndTheInputIsTrimmed()
    {
        Assert.That(await Suggest(Provider(Tracks), " 3 "), Is.EqualTo(new[] { "Tiger Temple" }));
    }

    [Test]
    public async Task NoInputListsEverythingUpToTheCount()
    {
        var suggestions = await GenericAutocompleteHandler<IValueProvider>.SuggestAsync(Provider(Tracks), "", 2);

        Assert.That(suggestions.Select(s => s.Value), Is.EqualTo(new[] { "1", "2" }));
    }

    [Test]
    public async Task NoValuesAreNoSuggestions()
    {
        Assert.That(await Suggest(Provider(null), "co"), Is.Empty);
    }

    [Test]
    public async Task ASearchableProviderIsAskedAndNotFilteredAgain()
    {
        var provider = new Mock<ISearchableValueProvider>();
        provider.Setup(p => p.SearchAsync("garma", 10)).ReturnsAsync([new Value(927, "Garma"), new Value(1, "Someone else")]);

        Assert.That(await Suggest(provider.Object, " garma", 10), Is.EqualTo(new[] { "Garma", "Someone else" }));
    }

    [Test]
    public async Task LongNamesAreCutToWhatDiscordAccepts()
    {
        var name = (await Suggest(Provider([new Value(1, new string('a', 150))]), "")).Single();

        Assert.Multiple(() =>
        {
            Assert.That(name, Has.Length.EqualTo(GenericAutocompleteHandler<IValueProvider>.MaxNameLength));
            Assert.That(name, Does.EndWith("…"));
        });
    }

    [TestCase(10, 10)]
    [TestCase(25, 25)]
    [TestCase(0, 1)]
    [TestCase(26, 25)]
    public void TheSuggestionCountStaysWithinDiscordsLimit(int configured, int used)
    {
        Assert.That(GenericAutocompleteHandler<IValueProvider>.SuggestionCount(configured), Is.EqualTo(used));
    }

    [Test]
    public async Task AFailingProviderIsLoggedAndReportedAsAnError()
    {
        var logger = new Mock<IMessageLogger>();
        var services = new ServiceCollection()
            .AddSingleton(new Configuration())
            .AddSingleton(logger.Object)
            .BuildServiceProvider(); // no provider registered

        var result = await new GenericAutocompleteHandler<ToggleableRoleValueProvider>().GenerateSuggestionsAsync(
            new Mock<IInteractionContext>().Object,
            new Mock<IAutocompleteInteraction>().Object,
            new Mock<IParameterInfo>().Object,
            services);

        Assert.That(result.IsSuccess, Is.False);
        logger.Verify(l => l.Log(LogSeverity.Error, "Saphira", It.Is<string>(m => m.Contains("ToggleableRoleValueProvider")), It.IsAny<Exception?>()));
    }
}

public class ChannelPreconditionTests
{
    private static IInteractionContext Context(IMessageChannel? channel, IUser? user = null)
    {
        var context = new Mock<IInteractionContext>();
        context.SetupGet(c => c.Channel).Returns(channel!);
        context.SetupGet(c => c.User).Returns(user!);
        return context.Object;
    }

    private static Task<PreconditionResult> Check(PreconditionAttribute precondition, IInteractionContext context) =>
        precondition.CheckRequirementsAsync(context, new Mock<ICommandInfo>().Object, new Mock<IServiceProvider>().Object);

    [Test]
    public async Task TextChannelCommandsOnlyWorkInTextChannels()
    {
        Assert.Multiple(async () =>
        {
            Assert.That((await Check(new RequireTextChannel(), Context(new Mock<ITextChannel>().Object))).IsSuccess, Is.True);
            Assert.That((await Check(new RequireTextChannel(), Context(new Mock<IDMChannel>().Object))).IsSuccess, Is.False);
        });
    }

    [Test]
    public async Task CommandsOutsideATextChannelOrWithoutAUserAreRefused()
    {
        var outsideText = await Check(new RequireCommandAllowedChannel(), Context(new Mock<IDMChannel>().Object, new Mock<IUser>().Object));
        var withoutUser = await Check(new RequireCommandAllowedChannel(), Context(new Mock<ITextChannel>().Object));

        Assert.Multiple(() =>
        {
            Assert.That(outsideText.ErrorReason, Is.EqualTo("The channel does not exist."));
            Assert.That(withoutUser.ErrorReason, Is.EqualTo("The user does not exist."));
        });
    }

    [Test]
    public void EmotesAreEnteredAsText()
    {
        Assert.That(new EmoteTypeConverter().GetDiscordType(), Is.EqualTo(ApplicationCommandOptionType.String));
    }
}
