using Discord;
using Saphira.Core;
using Saphira.Discord.Messaging;

namespace Saphira.Discord.Moderation.Policy;

/// <summary>
/// Nobody has a reason to post in the bot trap channel, but spam bots post in every channel they can see, so whoever
/// posts there is banned. See <see cref="BotTrap"/>.
/// </summary>
public class BotTrapPolicy(Configuration configuration) : MessageContentPolicy
{
    public override PolicyVerdict Evaluate(IMessage message, ITextChannel channel) =>
        // system messages, such as a join message in a trap that is also the system channel, are no posts
        message is not ISystemMessage && IsTrap(channel)
            ? PolicyVerdict.Ban($"{MessageTextFormat.Bold(Format.Sanitize(message.Author.Username))} was banned for posting in this channel.")
            : PolicyVerdict.Allow;

    private bool IsTrap(ITextChannel channel) =>
        !string.IsNullOrWhiteSpace(configuration.Channels.BotTrap) &&
        string.Equals(ChannelName(channel), configuration.Channels.BotTrap, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// The name of the channel the message was posted in; for a thread that is the channel the thread belongs to, not
    /// the thread's own title. Null when the thread's channel isn't known.
    /// </summary>
    private static string? ChannelName(ITextChannel channel)
    {
        if (channel is not IThreadChannel thread)
        {
            return channel.Name;
        }

        // a thread's CategoryId is the id of its channel
        if (thread.CategoryId is not { } parentId)
        {
            return null;
        }

        // the guild's channels are cached, so this doesn't wait; when it would, nobody is banned
        var parent = thread.Guild.GetChannelAsync(parentId, CacheMode.CacheOnly);
        return parent.IsCompletedSuccessfully ? parent.Result?.Name : null;
    }
}
