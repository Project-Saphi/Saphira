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
using Saphira.Saphi.Core.Entity.Leaderboard;
using Saphira.Saphi.Core.Entity.Reference;
using Saphira.Saphi.Interaction.Autocompletion.ValueProvider;

namespace Saphira.Discord.Interaction.SlashCommand;

[RequireCooldownExpired]
[RequireTextChannel]
[RequireCommandAllowedChannel]
public class SiteRecordsCommand(ISaphiApiClient client, SaphiCatalog catalog, PaginationComponentHandler paginationComponentHandler, Configuration configuration) : SaphiCommand(client, catalog)
{
    private const string Name = "site-records";

    private int EntriesPerPage => configuration.Commands.For(Name).EntriesPerPage;

    private const string AllCategories = "all";
    private const string ModeSwitcher = "mode";
    private const string CollectionSwitcher = "collection";

    /// <summary>The records of one mode and collection, or why they couldn't be loaded.</summary>
    private record RecordSet(List<SiteRecord> Records, string? Error);

    public override SlashCommandMetadata GetMetadata()
    {
        return new SlashCommandMetadata(
            "/site-records mode:Relic Race",
            $"{EntriesPerPage} records per page. Switch game mode, collection and category below the records. Filter by engine or country to see their best times"
        );
    }

    [SlashCommand(Name, "Get the current site records (world records)")]
    public async Task HandleCommand(
        [Summary(description: "Game mode (default: Time Trial)")]
        [Autocomplete(typeof(GenericAutocompleteHandler<GameModeValueProvider>))] int? mode = null,
        [Summary(description: "Track collection (default: Saphi Tracks)")]
        [Autocomplete(typeof(GenericAutocompleteHandler<CollectionValueProvider>))] int? collection = null,
        [Summary(description: "Only records set with this engine")]
        [Autocomplete(typeof(GenericAutocompleteHandler<EngineValueProvider>))] int? engine = null,
        [Summary(description: "Only records held by players from this country")]
        [Autocomplete(typeof(GenericAutocompleteHandler<CountryValueProvider>))] int? country = null
        )
    {
        await DeferAsync();

        var initialMode = await Catalog.GetGameModeAsync(mode);
        var initialCollection = await Catalog.GetCollectionAsync(collection);
        var modes = await Catalog.GetRankedGameModesAsync();
        var collections = await Catalog.GetCollectionsAsync();
        var filters = await DescribeFiltersAsync(engine, country);
        var categoriesByMode = new Dictionary<int, List<Category>>();

        foreach (var m in modes)
        {
            categoriesByMode[m.Id] = await Catalog.GetCategoriesForModeAsync(m);
        }

        GameMode SelectedMode(IReadOnlyDictionary<string, string?> selections) =>
            modes.FirstOrDefault(m => m.Id.ToString() == selections.GetValueOrDefault(ModeSwitcher)) ?? initialMode;

        TrackCollection? SelectedCollection(IReadOnlyDictionary<string, string?> selections) =>
            collections.FirstOrDefault(c => c.Id.ToString() == selections.GetValueOrDefault(CollectionSwitcher)) ?? initialCollection;

        var recordSets = new Dictionary<(int Mode, int? Collection), RecordSet>();

        async Task<RecordSet> LoadAsync(GameMode gameMode, TrackCollection? trackCollection)
        {
            var key = (gameMode.Id, trackCollection?.Id);

            if (!recordSets.TryGetValue(key, out var set) || set.Error != null)
            {
                var result = await Client.GetSiteRecordsAsync(trackCollection?.Id, gameMode.Id, engineId: engine, countryId: country);
                set = result.Success && result.Response != null
                    ? new RecordSet(result.Response.Data, null)
                    : new RecordSet([], $"The site records couldn't be loaded: {result.ErrorMessage ?? "unknown error"}");
                recordSets[key] = set;
            }

            return set;
        }

        List<CardViewOption> CategoryOptions(IReadOnlyDictionary<string, string?> selections)
        {
            var categories = categoriesByMode.GetValueOrDefault(SelectedMode(selections).Id, []);

            return categories.Count > 1
                ? [new CardViewOption(AllCategories, "All categories", Emote: SaphiIcons.AllCategories), .. categories.Select(c => new CardViewOption(c.Id.ToString(), c.Name, Emote: SaphiIcons.Category(c.Id)))]
                : [];
        }

        var card = await new PaginatedCardBuilder<SiteRecord>(paginationComponentHandler)
            .WithPageSize(EntriesPerPage)
            .WithSwitcher(ModeSwitcher, "Game mode", _ => [.. modes.Select(m => new CardViewOption(m.Id.ToString(), m.Name, Emote: SaphiIcons.GameMode(m)))], initialMode.Id.ToString())
            .WithSwitcher(CollectionSwitcher, "Collection", _ => [.. collections.Select(c => new CardViewOption(c.Id.ToString(), c.DisplayName, Emote: SaphiIcons.Collection(c)))], initialCollection?.Id.ToString())
            .WithSwitcher(CardSwitcher.ViewKey, "Category", CategoryOptions, AllCategories)
            .WithFetch(async request =>
            {
                var set = await LoadAsync(SelectedMode(request.Selections), SelectedCollection(request.Selections));
                var records = int.TryParse(request.View, out var categoryId)
                    ? [.. set.Records.Where(r => r.CategoryId == categoryId)]
                    : set.Records;

                return new PageResult<SiteRecord>([.. records.Skip((request.Page - 1) * request.PageSize).Take(request.PageSize)], records.Count);
            })
            .WithEmbedRenderer(page =>
            {
                var gameMode = SelectedMode(page.Selections);
                var trackCollection = SelectedCollection(page.Selections);
                var set = recordSets[(gameMode.Id, trackCollection?.Id)];
                var showCategory = !int.TryParse(page.View, out _) && categoriesByMode.GetValueOrDefault(gameMode.Id, []).Count > 1;

                var details = new List<string>
                {
                    Stat("Game Mode", SaphiFormat.Join(SaphiIcons.GameMode(gameMode)?.ToString(), gameMode.Name)),
                    Stat("Collection", SaphiFormat.Join(SaphiIcons.Collection(trackCollection).ToString(), trackCollection?.DisplayName ?? TrackCollection.ToDisplayName("Saphi")))
                };

                if (filters != null)
                {
                    details.Add(Stat("Filter", filters));
                }

                details.Add(Stat("Records", $"{page.TotalItems:N0}"));

                var embed = new EmbedBuilder()
                    .WithColor(CardColor.Record)
                    .WithTitle("🏆 Site Records")
                    .WithDescription(string.Join("\n", details));

                if (page.Items.Count == 0)
                {
                    return embed.WithDescription(string.Join("\n", details) + "\n\n" + (set.Error ?? "No site records match these filters."));
                }

                foreach (var record in page.Items)
                {
                    var name = showCategory ? $"{record.TrackName} · {record.CategoryName}" : record.TrackName;
                    embed.AddField(name, DescribeRecord(record, gameMode), inline: true);
                }

                return embed;
            })
            .WithOwner(Context.User.Id)
            .BuildAsync();

        await FollowupEmbedAsync(card.Embed!, card.Components);
    }

    /// <summary>The time, who holds it and how, and since when.</summary>
    private static string DescribeRecord(SiteRecord record, GameMode gameMode)
    {
        var lines = new List<string>
        {
            SaphiFormat.Join(MessageTextFormat.Bold(SaphiFormat.Score(record, gameMode)), SaphiFormat.Standard(record.StandardId, record.StandardName)),
            SaphiFormat.Player(record.Name, record.CountryName),
            SaphiFormat.Join(SaphiFormat.Character(record.CharacterName), SaphiFormat.Engine(record.EngineName))
        };

        if (SaphiFormat.Relative(record.SubmittedAt) is { Length: > 0 } submitted)
        {
            lines.Add(MessageTextFormat.Subtext($"set {submitted}"));
        }

        return string.Join("\n", lines.Where(l => !string.IsNullOrWhiteSpace(l)));
    }

    private static string Stat(string label, string value) => $"{MessageTextFormat.Bold(label)}: {value}";

    private async Task<string?> DescribeFiltersAsync(int? engineId, int? countryId)
    {
        var parts = new List<string>();

        if (engineId.HasValue)
        {
            var engine = (await Catalog.GetReferenceDataAsync()).Engines.FirstOrDefault(e => e.Id == engineId.Value);
            parts.Add($"{engine?.Name ?? $"Engine {engineId}"} engine");
        }

        if (countryId.HasValue)
        {
            var countries = await Client.GetCountriesAsync();
            parts.Add(countries.Response?.Data.FirstOrDefault(c => c.Id == countryId.Value)?.Name ?? $"Country {countryId}");
        }

        return parts.Count == 0 ? null : string.Join(SaphiFormat.Separator, parts);
    }
}
