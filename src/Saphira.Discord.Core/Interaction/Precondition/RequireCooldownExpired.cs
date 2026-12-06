using Discord;
using Discord.Interactions;
using Microsoft.Extensions.DependencyInjection;
using Saphira.Core.Security.Cooldown;
using Saphira.Discord.Core.Entity.Guild.Member;

namespace Saphira.Discord.Core.Interaction.Precondition;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
public class RequireCooldownExpired(int cooldown) : PreconditionAttribute
{
    public const string ActionName = "usage";

    public override Task<PreconditionResult> CheckRequirementsAsync(
        IInteractionContext context,
        ICommandInfo commandInfo,
        IServiceProvider services
        )
    {
        var cooldownService = services.GetRequiredService<CooldownService>();
        var registryName = cooldownService.CreateCooldownRegistryName(commandInfo.Name);

        cooldownService.EnsureRegistry(registryName, TimeSpan.FromSeconds(cooldown));

        if (context.User is not IGuildUser guildUser)
        {
            return Task.FromResult(PreconditionResult.FromError("User not found."));
        }

        if (GuildMember.IsTeamMember(guildUser))
        {
            return Task.FromResult(PreconditionResult.FromSuccess());
        }

        // checked and started at once, so parallel runs can't all pass; the interaction handler hands it back
        // if another precondition then stops the command
        if (!cooldownService.TryStartCooldown(registryName, guildUser.Id, ActionName, context.Interaction.Id))
        {
            return Task.FromResult(PreconditionResult.FromError("This command is on cooldown. Please wait a bit before using it again."));
        }

        return Task.FromResult(PreconditionResult.FromSuccess());
    }
}
