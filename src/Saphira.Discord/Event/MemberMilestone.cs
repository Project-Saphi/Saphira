namespace Saphira.Discord.Event;

/// <summary>Every member count divisible by the step, e.g. every hundredth, is celebrated in the main channel.</summary>
public static class MemberMilestone
{
    /// <summary>The celebration for this member count, or null when it is no milestone.</summary>
    public static string? Announcement(int memberCount, int step) =>
        memberCount > 0 && memberCount % step == 0
            ? $"We just reached {memberCount} members. :partying_face:"
            : null;
}
