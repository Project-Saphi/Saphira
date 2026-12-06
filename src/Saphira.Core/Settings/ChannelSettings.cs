using Microsoft.Extensions.Configuration;

namespace Saphira.Core.Settings;

/// <summary>The server's channels Saphira uses, by name.</summary>
public class ChannelSettings
{
    /// <summary>Where member milestones are celebrated and Saphira introduces herself after joining.</summary>
    [ConfigurationKeyName("main")]
    public string Main { get; set; } = "general";

    /// <summary>Where the DMs Saphira receives are logged.</summary>
    [ConfigurationKeyName("dm_log")]
    public string DmLog { get; set; } = "saphira-dms";

    [ConfigurationKeyName("submission_feed")]
    public string SubmissionFeed { get; set; } = "submissions";

    [ConfigurationKeyName("livestreams")]
    public string Livestreams { get; set; } = "livestreams";

    /// <summary>Where members may use commands; the team may use them anywhere.</summary>
    [ConfigurationKeyName("commands_allowed")]
    public List<string> CommandsAllowed { get; set; } = [];
}
