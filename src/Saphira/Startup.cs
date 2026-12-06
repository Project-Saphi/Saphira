using Discord;
using Discord.Interactions;
using Discord.WebSocket;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Saphira.Core;
using Saphira.Core.Cronjob;
using Saphira.Core.Extensions.Caching;
using Saphira.Core.Extensions.DependencyInjection;
using Saphira.Core.Logging;
using Saphira.Core.Security.Cooldown;
using Saphira.Core.Settings;
using Saphira.Core.Twitch;
using Saphira.Discord.Core.Entity.Guild;
using Saphira.Discord.Core.Extensions.DependencyInjection;
using Saphira.Discord.Messaging;
using Saphira.Discord.Moderation;
using Saphira.Discord.Moderation.Policy;
using Saphira.Discord.Pagination.Component;
using Saphira.Saphi.Api;
using System.Reflection;

namespace Saphira;

/// <summary>Checks the configuration and wires up the services; kept apart from <see cref="Program"/> so tests can do the same.</summary>
public static class Startup
{
    /// <summary>Reads the configuration from a JSON file; settings it leaves out keep their defaults.</summary>
    /// <exception cref="InvalidDataException">The file still has the old layout or has a key no setting has.</exception>
    /// <exception cref="InvalidOperationException">A value has the wrong type, e.g. text for a number.</exception>
    public static Configuration LoadConfiguration(string path)
    {
        var file = new ConfigurationBuilder()
            .AddJsonFile(path, optional: false)
            .Build();

        if (file["BotToken"] != null)
        {
            throw new InvalidDataException("config.json still has the old layout. Move its settings into the sections shown in config.example.json, with lowercase snake_case keys.");
        }

        var unknownKeys = FindUnknownKeys(file.GetChildren(), typeof(Configuration), "").ToList();

        if (unknownKeys.Count > 0)
        {
            throw new InvalidDataException($"config.json has settings that don't exist: {string.Join(", ", unknownKeys)}.");
        }

        return file.Get<Configuration>() ?? new Configuration();
    }

    /// <summary>
    /// The keys no setting has, as dotted paths. The binder's own check knows only the property names, not the
    /// snake_case names from <see cref="ConfigurationKeyNameAttribute"/>.
    /// </summary>
    private static IEnumerable<string> FindUnknownKeys(IEnumerable<IConfigurationSection> sections, Type type, string path)
    {
        var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanWrite)
            .ToDictionary(p => p.GetCustomAttribute<ConfigurationKeyNameAttribute>()?.Name ?? p.Name, StringComparer.OrdinalIgnoreCase);

        foreach (var section in sections)
        {
            var key = path + section.Key;

            if (!properties.TryGetValue(section.Key, out var property))
            {
                yield return key;
                continue;
            }

            var propertyType = property.PropertyType;

            if (propertyType.IsGenericType && propertyType.GetGenericTypeDefinition() == typeof(Dictionary<,>))
            {
                var valueType = propertyType.GetGenericArguments()[1];

                if (IsSettingsClass(valueType))
                {
                    foreach (var entry in section.GetChildren())
                    {
                        foreach (var unknown in FindUnknownKeys(entry.GetChildren(), valueType, $"{key}.{entry.Key}."))
                        {
                            yield return unknown;
                        }
                    }
                }
            }
            else if (IsSettingsClass(propertyType))
            {
                foreach (var unknown in FindUnknownKeys(section.GetChildren(), propertyType, key + "."))
                {
                    yield return unknown;
                }
            }
        }
    }

    private static bool IsSettingsClass(Type type) =>
        type.IsClass && type != typeof(string) && !typeof(System.Collections.IEnumerable).IsAssignableFrom(type);

    /// <summary>Why Saphira cannot start with this configuration, one problem per line, or null if it can.</summary>
    public static string? ValidateConfiguration(Configuration configuration)
    {
        var problems = FindProblems(configuration).ToList();
        return problems.Count == 0 ? null : string.Join(Environment.NewLine, problems);
    }

    private static IEnumerable<string> FindProblems(Configuration configuration)
    {
        if (string.IsNullOrWhiteSpace(configuration.Discord.BotToken))
        {
            yield return "discord.bot_token is missing in config.json.";
        }

        if (!Enum.IsDefined(configuration.Logging.MinimumLevel))
        {
            yield return $"logging.minimum_level must be one of {string.Join(", ", Enum.GetNames<LogSeverity>())}.";
        }

        if (configuration.Autocomplete.MaxSuggestions is < 1 or > 25)
        {
            yield return "autocomplete.max_suggestions must be between 1 and 25.";
        }

        if (!Uri.TryCreate(configuration.SaphiApi.BaseUrl, UriKind.Absolute, out var apiUrl) || apiUrl.Scheme != Uri.UriSchemeHttps)
        {
            yield return "saphi_api.base_url must be an HTTPS URL, since the Saphi API is only reached via HTTPS.";
        }

        var names = new Dictionary<string, string>
        {
            ["channels.main"] = configuration.Channels.Main,
            ["channels.dm_log"] = configuration.Channels.DmLog,
            ["channels.submission_feed"] = configuration.Channels.SubmissionFeed,
            ["channels.livestreams"] = configuration.Channels.Livestreams,
            ["roles.team"] = configuration.Roles.Team,
            ["roles.verified"] = configuration.Roles.Verified,
            ["roles.streaming"] = configuration.Roles.Streaming,
            ["submission_feed.look_back"] = configuration.SubmissionFeed.LookBack
        };

        foreach (var (key, value) in names.Where(n => string.IsNullOrWhiteSpace(n.Value)))
        {
            yield return $"{key} must not be empty.";
        }

        var cacheDurations = configuration.SaphiApi.CacheDurations;
        var durations = new Dictionary<string, TimeSpan>
        {
            ["pagination.timeout"] = configuration.Pagination.Timeout,
            ["submission_feed.interval"] = configuration.SubmissionFeed.Interval,
            ["saphi_api.timeout"] = configuration.SaphiApi.Timeout
        };

        foreach (var property in typeof(CacheDurationSettings).GetProperties())
        {
            durations[$"saphi_api.cache_durations.{property.GetCustomAttribute<ConfigurationKeyNameAttribute>()!.Name}"] = (TimeSpan)property.GetValue(cacheDurations)!;
        }

        foreach (var (key, value) in durations.Where(d => d.Value <= TimeSpan.Zero))
        {
            yield return $"{key} must be longer than zero.";
        }

        // Timers and Task.Delay reject longer delays, and HttpClient.Timeout rejects longer timeouts.
        var maxTimerDelay = TimeSpan.FromMilliseconds(uint.MaxValue - 1);
        var timerDurations = new Dictionary<string, TimeSpan>
        {
            ["pagination.timeout"] = configuration.Pagination.Timeout,
            ["submission_feed.interval"] = configuration.SubmissionFeed.Interval
        };

        foreach (var (key, value) in timerDurations.Where(d => d.Value > maxTimerDelay))
        {
            yield return $"{key} must not be longer than {maxTimerDelay}.";
        }

        var maxHttpTimeout = TimeSpan.FromMilliseconds(int.MaxValue);

        if (configuration.SaphiApi.Timeout > maxHttpTimeout)
        {
            yield return $"saphi_api.timeout must not be longer than {maxHttpTimeout}.";
        }

        if (configuration.BotTrap.DeleteMessageDays is < 0 or > 7)
        {
            yield return "bot_trap.delete_message_days must be between 0 and 7.";
        }

        // members who post in a regular channel must never be banned by mistake
        var botTrap = configuration.Channels.BotTrap;
        var regularChannels = names.Where(n => n.Key.StartsWith("channels.")).Select(n => n.Value)
            .Concat(configuration.Channels.CommandsAllowed);

        if (!string.IsNullOrWhiteSpace(botTrap) && regularChannels.Contains(botTrap, StringComparer.OrdinalIgnoreCase))
        {
            yield return $"channels.bot_trap must not be a channel Saphira uses otherwise, '{botTrap}' is.";
        }

        if (configuration.Members.NewUserPeriod < TimeSpan.Zero)
        {
            yield return "members.new_user_period must not be negative.";
        }

        if (configuration.Members.MilestoneStep < 1)
        {
            yield return "members.milestone_step must be at least 1.";
        }

        if (configuration.SubmissionFeed.MaxAttempts < 1)
        {
            yield return "submission_feed.max_attempts must be at least 1.";
        }

        // The cooldown service rejects a zero cooldown, which would make every command with a cooldown fail.
        if (configuration.Commands.DefaultCooldown <= TimeSpan.Zero)
        {
            yield return "commands.default_cooldown must be longer than zero.";
        }

        foreach (var (name, options) in configuration.Commands.PerCommand)
        {
            if (options.Cooldown <= TimeSpan.Zero)
            {
                yield return $"commands.per_command.{name}.cooldown must be longer than zero.";
            }

            if (options.EntriesPerPage < 1)
            {
                yield return $"commands.per_command.{name}.entries_per_page must be at least 1.";
            }
        }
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
            .AddSingleton<BotTrap>()
            .AddTransient<GuildManager>()
            .AddTransient<InviteLinkDetector>()
            .AddTransient<RestrictedContentDetector>()
            .AddTransient<MessageModerator>()
            .AddTransient<MessageContentPolicy, InviteLinkPolicy>()
            .AddTransient<MessageContentPolicy, NewMemberMediaPolicy>()
            .AddTransient<MessageContentPolicy, LivestreamEmbedPolicy>()
            .AddTransient<MessageContentPolicy, BotTrapPolicy>()
            .AddTransient<TwitchClient>()
            .AddHttpClient()
            .AddMemoryCache()
            .AddCronjobs()
            .AddEventSubscribers()
            .AddValueProviders()
            .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
    }
}
