using Discord;
using Discord.Interactions;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using Saphira.Core;
using Saphira.Core.Cronjob;
using Saphira.Core.Event;
using Saphira.Core.Extensions.DependencyInjection;
using Saphira.Discord.Core.Interaction;
using Saphira.Discord.Core.Interaction.Autocompletion.ValueProvider;
using System.Text.Json;

namespace Saphira.Tests;

public class ConfigurationValidationTests
{
    private static Configuration Valid() => new()
    {
        Discord = { BotToken = "token" },
        SaphiApi = { BaseUrl = "https://saphi.example/" }
    };

    [Test]
    public void AValidConfigurationPasses()
    {
        Assert.That(Startup.ValidateConfiguration(Valid()), Is.Null);
    }

    [Test]
    public void ABotTokenIsRequired()
    {
        var configuration = Valid();
        configuration.Discord.BotToken = " ";

        Assert.That(Startup.ValidateConfiguration(configuration), Does.Contain("discord.bot_token"));
    }

    [TestCase(0)]
    [TestCase(26)]
    public void TheSuggestionCountMustBeOneDiscordAllows(int count)
    {
        var configuration = Valid();
        configuration.Autocomplete.MaxSuggestions = count;

        Assert.That(Startup.ValidateConfiguration(configuration), Does.Contain("autocomplete.max_suggestions"));
    }

    [TestCase("http://saphi.example/")]
    [TestCase("https-but-not-a-url")]
    [TestCase("")]
    public void TheApiMustBeReachedOverHttps(string url)
    {
        var configuration = Valid();
        configuration.SaphiApi.BaseUrl = url;

        Assert.That(Startup.ValidateConfiguration(configuration), Does.Contain("HTTPS"));
    }

    [Test]
    public void ChannelAndRoleNamesMustNotBeEmpty()
    {
        var configuration = Valid();
        configuration.Channels.Livestreams = "";
        configuration.Roles.Team = " ";

        Assert.That(Startup.ValidateConfiguration(configuration), Does.Contain("channels.livestreams must not be empty")
            .And.Contain("roles.team must not be empty"));
    }

    [Test]
    public void TimeoutsIntervalsAndCacheDurationsMustBePositive()
    {
        var configuration = Valid();
        configuration.Pagination.Timeout = TimeSpan.Zero;
        configuration.SubmissionFeed.Interval = TimeSpan.FromMinutes(-1);
        configuration.SaphiApi.CacheDurations.Track = TimeSpan.Zero;

        Assert.That(Startup.ValidateConfiguration(configuration), Does.Contain("pagination.timeout")
            .And.Contain("submission_feed.interval")
            .And.Contain("saphi_api.cache_durations.track"));
    }

    [Test]
    public void CommandSettingsMustBeUsable()
    {
        var configuration = Valid();
        configuration.Commands.DefaultCooldown = TimeSpan.FromSeconds(-1);
        configuration.Commands.PerCommand["leaderboard"].EntriesPerPage = 0;
        configuration.Commands.PerCommand["tracks"].Cooldown = TimeSpan.FromSeconds(-1);

        Assert.That(Startup.ValidateConfiguration(configuration), Does.Contain("commands.default_cooldown")
            .And.Contain("commands.per_command.leaderboard.entries_per_page")
            .And.Contain("commands.per_command.tracks.cooldown"));
    }

    [Test]
    public void CooldownsMustBeLongerThanZero()
    {
        var configuration = Valid();
        configuration.Commands.DefaultCooldown = TimeSpan.Zero;
        configuration.Commands.PerCommand["tracks"].Cooldown = TimeSpan.Zero;

        Assert.That(Startup.ValidateConfiguration(configuration), Does.Contain("commands.default_cooldown")
            .And.Contain("commands.per_command.tracks.cooldown"));
    }

    [Test]
    public void TimeoutsAndIntervalsMustNotExceedWhatTimersAllow()
    {
        var configuration = Valid();
        configuration.Pagination.Timeout = TimeSpan.FromDays(60);
        configuration.SubmissionFeed.Interval = TimeSpan.FromDays(60);
        configuration.SaphiApi.Timeout = TimeSpan.FromDays(30);

        Assert.That(Startup.ValidateConfiguration(configuration), Does.Contain("pagination.timeout")
            .And.Contain("submission_feed.interval")
            .And.Contain("saphi_api.timeout"));
    }

    [Test]
    public void TheLogLevelMustExist()
    {
        var configuration = Valid();
        configuration.Logging.MinimumLevel = (global::Discord.LogSeverity)42;

        Assert.That(Startup.ValidateConfiguration(configuration), Does.Contain("logging.minimum_level"));
    }

    [TestCase(-1)]
    [TestCase(8)]
    public void TheBotTrapDeletesUpToAWeekOfMessages(int days)
    {
        var configuration = Valid();
        configuration.BotTrap.DeleteMessageDays = days;

        Assert.That(Startup.ValidateConfiguration(configuration), Does.Contain("bot_trap.delete_message_days"));
    }

    [TestCase("general")]
    [TestCase("bot-spam")]
    public void TheBotTrapCannotBeARegularChannel(string channel)
    {
        var configuration = Valid();
        configuration.Channels.CommandsAllowed = ["bot-spam"];
        configuration.Channels.BotTrap = channel;

        Assert.That(Startup.ValidateConfiguration(configuration), Does.Contain("channels.bot_trap"));
    }

    [Test]
    public void TheBotTrapIsOffByDefault()
    {
        Assert.That(new Configuration().Channels.BotTrap, Is.Empty);
    }

    [Test]
    public void EveryProblemIsReportedOnItsOwnLine()
    {
        var configuration = Valid();
        configuration.Discord.BotToken = "";
        configuration.Members.MilestoneStep = 0;
        configuration.SubmissionFeed.MaxAttempts = 0;

        Assert.That(Startup.ValidateConfiguration(configuration)!.Split(Environment.NewLine), Has.Length.EqualTo(3));
    }
}

public class ConfigurationLoadingTests
{
    private string _path = null!;

    [SetUp]
    public void SetUp() => _path = Path.Combine(Path.GetTempPath(), $"saphira-config-{Guid.NewGuid()}.json");

    [TearDown]
    public void TearDown() => File.Delete(_path);

    private Configuration Load(string json)
    {
        File.WriteAllText(_path, json);
        return Startup.LoadConfiguration(_path);
    }

    private static string ExampleConfiguration()
    {
        var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);

        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "Saphira.sln")))
        {
            directory = directory.Parent;
        }

        return Path.Combine(directory?.FullName ?? throw new DirectoryNotFoundException("Saphira.sln not found"), "src", "Saphira", "config.example.json");
    }

    [Test]
    public void SettingsLeftOutKeepTheirDefaults()
    {
        var configuration = Load("""{ "discord": { "bot_token": "token" }, "pagination": { "timeout": "00:05:00" } }""");

        Assert.Multiple(() =>
        {
            Assert.That(configuration.Discord.BotToken, Is.EqualTo("token"));
            Assert.That(configuration.Pagination.Timeout, Is.EqualTo(TimeSpan.FromMinutes(5)));
            Assert.That(configuration.Channels.Main, Is.EqualTo("general"));
            Assert.That(configuration.SaphiApi.CacheDurations.Track, Is.EqualTo(TimeSpan.FromHours(1)));
        });
    }

    [Test]
    public void AConfiguredCommandKeepsTheDefaultsItLeavesOut()
    {
        var configuration = Load("""{ "commands": { "per_command": { "Leaderboard": { "cooldown": "00:01:00" }, "ping": { "cooldown": "00:00:05" } } } }""");

        Assert.Multiple(() =>
        {
            Assert.That(configuration.Commands.CooldownOf("leaderboard"), Is.EqualTo(TimeSpan.FromMinutes(1)));
            Assert.That(configuration.Commands.For("leaderboard").EntriesPerPage, Is.EqualTo(40));
            Assert.That(configuration.Commands.CooldownOf("ping"), Is.EqualTo(TimeSpan.FromSeconds(5)));
            Assert.That(configuration.Commands.CooldownOf("tracks"), Is.EqualTo(TimeSpan.FromSeconds(30)));
        });
    }

    [Test]
    public void ListsHoldOnlyTheConfiguredItems()
    {
        var configuration = Load("""{ "roles": { "toggleable": ["WR Feed"] }, "channels": { "commands_allowed": ["bot-spam"] } }""");

        Assert.Multiple(() =>
        {
            Assert.That(configuration.Roles.Toggleable, Is.EqualTo(new[] { "WR Feed" }));
            Assert.That(configuration.Channels.CommandsAllowed, Is.EqualTo(new[] { "bot-spam" }));
        });
    }

    [TestCase("\"Warning\"", LogSeverity.Warning)]
    [TestCase("1", LogSeverity.Error)]
    public void TheLogLevelCanBeANameOrANumber(string level, LogSeverity expected)
    {
        Assert.That(Load($$"""{ "logging": { "minimum_level": {{level}} } }""").Logging.MinimumLevel, Is.EqualTo(expected));
    }

    [Test]
    public void KeysAreLowercaseSnakeCase()
    {
        var configuration = Load("""{ "saphi_api": { "base_url": "https://saphi.example/", "cache_durations": { "player_pb": "00:02:00" } } }""");

        Assert.Multiple(() =>
        {
            Assert.That(configuration.SaphiApi.BaseUrl, Is.EqualTo("https://saphi.example/"));
            Assert.That(configuration.SaphiApi.CacheDurations.PlayerPB, Is.EqualTo(TimeSpan.FromMinutes(2)));
        });
    }

    [TestCase("""{ "SaphiApi": { "BaseUrl": "https://saphi.example/" } }""")]
    [TestCase("""{ "pagination": { "time_out": "00:05:00" } }""")]
    public void AnUnknownKeyIsRejected(string json)
    {
        Assert.That(() => Load(json), Throws.TypeOf<InvalidDataException>());
    }

    [Test]
    public void UnknownKeysAreNamedByTheirPath()
    {
        Assert.That(() => Load("""{ "pagination": { "time_out": "00:05:00" }, "commands": { "per_command": { "tracks": { "page_size": 5 } } } }"""),
            Throws.TypeOf<InvalidDataException>().With.Message.Contains("pagination.time_out").And.Message.Contains("commands.per_command.tracks.page_size"));
    }

    [Test]
    public void TheOldLayoutIsRejected()
    {
        Assert.That(() => Load("""{ "BotToken": "token", "SaphiApiBaseUrl": "https://saphi.example/" }"""),
            Throws.TypeOf<InvalidDataException>().With.Message.Contains("old layout"));
    }

    [Test]
    public void TheExampleConfigurationIsValid()
    {
        Assert.That(Startup.ValidateConfiguration(Startup.LoadConfiguration(ExampleConfiguration())), Is.Null);
    }

    /// <summary>The example documents the defaults, so it must not drift from them.</summary>
    [Test]
    public void TheExampleConfigurationShowsTheDefaults()
    {
        var example = Startup.LoadConfiguration(ExampleConfiguration());

        // what has no default: secrets, the server and the lists
        var defaults = new Configuration
        {
            Discord = example.Discord,
            Channels = { CommandsAllowed = example.Channels.CommandsAllowed },
            Roles = { Toggleable = example.Roles.Toggleable },
            SaphiApi = { BaseUrl = example.SaphiApi.BaseUrl, ApiKey = example.SaphiApi.ApiKey }
        };

        Assert.That(JsonSerializer.Serialize(example), Is.EqualTo(JsonSerializer.Serialize(defaults)));
    }
}

/// <summary>
/// Wires up the real services, as the bot does at startup, without connecting to Discord. A missing registration
/// fails here instead of when the bot starts or a command first runs.
/// </summary>
public class StartupTests
{
    private DiscordSocketClient _client = null!;
    private InteractionService _interactions = null!;
    private ServiceProvider _services = null!;

    [SetUp]
    public void SetUp()
    {
        _client = new DiscordSocketClient();
        _interactions = new InteractionService(_client.Rest);
        _services = Startup.BuildServiceProvider(_client, _interactions, new Configuration
        {
            Discord = { BotToken = "token" },
            SaphiApi = { BaseUrl = "https://saphi.example/" },
            Logging = { MinimumLevel = LogSeverity.Critical } // to keep the test output quiet
        });
    }

    [TearDown]
    public async Task TearDown()
    {
        await _services.DisposeAsync();
        _interactions.Dispose();
        await _client.DisposeAsync();
    }

    private IEnumerable<Type> SaphiraTypes() =>
        _services.GetRequiredService<Application>().LoadAssemblies()
            .Where(a => !a.GetName().Name!.EndsWith(".Tests"))
            .SelectMany(a => a.GetTypes())
            .Where(t => t is { IsClass: true, IsAbstract: false, ContainsGenericParameters: false });

    [Test]
    public void EveryCronjobIsRegisteredWithTheScheduler()
    {
        _services.RegisterCronjobs();

        var expected = SaphiraTypes()
            .Where(t => typeof(ICronjob).IsAssignableFrom(t) && t.IsDefined(typeof(AutoRegisterAttribute), false));

        Assert.That(_services.GetRequiredService<CronjobScheduler>().Cronjobs.Select(c => c.GetType()), Is.EquivalentTo(expected).And.Not.Empty);
    }

    [Test]
    public void EveryEventSubscriberCanBeCreated()
    {
        var subscribers = SaphiraTypes()
            .Where(t => typeof(IEventSubscriber).IsAssignableFrom(t) && t.IsDefined(typeof(AutoRegisterAttribute), false))
            .ToList();

        Assert.That(subscribers, Is.Not.Empty);
        Assert.That(() => _services.RegisterEventSubscribers(), Throws.Nothing);
    }

    [Test]
    public void EveryValueProviderCanBeCreated()
    {
        var providers = SaphiraTypes()
            .Where(t => typeof(IValueProvider).IsAssignableFrom(t) && t.IsDefined(typeof(AutoRegisterAttribute), false))
            .ToList();

        Assert.Multiple(() =>
        {
            Assert.That(providers, Is.Not.Empty);
            foreach (var provider in providers)
            {
                Assert.That(_services.GetService(provider), Is.Not.Null, provider.Name);
            }
        });
    }

    [Test]
    public async Task EverySlashCommandIsLoadedAndItsModuleCanBeCreated()
    {
        await new InteractionHandler(_services).InitializeAsync();

        var modules = SaphiraTypes().Where(t => typeof(IInteractionModuleBase).IsAssignableFrom(t)).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(_interactions.SlashCommands, Is.Not.Empty);
            Assert.That(modules, Is.Not.Empty);
            foreach (var module in modules)
            {
                Assert.That(() => ActivatorUtilities.CreateInstance(_services, module), Throws.Nothing, module.Name);
            }
        });
    }
}
