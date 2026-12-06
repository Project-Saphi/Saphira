using Discord.Interactions;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using Saphira.Core;
using Saphira.Core.Cronjob;
using Saphira.Core.Event;
using Saphira.Core.Extensions.DependencyInjection;
using Saphira.Discord.Core.Interaction;
using Saphira.Discord.Core.Interaction.Autocompletion.ValueProvider;

namespace Saphira.Tests;

public class ConfigurationValidationTests
{
    private static Configuration Valid() => new()
    {
        BotToken = "token",
        MaxAutocompleteSuggestions = 15,
        SaphiApiBaseUrl = "https://saphi.example/",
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
        configuration.BotToken = " ";

        Assert.That(Startup.ValidateConfiguration(configuration), Does.Contain("Bot token"));
    }

    [TestCase(0)]
    [TestCase(26)]
    public void TheSuggestionCountMustBeOneDiscordAllows(int count)
    {
        var configuration = Valid();
        configuration.MaxAutocompleteSuggestions = count;

        Assert.That(Startup.ValidateConfiguration(configuration), Does.Contain("autocomplete suggestions"));
    }

    [TestCase("http://saphi.example/")]
    [TestCase("https-but-not-a-url")]
    [TestCase("")]
    public void TheApiMustBeReachedOverHttps(string url)
    {
        var configuration = Valid();
        configuration.SaphiApiBaseUrl = url;

        Assert.That(Startup.ValidateConfiguration(configuration), Does.Contain("HTTPS"));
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
            BotToken = "token",
            MaxAutocompleteSuggestions = 15,
            SaphiApiBaseUrl = "https://saphi.example/",
            MinimumLogLevel = 0, // critical only, to keep the test output quiet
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
