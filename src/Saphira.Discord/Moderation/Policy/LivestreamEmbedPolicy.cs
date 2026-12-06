using Discord;
using Saphira.Core;

namespace Saphira.Discord.Moderation.Policy;

/// <summary>In the livestreams channel links stay but their embeds go, so stream previews don't take up the channel.</summary>
public class LivestreamEmbedPolicy(Configuration configuration) : MessageContentPolicy
{
    public override PolicyVerdict Evaluate(IMessage message, ITextChannel channel) =>
        channel.Name == configuration.Channels.Livestreams
            ? PolicyVerdict.SuppressEmbeds
            : PolicyVerdict.Allow;
}
