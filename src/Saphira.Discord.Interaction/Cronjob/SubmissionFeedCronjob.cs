using Discord;
using Discord.WebSocket;
using Saphira.Core;
using Saphira.Core.Cronjob;
using Saphira.Core.Extensions.DependencyInjection;
using Saphira.Core.Logging;
using Saphira.Discord.Interaction.Formatting;
using Saphira.Discord.Messaging;
using Saphira.Discord.Messaging.EmoteMapper;
using Saphira.Saphi.Api;
using Saphira.Saphi.Core;
using Saphira.Saphi.Core.Entity.Leaderboard;
using Saphira.Saphi.Core.Entity.Reference;
using Saphira.Saphi.Core.Entity.Track;

namespace Saphira.Discord.Interaction.Cronjob;

[AutoRegister]
public class SubmissionFeedCronjob(DiscordSocketClient discordClient, ISaphiApiClient saphiClient, SaphiCatalog catalog, Configuration configuration, IMessageLogger logger) : ICronjob
{
    private const string LookBack = "2m";

    private readonly PlayerAvatar _avatar = new(saphiClient);

    private int? _lastPostedId;

    public async Task ExecuteAsync()
    {
        var guild = discordClient.Guilds.FirstOrDefault(g => g.Id == configuration.GuildId);

        if (guild == null)
        {
            logger.Log(LogSeverity.Error, "Saphira", $"Saphira is not in the server with ID {configuration.GuildId}. Unable to post new submissions");
            return;
        }

        var channel = guild.Channels.FirstOrDefault(c => c.Name == configuration.SubmissionFeedChannel);

        if (channel == null)
        {
            logger.Log(LogSeverity.Error, "Saphira", $"No channel {configuration.SubmissionFeedChannel} exists. Unable to post new submissions");
            return;
        }

        if (channel is not SocketTextChannel textChannel)
        {
            logger.Log(LogSeverity.Error, "Saphira", $"The channel {configuration.SubmissionFeedChannel} is not a text channel. Unable to post new submissions");
            return;
        }

        var result = await saphiClient.GetSubmissionsAsync(LookBack, perPage: 100, forceRefresh: true);

        if (!result.Success || result.Response == null)
        {
            logger.Log(LogSeverity.Error, "Saphira", $"Unable to fetch recent submissions: {result.ErrorMessage}");
            return;
        }

        var submissions = SelectUnposted(result.Response.Data);

        if (!_lastPostedId.HasValue)
        {
            _lastPostedId = result.Response.Data
                .Where(s => !submissions.Contains(s))
                .Select(s => s.Id)
                .DefaultIfEmpty(0)
                .Max();
        }

        if (submissions.Count == 0)
        {
            logger.Log(LogSeverity.Verbose, "Saphira", "No new submissions found.");
            return;
        }

        logger.Log(LogSeverity.Verbose, "Saphira", $"Found {submissions.Count} new submission(s) to post");

        foreach (var submission in submissions)
        {
            try
            {
                var card = await BuildCardAsync(submission);
                await textChannel.SendMessageAsync(components: card.ToMessage(), flags: MessageFlags.ComponentsV2, allowedMentions: AllowedMentions.None);
                _lastPostedId = Math.Max(_lastPostedId ?? 0, submission.Id);
            }
            catch (Exception ex)
            {
                logger.Log(LogSeverity.Error, "Saphira", $"Failed to post submission #{submission.Id}, retrying on the next run: {ex.Message}");
                return;
            }
        }
    }

    /// <summary>
    /// Oldest first. On the first run after a restart nothing has been posted yet, so we post what arrived within one interval;
    /// after that the highest posted ID decides.
    /// </summary>
    private List<Submission> SelectUnposted(List<Submission> submissions)
    {
        var cutoff = DateTimeOffset.UtcNow - GetInterval();

        return [.. submissions
            .Where(s => _lastPostedId.HasValue
                ? s.Id > _lastPostedId.Value
                : SaphiTimestamp.Parse(s.SubmittedAt) >= cutoff)
            .OrderBy(s => s.Id)];
    }

    /// <summary>
    /// The base data one per row beside the player's avatar, the track's banner below,
    /// and the submission id and when it was submitted as a footer.
    /// </summary>
    private async Task<ContainerBuilder> BuildCardAsync(Submission submission)
    {
        var gameMode = await catalog.GetGameModeAsync(submission.GameModeId);
        var track = (await saphiClient.GetTrackAsync(submission.TrackId)).Response?.Data.FirstOrDefault();
        var standard = track != null ? await FindStandardAsync(track, submission, gameMode) : null;
        var avatarUrl = await _avatar.GetUrlAsync(submission.UserId);
        var bannerUrl = track != null ? await FindBannerUrlAsync(track, gameMode) : null;

        var title = submission.IsWorldRecord
            ? $"🏆 New world record by {SaphiFormat.Escape(submission.Name)}"
            : $"New submission by {SaphiFormat.Escape(submission.Name)}";

        var rows = new List<string?>
        {
            MessageTextFormat.Heading3(title),
            Row("Track", MessageTextFormat.Bold(submission.TrackName)),
            Row("Mode", gameMode.Name),
            Row("Category", submission.CategoryName),
            Row("Time", SaphiFormat.Score(submission, gameMode)),
            standard != null ? Row("Standard", Labeled(TierEmoteMapper.MapTierToEmote(standard.TierId.ToString()), standard.TierName)) : null,
            Row("Character", Labeled(CharacterEmoteMapper.MapCharacterToEmote(submission.CharacterName), submission.CharacterName)),
            Row("Engine", Labeled(EngineEmoteMapper.MapEngineToEmote(submission.EngineName), submission.EngineName)),
            Row("Country", Labeled(SaphiFormat.Country(submission.CountryName), submission.CountryName ?? "Unknown")),
        };

        var container = Card.Create(PickColor(submission, standard))
            .WithSection(new SectionBuilder()
                .AddComponent(new TextDisplayBuilder(string.Join("\n", rows.Where(r => r != null))))
                .WithAccessory(new ThumbnailBuilder(new UnfurledMediaItemProperties(avatarUrl))));

        if (bannerUrl != null)
        {
            container.WithMediaGallery(new MediaGalleryBuilder().AddItem(bannerUrl, submission.TrackName));
        }

        var submittedAt = SaphiFormat.Relative(submission.SubmittedAt);

        return container.WithSubtext(SaphiFormat.Dotted(
            $"Submission #{submission.Id}",
            string.IsNullOrEmpty(submittedAt) ? null : $"submitted {submittedAt}"));
    }

    private static string Row(string label, string value) =>
        $"{MessageTextFormat.Bold(label)}: {value}";

    /// <summary>The emote followed by the name, or just the name when there is no emote for it.</summary>
    private static string Labeled(string? emote, string name) =>
        SaphiFormat.Join(emote, SaphiFormat.Escape(name));

    /// <summary>
    /// The track's banner, else its thumbnail. APIs that predate the image fields on /tracks
    /// only carry the thumbnail on the leaderboard overview, so that is the last resort.
    /// </summary>
    private async Task<string?> FindBannerUrlAsync(Track track, GameMode gameMode)
    {
        var path = track.BannerUrl
            ?? track.ThumbnailUrl
            ?? (await catalog.GetLeaderboardTrackAsync(track, gameMode))?.ThumbnailUrl;

        return saphiClient.ToAbsoluteUrl(path);
    }


    /// <summary>A world record always gets the record colour; otherwise the colour of the standard reached, or the default.</summary>
    private static Color PickColor(Submission submission, TrackStandard? standard)
    {
        if (submission.IsWorldRecord)
        {
            return CardColor.Record;
        }

        return standard != null
            ? TierEmoteMapper.MapTierToColor(standard.TierId.ToString()) ?? CardColor.Submission
            : CardColor.Submission;
    }

    /// <summary>
    /// Submissions don't carry the standard they reach, so it is worked out from the track's standard times:
    /// the hardest tier of the same mode and category whose time the submission beats.
    /// Like on the site, a time equal to a standard does not reach it.
    /// </summary>
    private async Task<TrackStandard?> FindStandardAsync(Track track, Submission submission, GameMode gameMode)
    {
        // only modes ranked lowest-first support standards
        if (track.Standards == null || gameMode.ScoreOrder != "asc")
        {
            return null;
        }

        var tierOrder = (await catalog.GetStandardsAsync()).ToDictionary(s => s.Id, s => s.DisplayOrder);

        return track.Standards
            .Where(s => s.GameModeId == submission.GameModeId && s.CategoryId == submission.CategoryId && submission.Time < s.Time)
            .OrderBy(s => tierOrder.GetValueOrDefault(s.TierId, s.TierId))
            .FirstOrDefault();
    }

    public TimeSpan GetStartDelay()
    {
        return GetInterval();
    }

    public TimeSpan GetInterval()
    {
        return TimeSpan.FromMinutes(1);
    }
}
