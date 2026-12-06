using Discord;
using Saphira.Core.Settings;

namespace Saphira.Discord.Core.Entity.Guild.Member;

public class GuildMember
{
    public static bool IsTeamMember(IUser user, RoleSettings roles) => HasRole(user, roles.Team);

    public static bool IsVerified(IUser user, RoleSettings roles) => HasRole(user, roles.Verified);

    /// <summary>Whether the user is a server member with the role of this name; role names are case sensitive.</summary>
    public static bool HasRole(IUser user, string roleName) =>
        user is IGuildUser guildUser && GetRoles(guildUser).Any(role => role.Name == roleName);

    /// <summary>The member's roles, looked up in their guild by id.</summary>
    public static IEnumerable<IRole> GetRoles(IGuildUser user) =>
        user.RoleIds.Select(user.Guild.GetRole).OfType<IRole>();

    /// <summary>Whether the user joined the server less than <paramref name="newUserPeriod"/> ago.</summary>
    public static bool IsNewUser(IUser user, DateTimeOffset now, TimeSpan newUserPeriod)
    {
        if (user is not IGuildUser { JoinedAt: { } joinedAt })
        {
            return false;
        }

        return now - joinedAt < newUserPeriod;
    }
}
