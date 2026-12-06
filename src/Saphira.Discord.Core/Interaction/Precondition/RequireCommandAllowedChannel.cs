using Discord;
using Discord.Interactions;
using Microsoft.Extensions.DependencyInjection;
using Saphira.Core;
using Saphira.Discord.Core.Entity.Guild.Member;

namespace Saphira.Discord.Core.Interaction.Precondition;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
public class RequireCommandAllowedChannel : PreconditionAttribute
{
    public override Task<PreconditionResult> CheckRequirementsAsync(
        IInteractionContext context,
        ICommandInfo commandInfo,
        IServiceProvider services
        )
    {
        if (context.Channel is not ITextChannel textChannel)
        {
            return Task.FromResult(PreconditionResult.FromError("The channel does not exist."));
        }

        if (context.User is not { } user)
        {
            return Task.FromResult(PreconditionResult.FromError("The user does not exist."));
        }

        var configuration = services.GetRequiredService<Configuration>();
        if (configuration.Channels.CommandsAllowed.Any(channel => channel == textChannel.Name) || GuildMember.IsTeamMember(user, configuration.Roles))
        {
            return Task.FromResult(PreconditionResult.FromSuccess());
        }

        return Task.FromResult(PreconditionResult.FromError("You cannot use commands in this channel."));
    }
}
