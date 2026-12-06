using Microsoft.Extensions.Configuration;

namespace Saphira.Core.Settings;

public class MemberSettings
{
    /// <summary>How long someone counts as new after joining; new members that aren't verified may not post media.</summary>
    [ConfigurationKeyName("new_user_period")]
    public TimeSpan NewUserPeriod { get; set; } = TimeSpan.FromHours(12);

    /// <summary>Every member count divisible by this is celebrated in the main channel.</summary>
    [ConfigurationKeyName("milestone_step")]
    public int MilestoneStep { get; set; } = 100;
}
