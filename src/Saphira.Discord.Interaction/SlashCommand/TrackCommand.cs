using Discord;
using Discord.Interactions;
using Saphira.Discord.Core.Interaction.Autocompletion;
using Saphira.Discord.Core.Interaction.Precondition;
using Saphira.Discord.Interaction.Formatting;
using Saphira.Discord.Interaction.SlashCommand.Metadata;
using Saphira.Discord.Messaging;
using Saphira.Saphi.Api;
using Saphira.Saphi.Core;
using Saphira.Saphi.Core.Entity.Leaderboard;
using Saphira.Saphi.Core.Entity.Reference;
using Saphira.Saphi.Core.Entity.Track;
using Saphira.Saphi.Interaction.Autocompletion.ValueProvider;
using System.Globalization;

namespace Saphira.Discord.Interaction.SlashCommand;

[RequireCooldownExpired(15)]
[RequireTextChannel]
[RequireCommandAllowedChannel]
public class TrackCommand(ISaphiApiClient client, SaphiCatalog catalog) : SaphiCommand(client, catalog)
{
    private const int MaxEvents = 3;

    /// <summary>Inline fields per row: an embed with a thumbnail fits two.</summary>
    private const int ColumnsPerRow = 2;

    private static readonly Dictionary<string, string> TokenEmojis = new()
    {
        { "red", "🔴" },
        { "green", "🟢" },
        { "yellow", "🟡" },
        { "blue", "🔵" },
        { "purple", "🟣" }
    };

    private static readonly (string Kind, string Label)[] TargetTimeLabels =
    [
        (TargetTime.RelicPlatinum, "🥇 Platinum"),
        (TargetTime.RelicGold, "🥈 Gold"),
        (TargetTime.RelicSapphire, "🥉 Sapphire"),
        (TargetTime.CrystalChallenge, "⏳ Crystal Countdown")
    ];

    public override SlashCommandMetadata GetMetadata()
    {
        return new SlashCommandMetadata(
            "/track Drive Thru Danger",
            "Details, current records, standards and recent discoveries of a track"
        );
    }

    [SlashCommand("track", "Show the details of a track")]
    public async Task HandleCommand(
        [Summary(description: "The track")]
        [Autocomplete(typeof(GenericAutocompleteHandler<TrackValueProvider>))] int track
        )
    {
        await DeferAsync();

        var trackData = await GetTrackAsync(track);

        if (trackData == null)
        {
            return;
        }

        var modes = (await Catalog.GetRankedGameModesAsync()).Where(m => m.IsPlayableOn(trackData.TypeId)).ToList();
        var primaryMode = await Catalog.GetGameModeForTrackAsync(trackData, null);
        var collectionName = await Catalog.GetCollectionNameAsync(trackData.CollectionId);
        var typeName = (await Catalog.GetTrackTypesAsync()).FirstOrDefault(t => t.Id == trackData.TypeId)?.Name;
        var listing = await Catalog.GetLeaderboardTrackAsync(trackData, primaryMode);
        var records = await GetRecordsAsync(trackData, modes);

        var description = SaphiFormat.Dotted(
            trackData.Author != null ? $"by {MessageTextFormat.Bold(SaphiFormat.Escape(trackData.Author))}" : null,
            typeName,
            collectionName,
            trackData.IsActive ? null : "⚠️ inactive");

        var embed = new EmbedBuilder()
            .WithColor(CardColor.Primary)
            .WithTitle(trackData.Name)
            .WithUrl(Client.ToAbsoluteUrl($"/tracks/{trackData.Id}"))
            .WithDescription(description)
            .AddField("📋 Details", EmbedLayout.Column(BuildDetails(trackData)), inline: true)
            .AddField("📊 Activity", EmbedLayout.Column(BuildActivity(trackData, listing)), inline: true)
            .WithEmptyLine()
            .AddField("🏁 Records", EmbedLayout.Column(BuildRecords(modes, records)));

        var times = new List<(string Heading, List<string> Lines)>();
        var targetTimes = BuildTargetTimes(trackData);

        if (targetTimes.Count > 0)
        {
            times.Add(("⏱️ Target Times", targetTimes));
        }

        times.AddRange(await BuildStandardsAsync(trackData, modes));

        if (times.Count > 0)
        {
            embed.WithEmptyLine();

            foreach (var (heading, lines) in times)
            {
                embed.AddField(heading, EmbedLayout.Column(lines), inline: true);
            }

            for (var i = times.Count; i % ColumnsPerRow != 0; i++)
            {
                embed.WithEmptyColumn();
            }
        }

        var events = BuildEvents(trackData);

        if (events.Count > 0)
        {
            embed
                .WithEmptyLine()
                .AddField("📌 Timeline", EmbedLayout.Column(events));
        }

        var thumbnailUrl = Client.ToAbsoluteUrl(trackData.ThumbnailUrl ?? listing?.ThumbnailUrl);
        var bannerUrl = Client.ToAbsoluteUrl(trackData.BannerUrl);

        if (thumbnailUrl != null)
        {
            embed.WithThumbnailUrl(thumbnailUrl);
        }

        if (bannerUrl != null)
        {
            embed.WithImageUrl(bannerUrl);
        }

        embed.WithFooter($"Track #{trackData.Id}");

        await FollowupEmbedAsync(embed.Build());
    }

    private static List<string> BuildDetails(Track track)
    {
        var lines = new List<string>();

        if (track.LapCount.HasValue)
        {
            lines.Add(Stat("Laps", track.LapCount.Value.ToString()));
        }

        if (track.Difficulty.HasValue)
        {
            lines.Add(Stat("Difficulty", track.Difficulty.Value.ToString()));
        }

        if (track.CtrTokenColor != null)
        {
            lines.Add(Stat("CTR Token", $"{TokenEmojis.GetValueOrDefault(track.CtrTokenColor, "🪙")} {CultureInfo.InvariantCulture.TextInfo.ToTitleCase(track.CtrTokenColor)}"));
        }

        if (SaphiTimestamp.Parse(track.CreatedAt) is { } createdAt)
        {
            lines.Add(Stat("Added", MessageTextFormat.ShortDate(createdAt)));
        }

        return lines;
    }

    private static List<string> BuildActivity(Track track, LeaderboardTrack? listing)
    {
        var lines = new List<string> { Stat("Submissions", $"{track.SubmissionCount:N0}") };

        if (listing != null)
        {
            lines.Add(Stat("Players", $"{listing.PlayerCount:N0}"));
        }

        lines.Add(Stat("Rating", track.AverageRating.HasValue
            ? $"⭐ {track.AverageRating.Value.ToString("0.0", CultureInfo.InvariantCulture)} ({track.RatingCount})"
            : "–"));

        return lines;
    }

    /// <summary>The current record of every category of every mode the track can be played in.</summary>
    private async Task<List<SiteRecord>> GetRecordsAsync(Track track, List<GameMode> modes)
    {
        var results = await Task.WhenAll(modes.Select(mode => Client.GetSiteRecordsAsync(track.CollectionId, mode.Id)));

        return [.. results
            .Where(r => r.Success && r.Response != null)
            .SelectMany(r => r.Response!.Data)
            .Where(r => r.TrackId == track.Id)];
    }

    private static List<string> BuildRecords(List<GameMode> modes, List<SiteRecord> records)
    {
        if (records.Count == 0)
        {
            return ["There are no submissions on this track yet."];
        }

        var lines = new List<string>();

        foreach (var mode in modes)
        {
            foreach (var record in records.Where(r => r.GameModeId == mode.Id).OrderBy(r => r.CategoryId))
            {
                var label = mode.CategoryIds.Count > 1 ? $"{mode.Name} {record.CategoryName}" : mode.Name;

                lines.Add($"{MessageTextFormat.Bold(label)}: " + SaphiFormat.Join(
                    SaphiFormat.Score(record, mode),
                    "by",
                    SaphiFormat.Player(record.Name, record.CountryName),
                    SaphiFormat.Character(record.CharacterName),
                    SaphiFormat.Relative(record.SubmittedAt)));
            }
        }

        return lines;
    }

    /// <summary>One column per mode and category, each tier on its own line, hardest first.</summary>
    private async Task<List<(string Heading, List<string> Lines)>> BuildStandardsAsync(Track track, List<GameMode> modes)
    {
        if (track.Standards == null || track.Standards.Count == 0)
        {
            return [];
        }

        var tierOrder = (await Catalog.GetStandardsAsync()).ToDictionary(s => s.Id, s => s.DisplayOrder);
        var showMode = modes.Count(m => m.SupportsStandards) > 1;

        return [.. track.Standards
            .GroupBy(s => (s.GameModeId, s.CategoryId))
            .OrderBy(g => g.Key.GameModeId)
            .ThenBy(g => g.Key.CategoryId)
            .Select(group =>
            {
                var mode = modes.FirstOrDefault(m => m.Id == group.Key.GameModeId);
                var category = group.First().CategoryName;
                var heading = showMode && mode != null ? $"🎯 {mode.Name} {category}" : $"🎯 {category} Standards";

                var lines = group
                    .OrderBy(s => tierOrder.GetValueOrDefault(s.TierId, s.TierId))
                    .Select(s => $"{SaphiFormat.Standard(s.TierId, s.TierName)} {s.TimeFormatted}")
                    .ToList();

                return (heading, lines);
            })];
    }

    private static List<string> BuildTargetTimes(Track track) =>
        [.. TargetTimeLabels
            .Select(label => (label.Label, Time: track.TargetTimes.FirstOrDefault(t => t.Kind == label.Kind)))
            .Where(t => t.Time != null)
            .Select(t => Stat(t.Label, t.Time!.TimeFormatted))];

    private static List<string> BuildEvents(Track track)
    {
        if (track.Events == null || track.Events.Count == 0)
        {
            return [];
        }

        var lines = track.Events
            .OrderByDescending(e => SaphiTimestamp.Parse(e.EventDate))
            .Take(MaxEvents)
            .Select(e => SaphiFormat.Dotted(SaphiFormat.Date(e.EventDate), MessageTextFormat.Bold(e.Name), e.EventTypeName, e.CategoryName))
            .ToList();

        if (track.Events.Count > MaxEvents)
        {
            lines.Add(MessageTextFormat.Subtext($"{track.Events.Count - MaxEvents} more in /events"));
        }

        return lines;
    }

    private static string Stat(string label, string value) => $"{MessageTextFormat.Bold(label)}: {value}";
}
