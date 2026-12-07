using Discord;
using Saphira.Discord.Interaction.Formatting;
using Saphira.Discord.Messaging;
using Saphira.Discord.Messaging.EmoteMapper;
using Saphira.Saphi.Api;
using Saphira.Saphi.Core.Entity.Leaderboard;
using Saphira.Saphi.Core.Entity.Reference;
using Saphira.Saphi.Core.Entity.Track;

namespace Saphira.Discord.Interaction.Cronjob;

/// <summary>
/// Builds the card the submission feed posts for a recent submission: the base data one per row beside the player's
/// avatar, the track's banner below, and the submission id and when it was submitted as a footer. Time trial runs get a
/// "Watch ghost" button below the card.
/// Only the submission is required. The game mode, track and avatar are looked up unless they are given, so a caller
/// that already has them saves the requests. A builder makes one card; create a new one for the next.
/// </summary>
public class RecentSubmissionCardBuilder(ISaphiApiClient client, SaphiCatalog catalog)
{
    private Submission? _submission;
    private GameMode? _gameMode;
    private Track? _track;
    private bool _trackGiven;
    private string? _avatarUrl;

    public RecentSubmissionCardBuilder WithSubmission(Submission submission)
    {
        _submission = submission;
        return this;
    }

    /// <summary>The submission's game mode, instead of looking it up by the submission's mode id.</summary>
    public RecentSubmissionCardBuilder WithGameMode(GameMode gameMode)
    {
        _gameMode = gameMode;
        return this;
    }

    /// <summary>
    /// The submission's track with its standards and images, instead of looking it up. Null builds the card without
    /// a standard and a banner.
    /// </summary>
    public RecentSubmissionCardBuilder WithTrack(Track? track)
    {
        _track = track;
        _trackGiven = true;
        return this;
    }

    /// <summary>The player's avatar, instead of looking up their profile.</summary>
    public RecentSubmissionCardBuilder WithAvatarUrl(string avatarUrl)
    {
        _avatarUrl = avatarUrl;
        return this;
    }

    /// <summary>The message to send: the card, and below it the button to the ghost viewer, if the run has one.</summary>
    public async Task<MessageComponent> BuildAsync()
    {
        var submission = _submission ?? throw new InvalidOperationException("A submission must be set before building.");

        var gameMode = _gameMode ?? await catalog.GetGameModeAsync(submission.GameModeId);
        var track = _trackGiven ? _track : (await client.GetTrackAsync(submission.TrackId)).Response?.Data.FirstOrDefault();
        var avatarUrl = _avatarUrl ?? await new PlayerAvatar(client).GetUrlAsync(submission.UserId);
        var standard = track?.Standards != null && gameMode.ScoreOrder == "asc" ? FindStandard(track, submission, gameMode, await catalog.GetStandardsAsync()) : null;
        var bannerUrl = track != null ? await FindBannerUrlAsync(track, gameMode) : null;

        var title = submission.IsWorldRecord
            ? $"🏆 New world record by {SaphiFormat.Escape(submission.Name)}"
            : $"🏁 New submission by {SaphiFormat.Escape(submission.Name)}";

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

        container.WithSubtext(SaphiFormat.Dotted(
            $"Submission #{submission.Id}",
            string.IsNullOrEmpty(submittedAt) ? null : $"submitted {submittedAt}"));

        var message = new ComponentBuilderV2().WithContainer(container);

        if (GhostViewerPath(submission) is { } ghostViewerPath && client.ToAbsoluteUrl(ghostViewerPath) is { } ghostViewerUrl)
        {
            message.WithActionRow(new ActionRowBuilder()
                .WithButton("Watch ghost", style: ButtonStyle.Link, url: ghostViewerUrl, emote: new Emoji("👻")));
        }

        return message.Build();
    }

    /// <summary>
    /// Submissions don't carry the standard they reach, so it is worked out from the track's standard times:
    /// the hardest tier of the same mode and category whose time the submission beats.
    /// Like on the site, a time equal to a standard does not reach it. Only modes ranked lowest-first have standards.
    /// </summary>
    public static TrackStandard? FindStandard(Track track, Submission submission, GameMode gameMode, IEnumerable<Standard> tiers)
    {
        if (track.Standards == null || gameMode.ScoreOrder != "asc")
        {
            return null;
        }

        var tierOrder = tiers.ToDictionary(s => s.Id, s => s.DisplayOrder);

        return track.Standards
            .Where(s => s.GameModeId == submission.GameModeId && s.CategoryId == submission.CategoryId && submission.Time < s.Time)
            .OrderBy(s => tierOrder.GetValueOrDefault(s.TierId, s.TierId))
            .FirstOrDefault();
    }

    /// <summary>
    /// Where the site replays the run's ghost, relative to the site; null for other modes than time trial, which the
    /// ghost viewer doesn't support.
    /// </summary>
    public static string? GhostViewerPath(Submission submission) =>
        submission.GameModeId == GameMode.TimeTrialId
            ? $"/ghost-viewer/{submission.TrackId}?submissions%5B0%5D={submission.Id}&mode=time_trial&autoplay=1"
            : null;

    /// <summary>A world record always gets the record colour; otherwise the colour of the standard reached, or the default.</summary>
    public static Color PickColor(Submission submission, TrackStandard? standard)
    {
        if (submission.IsWorldRecord)
        {
            return CardColor.Record;
        }

        return standard != null
            ? TierEmoteMapper.MapTierToColor(standard.TierId.ToString()) ?? CardColor.Submission
            : CardColor.Submission;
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

        return client.ToAbsoluteUrl(path);
    }
}
