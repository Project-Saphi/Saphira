using Discord;
using Discord.WebSocket;
using Saphira.Core;
using Saphira.Core.Event;
using Saphira.Core.Extensions.DependencyInjection;

namespace Saphira.Discord.Event;

[AutoRegister]
public class UserJoinedEventSubscriber(DiscordSocketClient client, Configuration configuration) : IEventSubscriber
{
    private bool _isRegistered = false;

    public void Register()
    {
        if (_isRegistered) return;

        client.UserJoined += HandleUserJoinedAsync;
        _isRegistered = true;
    }

    public void Unregister()
    {
        if (!_isRegistered) return;

        client.UserJoined -= HandleUserJoinedAsync;
        _isRegistered = false;
    }

    private async Task HandleUserJoinedAsync(SocketGuildUser user)
    {
        var guild = user.Guild;
        var announcement = MemberMilestone.Announcement(guild.MemberCount, configuration.Members.MilestoneStep);

        if (announcement == null)
        {
            return;
        }

        if (guild.Channels.FirstOrDefault(channel => channel.Name == configuration.Channels.Main) is ITextChannel mainChannel)
        {
            await mainChannel.SendMessageAsync(announcement);
        }
    }
}
