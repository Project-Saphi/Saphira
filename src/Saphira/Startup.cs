using Discord.Interactions;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using Saphira.Core;
using Saphira.Core.Cronjob;
using Saphira.Core.Extensions.Caching;
using Saphira.Core.Extensions.DependencyInjection;
using Saphira.Core.Logging;
using Saphira.Core.Security.Cooldown;
using Saphira.Core.Twitch;
using Saphira.Discord.Core.Entity.Guild;
using Saphira.Discord.Core.Extensions.DependencyInjection;
using Saphira.Discord.Messaging;
using Saphira.Discord.Moderation;
using Saphira.Discord.Moderation.Policy;
using Saphira.Discord.Pagination.Component;
using Saphira.Saphi.Api;

namespace Saphira;

/// <summary>Checks the configuration and wires up the services; kept apart from <see cref="Program"/> so tests can do the same.</summary>
public static class Startup
{
    /// <summary>Why Saphira cannot start with this configuration, or null if it can.</summary>
    public static string? ValidateConfiguration(Configuration configuration)
    {
        if (string.IsNullOrWhiteSpace(configuration.BotToken))
        {
            return "Bot token is missing in config.json.";
        }

        if (configuration.MaxAutocompleteSuggestions < 1 || configuration.MaxAutocompleteSuggestions > 25)
        {
            return "The number of autocomplete suggestions must be between 1 and 25.";
        }

        if (!Uri.TryCreate(configuration.SaphiApiBaseUrl, UriKind.Absolute, out var apiUrl) || apiUrl.Scheme != Uri.UriSchemeHttps)
        {
            return "Connection to the Saphi API can only be established via HTTPS.";
        }

        return null;
    }

    public static ServiceProvider BuildServiceProvider(
        DiscordSocketClient discordSocketClient,
        InteractionService interactionService,
        Configuration botConfiguration
        )
    {
        return new ServiceCollection()
            .AddSingleton(discordSocketClient)
            .AddSingleton(interactionService)
            .AddSingleton(botConfiguration)
            .AddSingleton(TimeProvider.System)
            .AddSingleton<CacheInvalidationService>()
            .AddSingleton<ISaphiApiClient, SaphiApiClient>()
            .AddSingleton<SaphiCatalog>()
            .AddSingleton<IMessageLogger, ConsoleMessageLogger>()
            .AddSingleton<CronjobScheduler>()
            .AddSingleton<PaginationComponentHandler>()
            .AddSingleton<CooldownService>()
            .AddSingleton<Application>()
            .AddTransient<GuildManager>()
            .AddTransient<InviteLinkDetector>()
            .AddTransient<RestrictedContentDetector>()
            .AddTransient<MessageModerator>()
            .AddTransient<MessageContentPolicy, InviteLinkPolicy>()
            .AddTransient<MessageContentPolicy, NewMemberMediaPolicy>()
            .AddTransient<MessageContentPolicy, LivestreamEmbedPolicy>()
            .AddTransient<TwitchClient>()
            .AddHttpClient()
            .AddMemoryCache()
            .AddCronjobs()
            .AddEventSubscribers()
            .AddValueProviders()
            .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
    }
}
