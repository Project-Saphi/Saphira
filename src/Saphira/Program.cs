using Discord;
using Discord.Interactions;
using Discord.WebSocket;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Saphira.Core;
using Saphira.Core.Cronjob;
using Saphira.Core.Extensions.DependencyInjection;
using Saphira.Discord.Core.Interaction;

namespace Saphira;

public class Program
{
    public static async Task Main()
    {
        var configuration = BuildConfiguration();

        if (Startup.ValidateConfiguration(configuration) is { } error)
        {
            Console.WriteLine($"{error} Unable to start Saphira.");
            return;
        }

        var client = CreateClient();
        var interactionService = new InteractionService(client.Rest);
        var serviceProvider = Startup.BuildServiceProvider(client, interactionService, configuration);

        var interactionHandler = new InteractionHandler(serviceProvider);
        await interactionHandler.InitializeAsync();

        await client.LoginAsync(TokenType.Bot, configuration.BotToken);
        await client.StartAsync();

        serviceProvider.RegisterCronjobs();
        serviceProvider.RegisterEventSubscribers();

        var cronjobScheduler = serviceProvider.GetRequiredService<CronjobScheduler>();
        cronjobScheduler.ScheduleCronjobs();

        await Task.Delay(-1);
    }

    private static Configuration BuildConfiguration()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("config.json", optional: false, reloadOnChange: true)
            .Build();

        return configuration.Get<Configuration>() ?? throw new Exception("Failed to load configuration from config.json");
    }

    private static DiscordSocketClient CreateClient()
    {
        var clientConfig = new DiscordSocketConfig
        {
            AuditLogCacheSize = 0,
            GatewayIntents = GatewayIntents.Guilds | GatewayIntents.GuildMembers | GatewayIntents.GuildMessages | GatewayIntents.MessageContent | GatewayIntents.GuildPresences | GatewayIntents.DirectMessages,
            MessageCacheSize = 100
        };

        return new DiscordSocketClient(clientConfig);
    }
}
