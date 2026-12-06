using Discord;
using Moq;

namespace Saphira.Discord.Tests;

/// <summary>Mocked Discord objects. A member's roles are looked up in their guild by id, as Discord does it.</summary>
public static class FakeDiscord
{
    public static IGuildUser Member(ulong id = 1, DateTimeOffset? joinedAt = null, bool isBot = false, params string[] roles)
    {
        var guild = new Mock<IGuild>();
        var roleIds = new List<ulong>();

        for (var i = 0; i < roles.Length; i++)
        {
            var roleId = (ulong) (100 + i);
            var role = new Mock<IRole>();
            role.SetupGet(r => r.Name).Returns(roles[i]);
            guild.Setup(g => g.GetRole(roleId)).Returns(role.Object);
            roleIds.Add(roleId);
        }

        var user = new Mock<IGuildUser>();
        user.SetupGet(u => u.Id).Returns(id);
        user.SetupGet(u => u.IsBot).Returns(isBot);
        user.SetupGet(u => u.Mention).Returns($"<@{id}>");
        user.SetupGet(u => u.GlobalName).Returns($"user{id}");
        user.SetupGet(u => u.Username).Returns($"user{id}");
        user.SetupGet(u => u.Guild).Returns(guild.Object);
        user.SetupGet(u => u.RoleIds).Returns(roleIds);
        user.SetupGet(u => u.JoinedAt).Returns(joinedAt);
        return user.Object;
    }

    public static ITextChannel TextChannel(string name)
    {
        var channel = new Mock<ITextChannel>();
        channel.SetupGet(c => c.Name).Returns(name);
        return channel.Object;
    }

    public static IUserMessage Message(IUser author, IMessageChannel channel, string content, int attachments = 0)
    {
        var message = new Mock<IUserMessage>();
        message.SetupGet(m => m.Author).Returns(author);
        message.SetupGet(m => m.Channel).Returns(channel);
        message.SetupGet(m => m.Content).Returns(content);
        message.SetupGet(m => m.Attachments).Returns([.. Enumerable.Range(0, attachments).Select(i =>
        {
            var attachment = new Mock<IAttachment>();
            attachment.SetupGet(a => a.Filename).Returns($"file{i}.png");
            attachment.SetupGet(a => a.Url).Returns($"https://cdn.example/file{i}.png");
            return attachment.Object;
        })]);
        message.SetupGet(m => m.Embeds).Returns([]);
        return message.Object;
    }

    public static IPresence Presence(params IActivity[] activities)
    {
        var presence = new Mock<IPresence>();
        presence.SetupGet(p => p.Activities).Returns(activities);
        return presence.Object;
    }
}
