using Microsoft.Extensions.Configuration;
using Saphira.Core.Settings;

namespace Saphira.Core;

/// <summary>
/// The settings from config.json. Every section has defaults, so config.json only needs the secrets, the server and
/// whatever differs from the defaults. Lists have no defaults: the binder would add the configured items to them.
/// </summary>
public class Configuration
{
    [ConfigurationKeyName("discord")]
    public DiscordSettings Discord { get; set; } = new();

    [ConfigurationKeyName("logging")]
    public LoggingSettings Logging { get; set; } = new();

    [ConfigurationKeyName("channels")]
    public ChannelSettings Channels { get; set; } = new();

    [ConfigurationKeyName("roles")]
    public RoleSettings Roles { get; set; } = new();

    [ConfigurationKeyName("members")]
    public MemberSettings Members { get; set; } = new();

    [ConfigurationKeyName("bot_trap")]
    public BotTrapSettings BotTrap { get; set; } = new();

    [ConfigurationKeyName("commands")]
    public CommandSettings Commands { get; set; } = new();

    [ConfigurationKeyName("autocomplete")]
    public AutocompleteSettings Autocomplete { get; set; } = new();

    [ConfigurationKeyName("pagination")]
    public PaginationSettings Pagination { get; set; } = new();

    [ConfigurationKeyName("submission_feed")]
    public SubmissionFeedSettings SubmissionFeed { get; set; } = new();

    [ConfigurationKeyName("saphi_api")]
    public SaphiApiSettings SaphiApi { get; set; } = new();
}
