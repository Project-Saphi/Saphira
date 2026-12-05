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
using Saphira.Saphi.Core.Entity.Leaderboard;
using Saphira.Saphi.Core.Entity.Reference;
using Saphira.Saphi.Interaction.Autocompletion.ValueProvider;

namespace Saphira.Discord.Interaction.SlashCommand;

[RequireCooldownExpired(15)]
[RequireTextChannel]
[RequireCommandAllowedChannel]
public class PBsCommand(ISaphiApiClient client, SaphiCatalog catalog, PaginationComponentHandler paginationComponentHandler) : SaphiCommand(client, catalog)
{
    // five rows of two, as the avatar leaves room for two columns
    private const int EntriesPerPage = 10;
    private const string AllCategories = "all";
    private const string ModeSwitcher = "mode";
    private const string CollectionSwitcher = "collection";

    public override SlashCommandMetadata GetMetadata()
    {
        return new SlashCommandMetadata(
            "/pbs TheKoji",
            $"Shows your own PBs when no player is given. Switch game mode, collection and category below the PBs. {EntriesPerPage} submissions per page"
        );
    }

    [SlashCommand("pbs", "Get the personal best times of a player")]
    public async Task HandleCommand(
        [Summary(description: "The player (default: you)")]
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

        var avatarUrl = await Avatar.GetUrlAsync(playerData.Id);

        var initialMode = await Catalog.GetGameModeAsync(mode);
        var initialCollection = await Catalog.GetCollectionAsync(collection);
        var modes = await Catalog.GetRankedGameModesAsync();
        var collections = await Catalog.GetCollectionsAsync();
        var categoriesByMode = new Dictionary<int, List<Category>>();

        foreach (var m in modes)
        {
            categoriesByMode[m.Id] = await Catalog.GetCategoriesForModeAsync(m);
        }

        string? fetchError = null;

        GameMode SelectedMode(IReadOnlyDictionary<string, string?> selections) =>
            modes.FirstOrDefault(m => m.Id.ToString() == selections.GetValueOrDefault(ModeSwitcher)) ?? initialMode;

        TrackCollection? SelectedCollection(IReadOnlyDictionary<string, string?> selections) =>
            collections.FirstOrDefault(c => c.Id.ToString() == selections.GetValueOrDefault(CollectionSwitcher)) ?? initialCollection;

        // "All categories" plus the categories the selected mode is timed in; nothing to pick when it has only one
        List<CardViewOption> CategoryOptions(IReadOnlyDictionary<string, string?> selections)
        {
            var categories = categoriesByMode.GetValueOrDefault(SelectedMode(selections).Id, []);

            return categories.Count > 1
                ? [new CardViewOption(AllCategories, "All categories", Emote: SaphiIcons.AllCategories), .. categories.Select(c => new CardViewOption(c.Id.ToString(), c.Name, Emote: SaphiIcons.Category(c.Id)))]
                : [];
        }

        var card = await new PaginatedCardBuilder<PlayerPB>(paginationComponentHandler)
            .WithPageSize(EntriesPerPage)
            .WithSwitcher(ModeSwitcher, "Game mode", _ => [.. modes.Select(m => new CardViewOption(m.Id.ToString(), m.Name, Emote: SaphiIcons.GameMode(m)))], initialMode.Id.ToString())
            .WithSwitcher(CollectionSwitcher, "Collection", _ => [.. collections.Select(c => new CardViewOption(c.Id.ToString(), c.DisplayName, Emote: SaphiIcons.Collection(c)))], initialCollection?.Id.ToString())
            .WithSwitcher(CardSwitcher.ViewKey, "Category", CategoryOptions, AllCategories)
            .WithFetch(async request =>
            {
                var categoryId = int.TryParse(request.View, out var id) ? id : (int?)null;
                var result = await Client.GetPlayerPBsAsync(playerData.Id, SelectedCollection(request.Selections)?.Id, SelectedMode(request.Selections).Id, categoryId, page: request.Page, perPage: request.PageSize);
                fetchError = result.Success ? null : result.ErrorMessage;

                return new PageResult<PlayerPB>(result.Response?.Data ?? [], result.Response?.Meta.Total ?? 0);
            })
            .WithEmbedRenderer(page =>
            {
                var gameMode = SelectedMode(page.Selections);
                var collectionName = SelectedCollection(page.Selections)?.DisplayName ?? TrackCollection.ToDisplayName("Saphi");
                var showCategory = page.View is null or AllCategories && categoriesByMode.GetValueOrDefault(gameMode.Id, []).Count > 1;

                // a small card per PB, two side by side next to the avatar
                var embed = new EmbedBuilder()
                    .WithColor(CardColor.Primary)
                    .WithTitle($"{playerData.Name}'s personal bests")
                    .WithUrl(Client.ToAbsoluteUrl($"/user/profile/{playerData.Id}"))
                    .WithThumbnailUrl(avatarUrl)
                    .WithDescription(SaphiFormat.Dotted(gameMode.Name, collectionName, $"{page.TotalItems:N0} PBs"));

                if (page.Items.Count == 0)
                {
                    return embed.WithDescription(fetchError != null
                        ? $"The personal best times couldn't be loaded: {fetchError}"
                        : $"{SaphiFormat.Escape(playerData.Name)} has no {gameMode.Name} submissions on {collectionName} yet.");
                }

                foreach (var pb in page.Items)
                {
                    var name = showCategory ? $"{pb.TrackName} · {pb.CategoryName}" : pb.TrackName;
                    embed.AddField(name, DescribePB(pb, gameMode), inline: true);
                }

                return embed;
            })
            .WithOwner(Context.User.Id)
            .BuildAsync();

        if (fetchError != null)
        {
            paginationComponentHandler.UnregisterPagination(card.Id);
            await FollowupApiErrorAsync("personal best times", fetchError);
            return;
        }

        await FollowupEmbedAsync(card.Embed!, card.Components);
    }

    /// <summary>The time and how it ranks first, then how it was driven and when.</summary>
    private static string DescribePB(PlayerPB pb, GameMode gameMode)
    {
        var lines = new List<string>
        {
            SaphiFormat.Join(
                MessageTextFormat.Bold(SaphiFormat.Score(pb, gameMode)),
                SaphiFormat.Standard(pb.StandardId, pb.StandardName)),
            SaphiFormat.Dotted(
                pb.Rank is > 0 ? SaphiFormat.Rank(pb.Rank) : null,
                SaphiFormat.Join(SaphiFormat.Character(pb.CharacterName), SaphiFormat.Engine(pb.EngineName)))
        };

        if (SaphiFormat.Relative(pb.SubmittedAt) is { Length: > 0 } submitted)
        {
            lines.Add(MessageTextFormat.Subtext($"submitted {submitted}"));
        }

        return string.Join("\n", lines);
    }
}
