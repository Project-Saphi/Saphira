using Discord;
using Discord.WebSocket;
using Saphira.Core;
using Saphira.Core.Event;
using Saphira.Core.Extensions.DependencyInjection;
using Saphira.Core.Logging;
using Saphira.Discord.Messaging;
using Saphira.Discord.Moderation;

namespace Saphira.Discord.Event;

/// <summary>Logs direct messages and moderates server messages by the <see cref="MessageContentPolicy"/>s.</summary>
[AutoRegister]
public class MessageReceivedEventSubscriber(
    DiscordSocketClient client,
    Configuration configuration,
    MessageModerator moderator,
    BotTrap botTrap,
    IMessageLogger logger
    ) : IEventSubscriber
{
    private bool _isRegistered = false;

    public void Register()
    {
        if (_isRegistered) return;

        client.MessageReceived += HandleMessageReceivedAsync;
        _isRegistered = true;
    }

    public void Unregister()
    {
        if (!_isRegistered) return;

        client.MessageReceived -= HandleMessageReceivedAsync;
        _isRegistered = false;
    }

    private async Task HandleMessageReceivedAsync(SocketMessage message)
    {
        if (DirectMessageLog.ShouldLog(message))
        {
            await LogDirectMessageAsync(message);
        }

        await ModerateAsync(message, moderator.Decide(message));
    }

    private async Task ModerateAsync(IMessage message, ModerationDecision decision)
    {
        if (decision.Ban && message.Channel is ITextChannel channel)
        {
            await botTrap.BanAsync(message, channel, decision.Warning!);
            return;
        }

        if (decision.SuppressEmbeds && message is IUserMessage userMessage)
        {
            await userMessage.ModifyAsync(m => m.Flags = MessageFlags.SuppressEmbeds);
            logger.Log(LogSeverity.Verbose, "Saphira", $"Suppressed embeds for message {message.Id}");
        }

        if (!decision.Remove)
        {
            return;
        }

        await message.DeleteAsync();

        if (decision.Warning != null)
        {
            await message.Channel.SendMessageAsync(embed: new WarningAlertEmbedBuilder(decision.Warning).Build());
        }

        logger.Log(LogSeverity.Verbose, "Saphira", $"Deleted message {message.Id} from {message.Author.GlobalName} ({message.Author.Id}) by {decision.Policy}");
    }

    private async Task LogDirectMessageAsync(IMessage message)
    {
        var guild = client.Guilds.FirstOrDefault(g => g.Id == configuration.Discord.GuildId);

        if (guild == null)
        {
            logger.Log(LogSeverity.Error, "Saphira", $"Saphira is not in the server with ID {configuration.Discord.GuildId}. Unable to log Saphira's DMs.");
            return;
        }

        var targetChannel = guild.Channels.FirstOrDefault(c => c.Name == configuration.Channels.DmLog);

        if (targetChannel == null)
        {
            logger.Log(LogSeverity.Error, "Saphira", $"The channel {configuration.Channels.DmLog} does not exist. Unable to log Saphira's DMs.");
            return;
        }

        if (targetChannel is not ITextChannel dmLogChannel)
        {
            logger.Log(LogSeverity.Error, "Saphira", $"The channel {configuration.Channels.DmLog} is not a text channel. Unable to log Saphira's DMs.");
            return;
        }

        await dmLogChannel.SendMessageAsync(DirectMessageLog.Format(message));
    }
}
