using Discord;
using Discord.Interactions;
using Discord.WebSocket;
using Saphira.Core;
using Saphira.Core.Logging;
using Saphira.Discord.Core.Interaction.Precondition;
using Saphira.Discord.Interaction.SlashCommand.Metadata;
using Saphira.Discord.Messaging;
using Saphira.Saphi.Api;
using System.Text;

namespace Saphira.Discord.Interaction.SlashCommand;

[RequireTextChannel]
[RequireCommandAllowedChannel]
public class VerifyCommand(ISaphiApiClient client, IMessageLogger logger, Configuration configuration) : BaseCommand
{
    public override SlashCommandMetadata GetMetadata()
    {
        return new SlashCommandMetadata(
            "/verify",
            "Let Saphira guide you through the verification process"
        );
    }

    [CommandContextType(InteractionContextType.Guild)]
    [SlashCommand("verify", "Verify yourself")]
    public async Task HandleCommand()
    {
        await DeferAsync();

        var verifiedRole = Context.Guild.Roles.FirstOrDefault(r => r.Name == configuration.Roles.Verified);

        if (verifiedRole == null)
        {
            var errorAlert = new ErrorAlertEmbedBuilder($"The {MessageTextFormat.Bold(configuration.Roles.Verified)} role does not exist on this server.");
            await FollowupAsync(embed: errorAlert.Build());
            return;
        }

        if (Context.User is not SocketGuildUser guildUser)
        {
            var errorAlert = new ErrorAlertEmbedBuilder("User not found.");
            await FollowupAsync(embed: errorAlert.Build());
            return;
        }

        if (guildUser.Roles.Contains(verifiedRole))
        {
            var infoAlert = new InfoAlertEmbedBuilder($"You are already verified.");
            await FollowupAsync(embed: infoAlert.Build());
            return;
        }

        var playerResult = await client.SearchPlayersAsync(discordId: guildUser.Id, forceRefresh: true);

        if (!playerResult.Success || playerResult.Response == null || playerResult.Response.Data.Count == 0)
        {
            await ShowVerificationInstructions(guildUser);
            return;
        }

        await VerifyUser(guildUser, verifiedRole, playerResult.Response.Data.First().Name);
    }

    private async Task ShowVerificationInstructions(SocketGuildUser guildUser)
    {
        var profileUrl = client.ToAbsoluteUrl("/user/edit-profile");
        var profileLink = profileUrl != null ? MessageTextFormat.MaskedLink("user profile", profileUrl) : "user profile";

        var instructions = new StringBuilder()
            .AppendLine($":book: {MessageTextFormat.Bold("Verification Instructions")}")
            .AppendLine("")
            .AppendLine($"To verify yourself, please enter your Discord ID in your {profileLink} on the website.")
            .AppendLine($"Your Discord ID is {MessageTextFormat.Code(guildUser.Id.ToString())}.")
            .AppendLine("")
            .AppendLine($"After entering your Discord ID in your user profile, run {MessageTextFormat.Code("/verify")} again.");

        var instructionsAlert = new InfoAlertEmbedBuilder(instructions.ToString());
        await FollowupAsync(embed: instructionsAlert.Build());
    }

    private async Task VerifyUser(SocketGuildUser guildUser, SocketRole verifiedRole, string playerName)
    {
        try
        {
            await guildUser.AddRoleAsync(verifiedRole);

            var successAlert = new SuccessAlertEmbedBuilder($"You are now verified as {MessageTextFormat.Bold(playerName)}.");
            await FollowupAsync(embed: successAlert.Build());

            logger.Log(LogSeverity.Info, Context.User.Username, $"Verified user {guildUser.Username} ({guildUser.Id}) as Saphi player {playerName}");
        }
        catch (Exception ex)
        {
            var errorAlert = new ErrorAlertEmbedBuilder($"Failed to verify you: {ex.Message}");
            await FollowupAsync(embed: errorAlert.Build());
        }
    }
}
