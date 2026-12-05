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
using Saphira.Saphi.Core.Entity.Leaderboard;
using Saphira.Saphi.Core.Entity.Reference;
using Saphira.Saphi.Core.Entity.Track;
using Saphira.Saphi.Interaction.Autocompletion.ValueProvider;

namespace Saphira.Discord.Interaction.SlashCommand;

[RequireCooldownExpired(15)]
[RequireTextChannel]
[RequireCommandAllowedChannel]
public class LeaderboardCommand(ISaphiApiClient client, SaphiCatalog catalog, PaginationComponentHandler paginationComponentHandler) : SaphiCommand(client, catalog)
{
    // 50 rows with flags and standard emotes can pass the card's text budget, which would hide the rest of the page
    private const int EntriesPerPage = 40;
    private const string ModeSwitcher = "mode";

    public override SlashCommandMetadata GetMetadata()
    {
        return new SlashCommandMetadata(
            "/leaderboard Drive Thru Danger",
            $"{EntriesPerPage} submissions per page. Switch game mode and category with the buttons"
        );
    }

    [SlashCommand("leaderboard", "Show the leaderboard of a track")]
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
            await FollowupWarningAsync($"{Bold(trackData.Name)} can't be played in {Bold(gameMode.Name)}, so it has no leaderboard there.");
            return;
        }

        // every ranked mode the track can be played in, each with the categories it is timed in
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

        var collection = await Catalog.GetCollectionAsync(trackData.CollectionId);
        var collectionName = collection?.DisplayName ?? TrackCollection.ToDisplayName(trackData.Collection);
        var listings = new Dictionary<int, LeaderboardTrack?>();
        var trackUrl = Client.ToAbsoluteUrl($"/tracks/{trackData.Id}");
        var typeName = (await Catalog.GetTrackTypesAsync()).FirstOrDefault(t => t.Id == trackData.TypeId)?.Name;
        var byline = SaphiFormat.Dotted(
            trackData.Author != null ? $"by {MessageTextFormat.Bold(SaphiFormat.Escape(trackData.Author))}" : null,
            typeName);
        string? fetchError = null;

        GameMode SelectedMode(IReadOnlyDictionary<string, string?> selections) =>
            modes.FirstOrDefault(m => m.Id.ToString() == selections.GetValueOrDefault(ModeSwitcher)) ?? gameMode;

        var card = await new PaginatedCardBuilder<TrackLeaderboardEntry>(paginationComponentHandler)
            .WithPageSize(EntriesPerPage)
            .WithSwitcher(ModeSwitcher, "Game mode", _ => [.. modes.Select(m => new CardViewOption(m.Id.ToString(), m.Name, Emote: SaphiIcons.GameMode(m)))], gameMode.Id.ToString())
            .WithSwitcher(CardSwitcher.ViewKey, "Category", selections =>
                [.. categoriesByMode.GetValueOrDefault(SelectedMode(selections).Id, []).Select(c => new CardViewOption(c.Id.ToString(), c.Name, Emote: SaphiIcons.Category(c.Id)))],
                (category ?? categories.FirstOrDefault()?.Id)?.ToString())
            .WithFetch(async request =>
            {
                var selectedMode = SelectedMode(request.Selections);
                var categoryId = int.TryParse(request.View, out var id) ? id : (int?)null;
                var result = await Client.GetTrackLeaderboardAsync(trackData.Id, selectedMode.Id, categoryId, request.Page, request.PageSize);
                fetchError = result.Success ? null : result.ErrorMessage;

                // thumbnail and player count come from the board listing of the selected mode
                if (!listings.ContainsKey(selectedMode.Id))
                {
                    listings[selectedMode.Id] = await Catalog.GetLeaderboardTrackAsync(trackData, selectedMode);
                }

                return new PageResult<TrackLeaderboardEntry>(result.Response?.Data ?? [], result.Response?.Meta.Total ?? 0);
            })
            .WithRenderer(page =>
            {
                var selectedMode = SelectedMode(page.Selections);
                var modeCategories = categoriesByMode.GetValueOrDefault(selectedMode.Id, []);
                var categoryName = modeCategories.FirstOrDefault(c => c.Id.ToString() == page.View)?.Name;
                var thumbnailUrl = Client.ToAbsoluteUrl(listings.GetValueOrDefault(selectedMode.Id)?.ThumbnailUrl);

                var categoryId = int.TryParse(page.View, out var id) ? id : (int?)null;

                // the track's name links to its page; what is being browsed is one fact per line beside the thumbnail
                var details = new List<string>
                {
                    byline,
                    Stat("Game Mode", SaphiFormat.Join(SaphiIcons.GameMode(selectedMode)?.ToString(), selectedMode.Name))
                };

                if (modeCategories.Count > 1 && categoryName != null)
                {
                    details.Add(Stat("Category", SaphiFormat.Join(categoryId.HasValue ? SaphiIcons.Category(categoryId.Value)?.ToString() : null, categoryName)));
                }

                details.Add(Stat("Collection", SaphiFormat.Join(SaphiIcons.Collection(collection).ToString(), collectionName)));
                details.Add(Stat("Players", $"{page.TotalItems:N0}"));

                var container = Card.Create()
                    .WithHeaderLines(MessageTextFormat.Link(trackData.Name, trackUrl), details, thumbnailUrl)
                    .WithDivider();

                if (page.Items.Count == 0)
                {
                    return container.WithText(fetchError != null
                        ? $"The leaderboard couldn't be loaded: {fetchError}"
                        : $"There are no {categoryName ?? selectedMode.Name} submissions on this track yet.");
                }

                var budget = Card.DefaultListBudget;

                // a divider wherever the standard changes; the board is ordered by time, so each tier is one block
                foreach (var tier in SplitByStandard(page.Items))
                {
                    if (budget < Card.DefaultListBudget)
                    {
                        container.WithDivider();
                    }

                    // [rank] [flag] [player] — [time] [standard]
                    var lines = tier.Select(entry =>
                        $"{SaphiFormat.Join(SaphiFormat.Rank(entry.Rank), SaphiFormat.Player(entry.Name, entry.CountryName))} — " +
                        SaphiFormat.Join(SaphiFormat.Score(entry, selectedMode), SaphiFormat.Standard(entry.StandardId, entry.StandardName))).ToList();

                    container.WithLines(lines, budget);
                    budget -= lines.Sum(l => l.Length + 1);
                }

                return container;
            })
            .WithOwner(Context.User.Id)
            .BuildAsync();

        if (fetchError != null)
        {
            paginationComponentHandler.UnregisterPagination(card.Id);
            await FollowupApiErrorAsync("the leaderboard", fetchError);
            return;
        }

        await FollowupCardAsync(card.Components);
    }

    private static string Stat(string label, string value) => $"{MessageTextFormat.Bold(label)}: {value}";

    /// <summary>Splits the entries into runs of consecutive entries that reach the same standard, keeping the board order.</summary>
    private static List<List<TrackLeaderboardEntry>> SplitByStandard(IReadOnlyList<TrackLeaderboardEntry> entries)
    {
        var tiers = new List<List<TrackLeaderboardEntry>>();

        foreach (var entry in entries)
        {
            if (tiers.Count == 0 || tiers[^1][0].StandardId != entry.StandardId)
            {
                tiers.Add([]);
            }

            tiers[^1].Add(entry);
        }

        return tiers;
    }
}
