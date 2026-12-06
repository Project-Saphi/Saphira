using Discord;
using Saphira.Discord.Core.Entity.Guild.Role;

namespace Saphira.Discord.Core.Entity.Guild.Member;

public class GuildMember
{
    /// <summary>How long someone counts as new after joining, which limits what they may post.</summary>
    public static readonly TimeSpan NewUserPeriod = TimeSpan.FromHours(12);

    public static bool IsTeamMember(IUser user) => HasRole(user, GuildRole.IsTeamRole);

    public static bool IsVerified(IUser user) => HasRole(user, GuildRole.IsVerifiedRole);

    public static bool HasRole(IUser user, Func<IRole, bool> isRole) =>
        user is IGuildUser guildUser && GetRoles(guildUser).Any(isRole);

    /// <summary>The member's roles, looked up in their guild by id.</summary>
    public static IEnumerable<IRole> GetRoles(IGuildUser user) =>
        user.RoleIds.Select(user.Guild.GetRole).OfType<IRole>();

    public static bool IsNewUser(IUser user, DateTimeOffset now)
    {
        if (user is not IGuildUser { JoinedAt: { } joinedAt })
        {
            return false;
        }

        return now - joinedAt < NewUserPeriod;
    }
}
