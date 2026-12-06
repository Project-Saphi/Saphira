using Microsoft.Extensions.Configuration;

namespace Saphira.Core.Settings;

/// <summary>The trap channel itself is <see cref="ChannelSettings.BotTrap"/>.</summary>
public class BotTrapSettings
{
    /// <summary>How many days of the banned user's messages are deleted with the ban, from 0 to 7.</summary>
    [ConfigurationKeyName("delete_message_days")]
    public int DeleteMessageDays { get; set; } = 1;
}
