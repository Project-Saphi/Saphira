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
using Saphira.Saphi.Core.Entity.Ranking;
using Saphira.Saphi.Interaction.Autocompletion.ValueProvider;
using System.Globalization;

namespace Saphira.Discord.Interaction.SlashCommand;

[RequireCooldownExpired]
[RequireTextChannel]
[RequireCommandAllowedChannel]
public class RankingsCommand(ISaphiApiClient client, SaphiCatalog catalog, PaginationComponentHandler paginationComponentHandler, Configuration configuration) : SaphiCommand(client, catalog)
{
    private const string Name = "rankings";

    private int EntriesPerPage => configuration.Commands.For(Name).EntriesPerPage;

    public enum RankingScope
    {
        [ChoiceDisplay("Players")]
        Players,

        [ChoiceDisplay("Countries")]
        Countries
    }

    public enum RankingChoice
    {
        [ChoiceDisplay("Points")]
        Points,

        [ChoiceDisplay("Average Finish")]
        AverageFinish,

        [ChoiceDisplay("Average Rank")]
        AverageRank,

        [ChoiceDisplay("Total Time")]
        TotalTime,

        [ChoiceDisplay("SR:PR")]
        SrPr,

        [ChoiceDisplay("Medal Table")]
        MedalTable,

        [ChoiceDisplay("Percentile")]
        Percentile
    }

    public override SlashCommandMetadata GetMetadata()
    {
        return new SlashCommandMetadata(
            "/rankings type:Medal Table scope:Countries",
            $"{EntriesPerPage} entries per page. Switch rankings with the dropdown"
        );
    }

    [SlashCommand(Name, "View the player or country rankings")]
    public async Task HandleCommand(
        [Summary(description: "What to rank by (default: Points)")] RankingChoice type = RankingChoice.Points,
        [Summary(description: "Rank players or countries (default: Players)")] RankingScope scope = RankingScope.Players,
        [Summary(description: "Game mode (default: Time Trial)")]
        [Autocomplete(typeof(GenericAutocompleteHandler<GameModeValueProvider>))] int? mode = null,
        [Summary(description: "Track collection (default: Saphi Tracks)")]
        [Autocomplete(typeof(GenericAutocompleteHandler<CollectionValueProvider>))] int? collection = null,
        [Summary(description: "Only one category (default: all)")]
        [Autocomplete(typeof(GenericAutocompleteHandler<CategoryValueProvider>))] int? category = null,
        [Summary(description: "Only submissions with this engine")]
        [Autocomplete(typeof(GenericAutocompleteHandler<EngineValueProvider>))] int? engine = null,
        [Summary(description: "Only players from this country")]
        [Autocomplete(typeof(GenericAutocompleteHandler<CountryValueProvider>))] int? country = null
        )
    {
        await DeferAsync();

        var gameMode = await Catalog.GetGameModeAsync(mode);
        var collectionName = await Catalog.GetCollectionNameAsync(collection);
        var categoryNames = await Catalog.GetCategoryNamesAsync();
        var categoryName = category.HasValue ? categoryNames.GetValueOrDefault(category.Value) : null;

        if (category.HasValue && categoryName == null)
        {
            await FollowupErrorAsync($"There is no category with ID {category.Value}.");
            return;
        }
        var countries = scope == RankingScope.Countries;
        var trackCount = 0;
        string? fetchError = null;

        var rankingTypes = Enum.GetValues<RankingType>()
            .Where(t => t != RankingType.TotalTime || !gameMode.IsScoredInPoints)
            .ToList();

        var initialType = rankingTypes.Contains(ToRankingType(type)) ? ToRankingType(type) : RankingType.Points;

        var card = await new PaginatedCardBuilder<RankingEntry>(paginationComponentHandler)
            .WithPageSize(EntriesPerPage)
            .WithViews("Ranking", rankingTypes.Select(t => new CardViewOption(t.ToString(), t.ToDisplayName(), Emote: SaphiIcons.Ranking(t))), initialType.ToString())
            .WithFetch(async request =>
            {
                var rankingType = Enum.Parse<RankingType>(request.View!);
                var result = await Client.GetRankingsAsync(rankingType, countries, collection, gameMode.Id, categoryName, country, engine, request.Page, request.PageSize);
                fetchError = result.Success ? null : result.ErrorMessage;
                trackCount = result.Response?.Meta.TrackCounts?.Total ?? 0;

                return new PageResult<RankingEntry>(result.Response?.Data ?? [], result.Response?.Meta.Total ?? 0);
            })
            .WithRenderer(page =>
            {
                var rankingType = Enum.Parse<RankingType>(page.View!);
                var subtitle = SaphiFormat.Dotted(gameMode.Name, collectionName, categoryName, $"{trackCount} tracks", $"{page.TotalItems:N0} {(countries ? "countries" : "players")}");

                var container = Card.Create()
                    .WithHeader($"{rankingType.ToDisplayName()} Rankings", subtitle)
                    .WithDivider();

                if (page.Items.Count == 0)
                {
                    return container.WithText(fetchError != null
                        ? $"The rankings couldn't be loaded: {fetchError}"
                        : "Nobody is ranked with these filters yet.");
                }

                return container.WithLines(page.Items.Select(entry => SaphiFormat.Join(
                    SaphiFormat.Rank(entry.Rank),
                    countries
                        ? SaphiFormat.Player(entry.CountryName ?? entry.Name ?? "Unknown", entry.CountryName)
                        : SaphiFormat.Player(entry.Name ?? entry.Username ?? "Unknown", entry.CountryName),
                    "–",
                    FormatValue(entry, rankingType, category),
                    FormatCoverage(entry, rankingType, category))));
            })
            .WithOwner(Context.User.Id)
            .BuildAsync();

        if (fetchError != null)
        {
            paginationComponentHandler.UnregisterPagination(card.Id);
            await FollowupApiErrorAsync("the rankings", fetchError);
            return;
        }

        await FollowupCardAsync(card.Components);
    }

    /// <summary>
    /// The ranked value. With a category the API only re-sorts the ranking and leaves the headline values overall,
    /// so the category's own value is read from the entry's per-category maps.
    /// </summary>
    private static string FormatValue(RankingEntry entry, RankingType rankingType, int? categoryId)
    {
        var key = categoryId?.ToString();

        T? ForCategory<T>(Dictionary<string, T>? byCategory, T overall) =>
            key == null ? overall : byCategory != null && byCategory.TryGetValue(key, out var value) ? value : default;

        return rankingType switch
        {
            RankingType.Points => $"{SaphiFormat.Number(ForCategory(entry.PointsByCategory, entry.Points) ?? 0)} pts",
            RankingType.AverageFinish => FormatDecimal(ForCategory(entry.AverageByCategory, entry.AverageFinish)),
            RankingType.AverageRank => SaphiFormat.Join(
                SaphiFormat.Standard(ForCategory(entry.StandardByCategory, entry.StandardId), ForCategory(entry.StandardNameByCategory, entry.StandardName)),
                FormatDecimal(ForCategory(entry.AverageByCategory, entry.AverageRank))),
            RankingType.TotalTime => (key == null ? entry.TotalTimeFormatted : entry.TimeByCategory?.GetValueOrDefault(key)?.TotalFormatted) ?? "–",
            RankingType.SrPr => ForCategory(entry.SrPrByCategory, entry.SrPr) is double srPr ? SaphiFormat.Percent(srPr) : "–",
            RankingType.MedalTable => $"🥇 {entry.GetMedalCount("1", categoryId)} 🥈 {entry.GetMedalCount("2", categoryId)} 🥉 {entry.GetMedalCount("3", categoryId)}",
            RankingType.Percentile => FormatDecimal(ForCategory(entry.PercentileByCategory, entry.Percentile), 2),
            _ => ""
        };
    }

    /// <summary>
    /// Averages are only comparable between players who have covered the same tracks, so say how many they have.
    /// Per-category coverage is only reported for the total time, so for other rankings it is left out when a category is set.
    /// </summary>
    private static string? FormatCoverage(RankingEntry entry, RankingType rankingType, int? categoryId)
    {
        if (rankingType is RankingType.Points or RankingType.MedalTable)
        {
            return null;
        }

        var (submitted, total) = categoryId.HasValue
            ? entry.TimeByCategory?.GetValueOrDefault(categoryId.Value.ToString()) is { } time && rankingType == RankingType.TotalTime
                ? (time.Submitted, time.Tracks)
                : (0, 0)
            : (entry.TracksSubmitted, entry.TotalTracks ?? 0);

        return total > 0 && submitted < total
            ? MessageTextFormat.Italic($"({submitted}/{total})")
            : null;
    }

    private static string FormatDecimal(double? value, int decimals = 3) =>
        value?.ToString($"F{decimals}", CultureInfo.InvariantCulture) ?? "–";

    private static RankingType ToRankingType(RankingChoice choice) => choice switch
    {
        RankingChoice.Points => RankingType.Points,
        RankingChoice.AverageFinish => RankingType.AverageFinish,
        RankingChoice.AverageRank => RankingType.AverageRank,
        RankingChoice.TotalTime => RankingType.TotalTime,
        RankingChoice.SrPr => RankingType.SrPr,
        RankingChoice.MedalTable => RankingType.MedalTable,
        RankingChoice.Percentile => RankingType.Percentile,
        _ => RankingType.Points
    };
}
