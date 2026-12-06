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
using Saphira.Saphi.Core.Entity;
using Saphira.Saphi.Core.Entity.Reference;
using Saphira.Saphi.Interaction.Autocompletion.ValueProvider;

namespace Saphira.Discord.Interaction.SlashCommand;

[RequireCooldownExpired]
[RequireTextChannel]
[RequireCommandAllowedChannel]
public class MatchupCommand(ISaphiApiClient client, SaphiCatalog catalog, PaginationComponentHandler paginationComponentHandler, Configuration configuration) : SaphiCommand(client, catalog)
{
    private const string Name = "matchup";

    private int EntriesPerPage => configuration.Commands.For(Name).EntriesPerPage;

    private const string AllCategories = "all";

    public override SlashCommandMetadata GetMetadata()
    {
        return new SlashCommandMetadata(
            "/matchup Niikasd",
            "Compares you against the opponent unless another player is given. Only tracks both have played count"
        );
    }

    [SlashCommand(Name, "Compare two players head to head on every track they have both played")]
    public async Task HandleCommand(
        [Summary(description: "The player to compare against")]
        [Autocomplete(typeof(GenericAutocompleteHandler<PlayerValueProvider>))] int opponent,
        [Summary(description: "The other player (default: you)")]
        [Autocomplete(typeof(GenericAutocompleteHandler<PlayerValueProvider>))] int? player = null,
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

        if (playerData.Id == opponent)
        {
            await FollowupWarningAsync("Pick two different players to compare.");
            return;
        }

        var gameMode = await Catalog.GetGameModeAsync(mode);
        var result = await Client.GetMatchupAsync(playerData.Id, opponent, collection, gameMode.Id);

        if (!result.Success || result.Response == null)
        {
            await FollowupApiErrorAsync("the matchup", result.ErrorMessage);
            return;
        }

        var matchup = result.Response.Data.FirstOrDefault();

        if (matchup == null)
        {
            await FollowupErrorAsync("One or both players don't exist.");
            return;
        }

        if (matchup.Comparisons.Count == 0)
        {
            await FollowupWarningAsync($"{Bold(SaphiFormat.Escape(matchup.Player1.Name))} and {Bold(SaphiFormat.Escape(matchup.Player2.Name))} have no {gameMode.Name} tracks in common.");
            return;
        }

        var categories = await Catalog.GetCategoriesForModeAsync(gameMode);
        var collectionName = await Catalog.GetCollectionNameAsync(collection);

        var views = categories.Count > 1
            ? [new CardViewOption(AllCategories, "All categories", Emote: SaphiIcons.AllCategories), .. categories.Select(c => new CardViewOption(c.Id.ToString(), c.Name, Emote: SaphiIcons.Category(c.Id)))]
            : new List<CardViewOption>();

        var collectionData = await Catalog.GetCollectionAsync(collection);

        List<MatchupComparison> ComparisonsFor(string? view) => [.. matchup.Comparisons
            .Where(c => !int.TryParse(view, out var categoryId) || c.CategoryId == categoryId)
            .OrderBy(c => c.Winner == 0 ? 3 : c.Winner)
            .ThenBy(c => Math.Abs(c.Difference))
            .ThenBy(c => c.TrackName)];

        var card = await new PaginatedCardBuilder<MatchupComparison>(paginationComponentHandler)
            .WithPageSize(EntriesPerPage)
            .WithViews("Category", views)
            .WithItems(ComparisonsFor)
            .WithRenderer(page =>
            {
                var comparisons = ComparisonsFor(page.View);
                var categoryId = int.TryParse(page.View, out var id) ? id : (int?)null;
                var categoryName = categoryId.HasValue ? categories.FirstOrDefault(c => c.Id == categoryId)?.Name : null;
                var showCategory = categoryId == null && categories.Count > 1;

                var modeLabel = SaphiFormat.Join(SaphiIcons.GameMode(gameMode)?.ToString(), MessageTextFormat.Bold(gameMode.Name));
                var context = categories.Count > 1
                    ? $"{modeLabel} — {SaphiFormat.Join((categoryId.HasValue ? SaphiIcons.Category(categoryId.Value) : SaphiIcons.AllCategories)?.ToString(), MessageTextFormat.Bold(categoryName ?? "All categories"))}"
                    : modeLabel;

                var facts = MessageTextFormat.Subtext(SaphiFormat.Dotted(
                    $"⚔️ {comparisons.Count} shared {(comparisons.Count == 1 ? "time" : "times")}",
                    $"{SaphiIcons.Collection(collectionData)} {collectionName}"));

                var container = Card.Create()
                    .WithHeaderLines($"{SaphiFormat.Escape(matchup.Player1.Name)} vs {SaphiFormat.Escape(matchup.Player2.Name)}", [context, facts])
                    .WithDivider()
                    .WithText(BuildScoreLine(matchup, comparisons))
                    .WithDivider();

                if (comparisons.Count == 0)
                {
                    return container.WithText("No shared times in this category.");
                }

                var first = true;

                foreach (var group in page.Items.GroupBy(c => c.Winner))
                {
                    if (!first)
                    {
                        container.WithDivider();
                    }

                    first = false;

                    var total = comparisons.Count(c => c.Winner == group.Key);
                    var lines = group.Select(c => BuildComparisonLine(c, gameMode, showCategory)).Prepend(BuildGroupHeading(matchup, group.Key, total));
                    container.WithLines(lines);
                }

                return container;
            })
            .WithOwner(Context.User.Id)
            .BuildAsync();

        await FollowupCardAsync(card.Components);
    }

    /// <summary>"🇩🇪 Garma 15 — 12 Niikasd 🇫🇮" with who leads underneath.</summary>
    private static string BuildScoreLine(MatchupResult matchup, List<MatchupComparison> comparisons)
    {
        var player1Wins = comparisons.Count(c => c.Winner == 1);
        var player2Wins = comparisons.Count(c => c.Winner == 2);
        var ties = comparisons.Count - player1Wins - player2Wins;

        var score = $"{SaphiFormat.Player(matchup.Player1.Name, matchup.Player1.CountryName)} {MessageTextFormat.Bold(player1Wins.ToString())} — " +
            $"{MessageTextFormat.Bold(player2Wins.ToString())} {MessageTextFormat.Bold(SaphiFormat.Escape(matchup.Player2.Name))} {SaphiFormat.Country(matchup.Player2.CountryName)}";

        var verdict = player1Wins == player2Wins
            ? "Dead even"
            : $"{SaphiFormat.Escape(player1Wins > player2Wins ? matchup.Player1.Name : matchup.Player2.Name)} leads by {Math.Abs(player1Wins - player2Wins)}";

        if (ties > 0)
        {
            verdict += $" · {ties} {(ties == 1 ? "tie" : "ties")}";
        }

        return $"{score}\n{MessageTextFormat.Subtext(verdict)}";
    }

    private static string BuildGroupHeading(MatchupResult matchup, int winner, int count) => winner switch
    {
        1 => $"{SaphiFormat.Player(matchup.Player1.Name, matchup.Player1.CountryName)} won {count}",
        2 => $"{SaphiFormat.Player(matchup.Player2.Name, matchup.Player2.CountryName)} won {count}",
        _ => $"🤝 {MessageTextFormat.Bold("Tied")} {count}"
    };

    /// <summary>"Track — winner's time vs loser's time (+gap)"; on a tie both times are the same.</summary>
    private static string BuildComparisonLine(MatchupComparison comparison, GameMode gameMode, bool showCategory)
    {
        var (winnerTime, loserTime) = comparison.Winner == 2
            ? (comparison.Player2TimeFormatted, comparison.Player1TimeFormatted)
            : (comparison.Player1TimeFormatted, comparison.Player2TimeFormatted);

        var gap = comparison.Winner == 0 || string.IsNullOrWhiteSpace(comparison.DifferenceFormatted) || comparison.DifferenceFormatted == "-"
            ? null
            : $"(+{comparison.DifferenceFormatted.TrimStart('-', '+')}{(gameMode.IsScoredInPoints ? " pts" : "")})";

        var track = MessageTextFormat.Bold(comparison.TrackName) + (showCategory ? $" ({comparison.CategoryName})" : "");

        return $"{track} — {SaphiFormat.Join(SaphiFormat.Score(winnerTime, gameMode), "vs", SaphiFormat.Score(loserTime, gameMode), gap)}";
    }
}
