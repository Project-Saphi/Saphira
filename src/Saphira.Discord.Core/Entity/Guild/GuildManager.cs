using Discord;
using Saphira.Discord.Core.Entity.Presence;

namespace Saphira.Discord.Core.Entity.Guild;

public class GuildManager
{
    /// <summary>The members streaming CTR right now, each with their stream.</summary>
    public static List<(IGuildUser User, IActivity Activity)> FindCTRStreamActivities(IEnumerable<IGuildUser> users)
    {
        var streamers = new List<(IGuildUser, IActivity)>();

        foreach (var user in users)
        {
            var streamingActivity = user.Activities?.FirstOrDefault(a => a.Type == ActivityType.Streaming);

            if (streamingActivity != null && Activity.IsCTRStream(streamingActivity))
            {
                streamers.Add((user, streamingActivity));
            }
        }

        return streamers;
    }
}
