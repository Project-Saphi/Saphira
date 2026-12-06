using Discord;
using Saphira.Discord.Core.Entity.Guild.Member;
using Saphira.Discord.Messaging;

namespace Saphira.Discord.Moderation.Policy;

/// <summary>
/// Unverified members may not post links, attachments or embeds during their first hours on the server,
/// which keeps spam accounts from posting right after joining.
/// </summary>
public class NewMemberMediaPolicy(RestrictedContentDetector detector, TimeProvider time) : MessageContentPolicy
{
    public override PolicyVerdict Evaluate(IMessage message, ITextChannel channel)
    {
        var isNewAndUnverified = !GuildMember.IsVerified(message.Author) && GuildMember.IsNewUser(message.Author, time.GetUtcNow());

        return isNewAndUnverified && detector.MessageContainsRestrictedContent(message)
            ? PolicyVerdict.Remove($"{message.Author.Mention}, new members cannot post images, links, attachments, or videos until they have been on the server for at least {GuildMember.NewUserPeriod.TotalHours} hours.")
            : PolicyVerdict.Allow;
    }
}
