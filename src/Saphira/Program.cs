using Discord;
using Discord.Interactions;
using Discord.WebSocket;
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
        Configuration configuration;

        try
        {
            configuration = Startup.LoadConfiguration(Path.Combine(Directory.GetCurrentDirectory(), "config.json"));
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or FormatException or InvalidOperationException)
        {
            Console.WriteLine($"{ex.Message} Unable to start Saphira.");
            return;
        }

        if (Startup.ValidateConfiguration(configuration) is { } problems)
        {
            Console.WriteLine(problems);
            Console.WriteLine("Unable to start Saphira.");
            return;
        }

        var client = CreateClient();
        var interactionService = new InteractionService(client.Rest);
        var serviceProvider = Startup.BuildServiceProvider(client, interactionService, configuration);

        var interactionHandler = new InteractionHandler(serviceProvider);
        await interactionHandler.InitializeAsync();

        await client.LoginAsync(TokenType.Bot, configuration.Discord.BotToken);
        await client.StartAsync();

        serviceProvider.RegisterCronjobs();
        serviceProvider.RegisterEventSubscribers();

        var cronjobScheduler = serviceProvider.GetRequiredService<CronjobScheduler>();
        cronjobScheduler.ScheduleCronjobs();

        await Task.Delay(-1);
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
