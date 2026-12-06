using Discord;
using Saphira.Discord.Core.Entity.Presence;

namespace Saphira.Discord.Livestream;

public enum RoleChange
{
    None,
    Add,
    Remove
}

/// <summary>Members have the streaming role exactly while they stream CTR.</summary>
public static class StreamingRoleRule
{
    public static RoleChange Decide(IPresence presence, bool hasRole)
    {
        var isStreaming = presence.Activities?.Any(Activity.IsCTRStream) ?? false;

        return (isStreaming, hasRole) switch
        {
            (true, false) => RoleChange.Add,
            (false, true) => RoleChange.Remove,
            _ => RoleChange.None
        };
    }
}
