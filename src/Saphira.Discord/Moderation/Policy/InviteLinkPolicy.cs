using Discord;
using Saphira.Discord.Messaging;

namespace Saphira.Discord.Moderation.Policy;

/// <summary>Nobody may advertise other Discord servers.</summary>
public class InviteLinkPolicy(InviteLinkDetector detector) : MessageContentPolicy
{
    public override PolicyVerdict Evaluate(IMessage message, ITextChannel channel) =>
        detector.MessageContainsInviteLink(message.Content)
            ? PolicyVerdict.Remove($"{message.Author.Mention}, posting discord invite links is not allowed.")
            : PolicyVerdict.Allow;
}
