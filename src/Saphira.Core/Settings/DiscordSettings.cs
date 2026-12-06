using Microsoft.Extensions.Configuration;

namespace Saphira.Core.Settings;

public class DiscordSettings
{
    [ConfigurationKeyName("bot_token")]
    public string BotToken { get; set; } = "";

    [ConfigurationKeyName("bot_owner_id")]
    public ulong BotOwnerId { get; set; }

    /// <summary>The server Saphira runs on: commands are registered there, and DMs and submissions are posted there.</summary>
    [ConfigurationKeyName("guild_id")]
    public ulong GuildId { get; set; }
}
