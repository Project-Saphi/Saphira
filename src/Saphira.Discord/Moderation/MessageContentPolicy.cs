using Discord;

namespace Saphira.Discord.Moderation;

/// <summary>What happens to a message, ordered from mildest to strictest.</summary>
public enum MessageAction
{
    Allow,
    SuppressEmbeds,
    Remove,
    Ban
}

/// <summary>A policy's verdict on a message; a removal or ban carries the warning posted in its place.</summary>
public record PolicyVerdict(MessageAction Action, string? Warning = null)
{
    public static readonly PolicyVerdict Allow = new(MessageAction.Allow);
    public static readonly PolicyVerdict SuppressEmbeds = new(MessageAction.SuppressEmbeds);

    public static PolicyVerdict Remove(string warning) => new(MessageAction.Remove, warning);

    /// <summary>Bans the author, which also deletes their recent messages.</summary>
    public static PolicyVerdict Ban(string announcement) => new(MessageAction.Ban, announcement);
}

/// <summary>
/// One rule for what may be posted in a server channel. <see cref="MessageModerator"/> asks every policy and acts on
/// the strictest verdict, so a policy only needs to judge its own concern. Bots and the team are exempt from all
/// policies before any is asked.
/// </summary>
public abstract class MessageContentPolicy
{
    /// <summary>Names the policy in logs.</summary>
    public virtual string Name => GetType().Name;

    public abstract PolicyVerdict Evaluate(IMessage message, ITextChannel channel);
}
