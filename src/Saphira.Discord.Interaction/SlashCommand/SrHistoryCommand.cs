using Discord;
using Discord.Interactions;
using Saphira.Core;
using Saphira.Discord.Core.Interaction.Autocompletion;
using Saphira.Discord.Core.Interaction.Precondition;
using Saphira.Discord.Interaction.Formatting;
using Saphira.Discord.Interaction.SlashCommand.Metadata;
using Saphira.Discord.Messaging;
using Saphira.Discord.Pagination;
using Saphira.Discord.Pagination.Builder;
using Saphira.Discord.Pagination.Component;
using Saphira.Saphi.Api;
using Saphira.Saphi.Core;
using Saphira.Saphi.Core.Entity.Leaderboard;
using Saphira.Saphi.Core.Entity.Reference;
using Saphira.Saphi.Interaction.Autocompletion.ValueProvider;

namespace Saphira.Discord.Interaction.SlashCommand;

[RequireCooldownExpired]
[RequireTextChannel]
[RequireCommandAllowedChannel]
public class SrHistoryCommand(ISaphiApiClient client, SaphiCatalog catalog, PaginationComponentHandler paginationComponentHandler, Configuration configuration) : SaphiCommand(client, catalog)
{
    private const string Name = "sr-history";

    private int EntriesPerPage => configuration.Commands.For(Name).EntriesPerPage;

    private const string ModeSwitcher = "mode";

    /// <summary>One card of the timeline: a record or a discovery.</summary>
    private record HistoryRow(DateTimeOffset? Date, string Name, string Value);

    private record History(List<HistoryRow> Rows, SiteRecordHistoryEntry? Current, int RecordCount, string? Error);

    public override SlashCommandMetadata GetMetadata()
    {
        return new SlashCommandMetadata(
            "/sr-history Drive Thru Danger",
            "Oldest first, opening on the newest page with the current record (👑) last. Shortcut and tech discoveries are marked with 📌"
        );
    }

    [SlashCommand(Name, "Show how the site record of a track progressed over time")]
    public async Task HandleCommand(
        [Summary(description: "The track")]
        [Autocomplete(typeof(GenericAutocompleteHandler<TrackValueProvider>))] int track,
        [Summary(description: "Game mode (default: Time Trial, or Crystal Challenge on battle arenas)")]
        [Autocomplete(typeof(GenericAutocompleteHandler<GameModeValueProvider>))] int? mode = null,
        [Summary(description: "Category to open (default: the mode's first)")]
        [Autocomplete(typeof(GenericAutocompleteHandler<CategoryValueProvider>))] int? category = null
        )
    {
        await DeferAsync();

        var trackData = await GetTrackAsync(track);

        if (trackData == null)
        {
            return;
        }

        var gameMode = await Catalog.GetGameModeForTrackAsync(trackData, mode);

        if (!gameMode.IsPlayableOn(trackData.TypeId))
        {
            await FollowupWarningAsync($"{Bold(trackData.Name)} can't be played in {Bold(gameMode.Name)}.");
            return;
        }

        var modes = (await Catalog.GetRankedGameModesAsync()).Where(m => m.IsPlayableOn(trackData.TypeId)).ToList();
        var categoriesByMode = new Dictionary<int, List<Category>>();

        foreach (var playableMode in modes)
        {
            categoriesByMode[playableMode.Id] = await Catalog.GetCategoriesForModeAsync(playableMode);
        }

        var categories = categoriesByMode.GetValueOrDefault(gameMode.Id) ?? await Catalog.GetCategoriesForModeAsync(gameMode);

        if (category.HasValue && categories.All(c => c.Id != category.Value))
        {
            await FollowupWarningAsync($"{Bold(gameMode.Name)} times are only recorded as {string.Join(" or ", categories.Select(c => Bold(c.Name)))}.");
            return;
        }

        var listing = await Catalog.GetLeaderboardTrackAsync(trackData, gameMode);
        var thumbnailUrl = Client.ToAbsoluteUrl(trackData.ThumbnailUrl ?? listing?.ThumbnailUrl);
        var trackUrl = Client.ToAbsoluteUrl($"/tracks/{trackData.Id}");
        var histories = new Dictionary<(int Mode, string? Category), History>();

        GameMode SelectedMode(IReadOnlyDictionary<string, string?> selections) =>
            modes.FirstOrDefault(m => m.Id.ToString() == selections.GetValueOrDefault(ModeSwitcher)) ?? gameMode;

        async Task<History> LoadAsync(GameMode selectedMode, string? view)
        {
            if (!histories.TryGetValue((selectedMode.Id, view), out var history) || history.Error != null)
            {
                history = await LoadHistoryAsync(trackData.Id, selectedMode, int.TryParse(view, out var id) ? id : null);
                histories[(selectedMode.Id, view)] = history;
            }

            return history;
        }

        var card = await new PaginatedCardBuilder<HistoryRow>(paginationComponentHandler)
            .WithPageSize(EntriesPerPage)
            .StartOnLastPage()
            .WithSwitcher(ModeSwitcher, "Game mode", _ => [.. modes.Select(m => new CardViewOption(m.Id.ToString(), m.Name, Emote: SaphiIcons.GameMode(m)))], gameMode.Id.ToString())
            .WithSwitcher(CardSwitcher.ViewKey, "Category", selections =>
                [.. categoriesByMode.GetValueOrDefault(SelectedMode(selections).Id, []).Select(c => new CardViewOption(c.Id.ToString(), c.Name, Emote: SaphiIcons.Category(c.Id)))],
                (category ?? categories.FirstOrDefault()?.Id)?.ToString())
            .WithFetch(async request =>
            {
                var history = await LoadAsync(SelectedMode(request.Selections), request.View);
                var rows = history.Rows.Skip((request.Page - 1) * request.PageSize).Take(request.PageSize).ToList();
                return new PageResult<HistoryRow>(rows, history.Rows.Count);
            })
            .WithEmbedRenderer(page =>
            {
                var selectedMode = SelectedMode(page.Selections);
                var history = histories[(selectedMode.Id, page.View)];
                var modeCategories = categoriesByMode.GetValueOrDefault(selectedMode.Id, []);
                var selectedCategory = modeCategories.FirstOrDefault(c => c.Id.ToString() == page.View);

                var details = new List<string>
                {
                    Stat("Game Mode", SaphiFormat.Join(SaphiIcons.GameMode(selectedMode)?.ToString(), selectedMode.Name))
                };

                if (modeCategories.Count > 1 && selectedCategory != null)
                {
                    details.Add(Stat("Category", SaphiFormat.Join(SaphiIcons.Category(selectedCategory.Id)?.ToString(), selectedCategory.Name)));
                }

                details.Add(Stat("Records", $"{history.RecordCount:N0}"));

                if (history.Current != null)
                {
                    details.Add(Stat("Current Record", SaphiFormat.Join(
                        MessageTextFormat.Bold(SaphiFormat.Score(history.Current.TimeFormatted, selectedMode)),
                        "by",
                        SaphiFormat.Player(history.Current.Name, history.Current.CountryName),
                        SaphiFormat.Relative(history.Current.SubmitDate) is { Length: > 0 } since ? $"since {since}" : null)));
                }

                var embed = new EmbedBuilder()
                    .WithColor(CardColor.Record)
                    .WithTitle($"{trackData.Name} · Record History")
                    .WithDescription(string.Join("\n", details));

                if (trackUrl != null)
                {
                    embed.WithUrl(trackUrl);
                }

                if (thumbnailUrl != null)
                {
                    embed.WithThumbnailUrl(thumbnailUrl);
                }

                if (page.Items.Count == 0)
                {
                    return embed.WithDescription(string.Join("\n", details) + "\n\n" +
                        (history.Error ?? $"There are no {selectedCategory?.Name ?? selectedMode.Name} submissions on this track yet."));
                }

                foreach (var row in page.Items)
                {
                    embed.AddField(row.Name, row.Value, inline: true);
                }

                return embed;
            })
            .WithOwner(Context.User.Id)
            .BuildAsync();

        await FollowupEmbedAsync(card.Embed!, card.Components);
    }

    private async Task<History> LoadHistoryAsync(int trackId, GameMode gameMode, int? categoryId)
    {
        var result = await Client.GetSiteRecordHistoryAsync(trackId, gameMode.Id, categoryId);

        if (!result.Success || result.Response == null)
        {
            return new History([], null, 0, $"Failed to retrieve the record history: {result.ErrorMessage ?? "Unknown error"}");
        }

        var records = result.Response.Data;
        var current = records.LastOrDefault();

        var showVersion = records.Select(r => r.TrackMediaVersion).Distinct().Count() > 1;

        var rows = records
            .Select(r => new HistoryRow(
                SaphiTimestamp.Parse(r.SubmitDate),
                (r == current ? "👑 " : "") + SaphiFormat.Score(r.TimeFormatted, gameMode),
                DescribeRecord(r, showVersion)))
            .Concat(result.Response.Meta.Events
                .Select(e => new HistoryRow(
                    SaphiTimestamp.Parse(e.Date),
                    $"📌 {e.Name}",
                    string.Join("\n", new[]
                    {
                        string.IsNullOrEmpty(e.Type) ? null : MessageTextFormat.Italic(e.Type),
                        MessageTextFormat.Subtext(SaphiFormat.Date(e.Date))
                    }.Where(l => !string.IsNullOrWhiteSpace(l))))))
            .OrderBy(r => r.Date)
            .ToList();

        return new History(rows, current, records.Count, null);
    }

    /// <summary>Who set it and how, by how much it beat the previous record, then when.</summary>
    private static string DescribeRecord(SiteRecordHistoryEntry record, bool showVersion)
    {
        var lines = new List<string>
        {
            SaphiFormat.Player(record.Name, record.CountryName),
            SaphiFormat.Dotted(
                SaphiFormat.Join(SaphiFormat.Character(record.CharacterName), SaphiFormat.Engine(record.EngineName)),
                record.ImprovementFormatted != null ? MessageTextFormat.Italic(record.ImprovementFormatted) : null),
            MessageTextFormat.Subtext(SaphiFormat.Dotted(
                SaphiFormat.Date(record.SubmitDate),
                showVersion && record.TrackMediaVersion != null ? $"v{record.TrackMediaVersion}" : null))
        };

        return string.Join("\n", lines.Where(l => !string.IsNullOrWhiteSpace(l)));
    }

    private static string Stat(string label, string value) => $"{MessageTextFormat.Bold(label)}: {value}";
}
