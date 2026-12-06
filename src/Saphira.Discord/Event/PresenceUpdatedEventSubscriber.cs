using Discord;
using Discord.WebSocket;
using Saphira.Core;
using Saphira.Core.Event;
using Saphira.Core.Extensions.DependencyInjection;
using Saphira.Core.Logging;
using Saphira.Core.Twitch;
using Saphira.Discord.Core.Entity.Guild.Role;
using Saphira.Discord.Livestream;

namespace Saphira.Discord.Event;

/// <summary>Announces new CTR streams and keeps the streaming role in step, as the livestream rules decide.</summary>
[AutoRegister]
public class PresenceUpdatedEventSubscriber(DiscordSocketClient client, Configuration configuration, TwitchClient twitchClient, IMessageLogger logger, TimeProvider time) : IEventSubscriber
{
    private bool _isRegistered = false;

    public void Register()
    {
        if (_isRegistered) return;

        client.PresenceUpdated += HandlePresenceUpdatedAsync;
        _isRegistered = true;
    }

    public void Unregister()
    {
        if (!_isRegistered) return;

        client.PresenceUpdated -= HandlePresenceUpdatedAsync;
        _isRegistered = false;
    }

    private async Task HandlePresenceUpdatedAsync(SocketUser user, SocketPresence oldPresence, SocketPresence newPresence)
    {
        if (user is not SocketGuildUser guildUser)
        {
            return;
        }

        var stream = LivestreamAnnouncement.FindNewStream(oldPresence, newPresence);

        if (stream != null)
        {
            await AnnounceAsync(guildUser, stream);
        }

        await UpdateStreamingRoleAsync(guildUser, newPresence);
    }

    private async Task AnnounceAsync(SocketGuildUser guildUser, StreamingGame stream)
    {
        var channel = guildUser.Guild.Channels.FirstOrDefault(c => c.Name == configuration.LivestreamsChannel);

        if (channel == null)
        {
            logger.Log(LogSeverity.Error, "Saphira", $"No channel {configuration.LivestreamsChannel} exists. Unable to post new livestreams.");
            return;
        }

        if (channel is not ITextChannel livestreamsChannel)
        {
            logger.Log(LogSeverity.Error, "Saphira", $"The channel {configuration.LivestreamsChannel} is not a text channel. Unable to post new livestreams.");
            return;
        }

        var embed = LivestreamAnnouncement.BuildEmbed(guildUser, stream, time.GetUtcNow());
        var twitchAccount = LivestreamAnnouncement.FindTwitchAccount(stream);
        var preview = twitchAccount != null ? await twitchClient.FetchStreamPreview(twitchAccount) : null;

        if (preview == null)
        {
            await livestreamsChannel.SendMessageAsync(embed: embed.Build());
            return;
        }

        using var attachment = new FileAttachment(preview, "thumbnail.jpg");
        embed.WithThumbnailUrl($"attachment://{attachment.FileName}");

        await livestreamsChannel.SendFileAsync(attachment, embed: embed.Build());
    }

    private async Task UpdateStreamingRoleAsync(SocketGuildUser guildUser, IPresence presence)
    {
        var streamingRole = guildUser.Guild.Roles.FirstOrDefault(GuildRole.IsStreamingRole);

        if (streamingRole == null)
        {
            logger.Log(LogSeverity.Error, "Saphira", $"The role '{GuildRole.StreamingRole}' does not exist. Unable to assign to users who are streaming.");
            return;
        }

        switch (StreamingRoleRule.Decide(presence, guildUser.Roles.Any(r => r.Id == streamingRole.Id)))
        {
            case RoleChange.Add:
                await guildUser.AddRoleAsync(streamingRole);
                logger.Log(LogSeverity.Verbose, "Saphira", $"Added role '{streamingRole.Name}' to {guildUser.GlobalName} ({guildUser.Id})");
                break;

            case RoleChange.Remove:
                await guildUser.RemoveRoleAsync(streamingRole);
                logger.Log(LogSeverity.Verbose, "Saphira", $"Removed role '{streamingRole.Name}' from {guildUser.GlobalName} ({guildUser.Id})");
                break;
        }
    }
}
