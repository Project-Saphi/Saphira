using Discord;
using Discord.Interactions;
using Saphira.Discord.Interaction.SlashCommand.Metadata;
using Saphira.Discord.Messaging;

namespace Saphira.Discord.Interaction.SlashCommand;

public abstract class BaseCommand : InteractionModuleBase<SocketInteractionContext>
{
    public abstract SlashCommandMetadata GetMetadata();

    /// <summary>
    /// Sends a Components V2 card. Such a message cannot carry embeds or plain content.
    /// Unlike in embeds, mentions in a card's text would ping, so they are disabled.
    /// </summary>
    protected Task FollowupCardAsync(MessageComponent components) =>
        FollowupAsync(components: components, flags: MessageFlags.ComponentsV2, allowedMentions: AllowedMentions.None);

    /// <summary>Sends an embed, with optional controls below it such as page buttons.</summary>
    protected Task FollowupEmbedAsync(Embed embed, MessageComponent? components = null) =>
        FollowupAsync(embed: embed, components: components, allowedMentions: AllowedMentions.None);

    protected Task FollowupErrorAsync(string message) =>
        FollowupAsync(embed: new ErrorAlertEmbedBuilder(message).Build());

    protected Task FollowupWarningAsync(string message) =>
        FollowupAsync(embed: new WarningAlertEmbedBuilder(message).Build());

    protected Task FollowupInfoAsync(string message) =>
        FollowupAsync(embed: new InfoAlertEmbedBuilder(message).Build());
}

