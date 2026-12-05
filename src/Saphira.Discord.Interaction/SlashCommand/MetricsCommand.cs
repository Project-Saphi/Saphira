using Discord;
using Discord.Interactions;
using Saphira.Discord.Core.Interaction.Autocompletion;
using Saphira.Discord.Core.Interaction.Precondition;
using Saphira.Discord.Interaction.Formatting;
using Saphira.Discord.Interaction.SlashCommand.Metadata;
using Saphira.Discord.Messaging;
using Saphira.Discord.Pagination;
using Saphira.Discord.Pagination.Builder;
using Saphira.Discord.Pagination.Component;
using Saphira.Saphi.Api;
using Saphira.Saphi.Core.Entity.Reference;
using Saphira.Saphi.Core.Entity.User;
using Saphira.Saphi.Interaction.Autocompletion.ValueProvider;
using System.Globalization;

namespace Saphira.Discord.Interaction.SlashCommand;

[RequireCooldownExpired(15)]
[RequireTextChannel]
[RequireCommandAllowedChannel]
public class MetricsCommand(ISaphiApiClient client, SaphiCatalog catalog, PaginationComponentHandler paginationComponentHandler) : SaphiCommand(client, catalog)
{
    private const string CollectionSwitcher = "collection";

    private static readonly (string Type, string Heading)[] Sections =
    [
        ("cumulative", "📈 Totals"),
        ("maximum", "🏅 Bests"),
        ("minimum", "🏅 Bests"),
        ("average", "📊 Averages"),
        ("boolean", "✨ Achieved")
    ];

    private record MetricLine(MetricDefinition Definition, string Value);

    public override SlashCommandMetadata GetMetadata()
    {
        return new SlashCommandMetadata(
            "/metrics Garma track:Drive Thru Danger",
            "Race metrics recorded by the Saphi client. Without a track, totals are summed and bests are taken across the collection's tracks. Switch game mode and collection below the metrics"
        );
    }

    [SlashCommand("metrics", "Show a player's race metrics like airtime, boosts and distance driven")]
    public async Task HandleCommand(
        [Summary(description: "The player (default: you)")]
        [Autocomplete(typeof(GenericAutocompleteHandler<PlayerValueProvider>))] int? player = null,
        [Summary(description: "Only metrics of this track (default: all tracks of the collection combined)")]
        [Autocomplete(typeof(GenericAutocompleteHandler<TrackValueProvider>))] int? track = null,
        [Summary(description: "Game mode (default: Time Trial)")]
        [Autocomplete(typeof(GenericAutocompleteHandler<GameModeValueProvider>))] int? mode = null,
        [Summary(description: "Track collection (default: Saphi Tracks)")]
        [Autocomplete(typeof(GenericAutocompleteHandler<CollectionValueProvider>))] int? collection = null
        )
    {
        await DeferAsync();

        var playerData = await ResolvePlayerAsync(player);

        if (playerData == null)
        {
            return;
        }

        var result = await Client.GetPlayerMetricsAsync(playerData.Id, track);

        if (!result.Success || result.Response == null)
        {
            await FollowupApiErrorAsync("the metrics", result.ErrorMessage);
            return;
        }

        var metrics = result.Response.Data;
        var playerName = Bold(SaphiFormat.Escape(playerData.Name));
        var onTrack = track.HasValue ? " on this track" : "";

        if (metrics.Count == 0)
        {
            await FollowupInfoAsync($"No metrics were recorded for {playerName}{onTrack} yet. They are reported by the Saphi client while racing.");
            return;
        }

        if (mode.HasValue && metrics.All(m => m.GameModeId != mode.Value))
        {
            var chosenMode = await Catalog.GetGameModeAsync(mode);
            await FollowupInfoAsync($"No {Bold(chosenMode.Name)} metrics were recorded for {playerName}{onTrack} yet.");
            return;
        }

        var definitions = (await Client.GetMetricDefinitionsAsync()).Response?.Data ?? [];
        var trackData = (await Client.GetTracksAsync()).Response?.Data ?? [];
        var tracks = trackData.ToDictionary(t => t.Id, t => t.Name);
        var trackCollections = trackData.ToDictionary(t => t.Id, t => t.CollectionId);

        if (collection.HasValue && metrics.All(m => trackCollections.GetValueOrDefault(m.TrackId) != collection.Value))
        {
            var chosenCollection = await Catalog.GetCollectionNameAsync(collection);
            await FollowupInfoAsync($"No metrics on {Bold(chosenCollection)} were recorded for {playerName}{onTrack} yet.");
            return;
        }

        var initialMode = mode ?? (await Catalog.GetGameModeAsync(null)).Id;
        var initialCollection = collection
            ?? (track.HasValue && trackCollections.TryGetValue(track.Value, out var trackCollection) ? trackCollection : (int?)null)
            ?? (await Catalog.GetCollectionAsync(null))?.Id;
        var trackName = track.HasValue ? tracks.GetValueOrDefault(track.Value, $"Track {track}") : null;
        var avatarUrl = await Avatar.GetUrlAsync(playerData.Id);

        var modes = new List<GameMode>();

        foreach (var modeId in metrics.Select(m => m.GameModeId).Distinct())
        {
            modes.Add(await Catalog.GetGameModeAsync(modeId));
        }

        modes = [.. modes.DistinctBy(m => m.Id).OrderBy(m => m.Id)];

        var modeOptions = modes.Select(m => new CardViewOption(m.Id.ToString(), m.Name, Emote: SaphiIcons.GameMode(m))).ToList();

        var collectionIds = metrics.Select(m => trackCollections.GetValueOrDefault(m.TrackId)).ToHashSet();
        var collections = (await Catalog.GetCollectionsAsync()).Where(c => collectionIds.Contains(c.Id)).ToList();
        var collectionOptions = collections.Select(c => new CardViewOption(c.Id.ToString(), c.DisplayName, Emote: SaphiIcons.Collection(c))).ToList();

        EmbedBuilder Render(PageView<int> page)
        {
            var selectedMode = modes.First(m => m.Id.ToString() == page.View);
            var selectedCollection = collections.First(c => c.Id.ToString() == page.Get(CollectionSwitcher));

            var rows = metrics
                .Where(m => m.GameModeId == selectedMode.Id)
                .Where(m => trackCollections.GetValueOrDefault(m.TrackId) == selectedCollection.Id)
                .ToList();

            return BuildEmbed(playerData.Name, playerData.Id, avatarUrl, rows, definitions, tracks, trackName, selectedMode, selectedCollection);
        }

        var card = await new PaginatedCardBuilder<int>(paginationComponentHandler)
            .WithItems([0])
            .WithViews("Game mode", modeOptions, initialMode.ToString())
            .WithSwitcher(CollectionSwitcher, "Collection", _ => collectionOptions, initialCollection?.ToString())
            .WithEmbedRenderer(Render)
            .BuildAsync();

        await FollowupEmbedAsync(card.Embed!, card.Components);
    }

    private EmbedBuilder BuildEmbed(
        string playerName,
        int playerId,
        string avatarUrl,
        List<PlayerMetric> metrics,
        List<MetricDefinition> definitions,
        Dictionary<int, string> tracks,
        string? trackName,
        GameMode mode,
        TrackCollection collection)
    {
        var lines = trackName != null
            ? FromSingleTrack(metrics, definitions)
            : CombineTracks(metrics, definitions, tracks);

        var embed = new EmbedBuilder()
            .WithColor(CardColor.Primary)
            .WithTitle($"{playerName}'s metrics")
            .WithUrl(Client.ToAbsoluteUrl($"/user/profile/{playerId}"))
            .WithThumbnailUrl(avatarUrl)
            .WithDescription(SaphiFormat.Dotted(
                trackName ?? $"{collection.DisplayName} · {metrics.Select(m => m.TrackId).Distinct().Count()} tracks played",
                mode.Name));

        if (metrics.Count == 0)
        {
            return embed.WithDescription(SaphiFormat.Dotted(trackName ?? collection.DisplayName, mode.Name)
                + "\n\nNo metrics were recorded for this game mode and collection yet.");
        }

        var first = true;

        foreach (var heading in Sections.Select(s => s.Heading).Distinct())
        {
            var types = Sections.Where(s => s.Heading == heading).Select(s => s.Type).ToHashSet();
            var sectionLines = lines.Where(l => types.Contains(l.Definition.Type)).ToList();

            if (sectionLines.Count == 0)
            {
                continue;
            }

            if (!first)
            {
                embed.WithEmptyLine();
            }

            embed.WithTwoColumns(heading, [.. sectionLines.Select(l => $"{MessageTextFormat.Bold(l.Definition.Label)}: {l.Value}")]);
            first = false;
        }

        if (lines.Any(l => l.Definition.Type == "average") && metrics.GroupBy(m => (m.TrackId, m.GameModeId)).Count() > 1)
        {
            embed.WithFooter("Averages are the mean of your averages per track.");
        }

        return embed;
    }

    /// <summary>
    /// One track: the API has already formatted every value. A track raced in several modes has one row per mode,
    /// which are merged the way repeated sessions merge.
    /// </summary>
    private static List<MetricLine> FromSingleTrack(List<PlayerMetric> metrics, List<MetricDefinition> definitions) =>
        [.. metrics
            .GroupBy(m => m.Key)
            .Select(group =>
            {
                var definition = FindDefinition(group.First(), definitions);
                var value = group.Count() == 1
                    ? group.First().FormattedValue ?? Format(group.First().Value, definition.Format)
                    : Merge(group.ToList(), definition, tracks: null);

                return value != null ? new MetricLine(definition, value) : null;
            })
            .OfType<MetricLine>()
            .OrderBy(l => definitions.IndexOf(l.Definition))];

    /// <summary>Every track: merge each metric the way its type says repeated sessions merge.</summary>
    private static List<MetricLine> CombineTracks(List<PlayerMetric> metrics, List<MetricDefinition> definitions, Dictionary<int, string> tracks)
    {
        var lines = new List<MetricLine>();

        foreach (var group in metrics.GroupBy(m => m.Key))
        {
            var definition = FindDefinition(group.First(), definitions);

            // a best lap only means something on its own track
            if (definition.Key.StartsWith("best_lap", StringComparison.Ordinal))
            {
                continue;
            }

            var value = Merge(group.ToList(), definition, tracks);

            if (value != null)
            {
                lines.Add(new MetricLine(definition, value));
            }
        }

        return [.. lines.OrderBy(l => definitions.IndexOf(l.Definition))];
    }

    /// <summary>
    /// Merges the rows of one metric the way its type says repeated sessions merge.
    /// With <paramref name="tracks"/> a best also names the track it was set on.
    /// </summary>
    private static string? Merge(List<PlayerMetric> rows, MetricDefinition definition, Dictionary<int, string>? tracks) => definition.Type switch
    {
        "cumulative" => Format(rows.Sum(m => m.Value), definition.Format),
        "maximum" => FormatBest(rows.MaxBy(m => m.Value)!, definition, tracks),
        "minimum" => FormatBest(rows.MinBy(m => m.Value)!, definition, tracks),
        "average" => Format(rows.Average(m => m.Value), definition.Format),
        "boolean" => rows.Any(m => m.Value > 0) ? "✅" : "❌",
        _ => null
    };

    private static string FormatBest(PlayerMetric metric, MetricDefinition definition, Dictionary<int, string>? tracks) =>
        tracks == null
            ? Format(metric.Value, definition.Format)
            : $"{Format(metric.Value, definition.Format)} {MessageTextFormat.Italic($"on {tracks.GetValueOrDefault(metric.TrackId, $"track {metric.TrackId}")}")}";

    private static MetricDefinition FindDefinition(PlayerMetric metric, List<MetricDefinition> definitions) =>
        definitions.FirstOrDefault(d => d.Key == metric.Key)
            ?? new MetricDefinition { Key = metric.Key, Label = metric.Label, Type = "maximum", Format = "float" };

    private static string Format(double value, string format) => format switch
    {
        "duration" => FormatDuration(value),
        "seconds" => $"{value.ToString("0.00", CultureInfo.InvariantCulture)}s",
        "integer" => SaphiFormat.Number(value),
        "boolean" => value > 0 ? "✅" : "❌",
        "speed" => SaphiFormat.Number(value, 1),
        "distance" => SaphiFormat.Number(value),
        _ => SaphiFormat.Number(value, Math.Abs(value) >= 1000 ? 0 : 2)
    };

    /// <summary>Durations come in seconds; long ones read better as hours and minutes.</summary>
    private static string FormatDuration(double seconds)
    {
        var span = TimeSpan.FromSeconds(seconds);

        if (span.TotalHours >= 1)
        {
            return $"{(int)span.TotalHours}h {span.Minutes}m";
        }

        return span.TotalMinutes >= 1
            ? $"{span.Minutes}m {span.Seconds}s"
            : $"{span.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture)}s";
    }
}
