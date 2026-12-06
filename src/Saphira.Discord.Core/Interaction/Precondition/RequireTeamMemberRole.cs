using Discord;
using Discord.Interactions;
using Microsoft.Extensions.DependencyInjection;
using Saphira.Core;
using Saphira.Discord.Core.Entity.Guild.Member;

namespace Saphira.Discord.Core.Interaction.Precondition;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
public class RequireTeamMemberRole : PreconditionAttribute
{
    public override Task<PreconditionResult> CheckRequirementsAsync(
        IInteractionContext context,
        ICommandInfo commandInfo,
        IServiceProvider services
        )
    {
        if (context.User is not IGuildUser guildUser)
        {
            return Task.FromResult(PreconditionResult.FromError("User not found."));
        }

        if (GuildMember.IsTeamMember(guildUser, services.GetRequiredService<Configuration>().Roles))
        {
            return Task.FromResult(PreconditionResult.FromSuccess());
        }

        return Task.FromResult(PreconditionResult.FromError("You don't have permission to use this command."));
    }
}
