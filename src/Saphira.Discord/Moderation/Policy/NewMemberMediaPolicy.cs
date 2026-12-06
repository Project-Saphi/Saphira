using Discord;
using Saphira.Core;
using Saphira.Discord.Core.Entity.Guild.Member;
using Saphira.Discord.Messaging;

namespace Saphira.Discord.Moderation.Policy;

/// <summary>
/// Unverified members may not post links, attachments or embeds during their first hours on the server,
/// which keeps spam accounts from posting right after joining.
/// </summary>
public class NewMemberMediaPolicy(RestrictedContentDetector detector, TimeProvider time, Configuration configuration) : MessageContentPolicy
{
    public override PolicyVerdict Evaluate(IMessage message, ITextChannel channel)
    {
        var newUserPeriod = configuration.Members.NewUserPeriod;
        var isNewAndUnverified = !GuildMember.IsVerified(message.Author, configuration.Roles) && GuildMember.IsNewUser(message.Author, time.GetUtcNow(), newUserPeriod);

        return isNewAndUnverified && detector.MessageContainsRestrictedContent(message)
            ? PolicyVerdict.Remove($"{message.Author.Mention}, new members cannot post images, links, attachments, or videos until they have been on the server for at least {newUserPeriod.TotalHours} hours.")
            : PolicyVerdict.Allow;
    }
}
