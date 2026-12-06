using Discord;
using Saphira.Core.Twitch;
using Saphira.Discord.Core.Entity.Presence;
using Saphira.Discord.Messaging;

namespace Saphira.Discord.Livestream;

/// <summary>Announces a member's CTR stream in the livestreams channel when it starts.</summary>
public static class LivestreamAnnouncement
{
    /// <summary>The CTR stream to announce: one the member has now but did not have before.</summary>
    public static StreamingGame? FindNewStream(IPresence? before, IPresence after)
    {
        var wasStreaming = before?.Activities?.Any(Activity.IsCTRStream) ?? false;

        if (wasStreaming)
        {
            return null;
        }

        return after.Activities?.Where(Activity.IsCTRStream).OfType<StreamingGame>().FirstOrDefault();
    }

    /// <summary>The Twitch account to fetch a preview for, or null for other platforms.</summary>
    public static string? FindTwitchAccount(StreamingGame stream) =>
        Activity.GetStreamingPlatform(stream.Name) == StreamingPlatform.Twitch
            ? Twitch.ExtractAccountNameFromStreamUrl(stream.Url)
            : null;

    public static EmbedBuilder BuildEmbed(IUser streamer, StreamingGame stream, DateTimeOffset now)
    {
        var streamingPlatform = Activity.GetStreamingPlatform(stream.Name);

        var data = new[]
        {
            $"{MessageTextFormat.Bold("Streamer")}: {streamer.Mention}",
            $"{MessageTextFormat.Bold("Title")}: ```{stream.Details}```",
            $"{MessageTextFormat.Bold("Game")}: Crash Team Racing",
            $"{MessageTextFormat.Bold("Channel")}: {stream.Url}",
        };

        return new EmbedBuilder()
            .WithAuthor($"New Livestream on {stream.Name}", url: stream.Url)
            .WithColor(streamingPlatform.HasValue ? (uint) streamingPlatform.Value : Color.Default)
            .WithUrl(stream.Url)
            .WithTimestamp(now)
            .AddField(":receipt: Details", string.Join('\n', data));
    }
}
