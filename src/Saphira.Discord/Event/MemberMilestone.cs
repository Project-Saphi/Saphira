namespace Saphira.Discord.Event;

/// <summary>Every hundredth member is celebrated in the main channel.</summary>
public static class MemberMilestone
{
    public const int Step = 100;

    /// <summary>The celebration for this member count, or null when it is no milestone.</summary>
    public static string? Announcement(int memberCount) =>
        memberCount > 0 && memberCount % Step == 0
            ? $"We just reached {memberCount} members. :partying_face:"
            : null;
}
