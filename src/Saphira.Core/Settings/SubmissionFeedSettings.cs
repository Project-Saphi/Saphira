using Microsoft.Extensions.Configuration;

namespace Saphira.Core.Settings;

public class SubmissionFeedSettings
{
    /// <summary>How often new submissions are fetched and posted.</summary>
    [ConfigurationKeyName("interval")]
    public TimeSpan Interval { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// How far back each run looks, in the Saphi API's format (e.g. "10m"). Comfortably more than one interval: runs
    /// are skipped while a slow one is still posting, so this also has to cover those. What was posted already is told
    /// apart by id.
    /// </summary>
    [ConfigurationKeyName("look_back")]
    public string LookBack { get; set; } = "10m";

    /// <summary>
    /// How often a submission may fail to post before it is skipped. The feed posts in order, so a submission that
    /// keeps failing holds back every newer one, and those could age out of the look-back window meanwhile.
    /// </summary>
    [ConfigurationKeyName("max_attempts")]
    public int MaxAttempts { get; set; } = 2;
}
