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
using Saphira.Saphi.Api.Response;
using Saphira.Saphi.Core.Entity.Reference;
using Saphira.Saphi.Core.Entity.User;
using Saphira.Saphi.Interaction.Autocompletion.ValueProvider;

namespace Saphira.Discord.Interaction.SlashCommand;

[RequireCooldownExpired]
[RequireTextChannel]
[RequireCommandAllowedChannel]
public class StandardsCommand(ISaphiApiClient client, SaphiCatalog catalog, PaginationComponentHandler paginationComponentHandler, Configuration configuration) : SaphiCommand(client, catalog)
{
    private const string Name = "standards";

    private int EntriesPerPage => configuration.Commands.For(Name).EntriesPerPage;

    private const string NoStandard = "➖";
    private const string CollectionSwitcher = "collection";

    /// <summary>A player's standards in one collection, or why they couldn't be loaded.</summary>
    private record StandardsSet(List<PlayerTrackStandards> Tracks, PlayerStandardsMeta? Meta, List<NamedReference> Tiers, GameMode? Mode, string? Error);

    public override SlashCommandMetadata GetMetadata()
    {
        return new SlashCommandMetadata(
            "/standards TheKoji",
            $"The best standard reached on every track. Shows your own when no player is given. Switch collection below the standards. {EntriesPerPage} tracks per page"
        );
    }

    [SlashCommand(Name, "Show which standards a player has reached on each track")]
    public async Task HandleCommand(
        [Summary(description: "The player (default: you)")]
        [Autocomplete(typeof(GenericAutocompleteHandler<PlayerValueProvider>))] int? player = null,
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

        var chosen = await Catalog.GetCollectionAsync(collection);

        if (chosen is { StandardsEnabled: false })
        {
            await FollowupWarningAsync($"{chosen.DisplayName} have no standards.");
            return;
        }

        var avatarUrl = await Avatar.GetUrlAsync(playerData.Id);
        var collections = (await Catalog.GetCollectionsAsync()).Where(c => c.StandardsEnabled).ToList();
        var tierOrder = (await Catalog.GetStandardsAsync()).ToDictionary(s => s.Id, s => s.DisplayOrder);
        var sets = new Dictionary<int, StandardsSet>();

        TrackCollection? SelectedCollection(IReadOnlyDictionary<string, string?> selections) =>
            collections.FirstOrDefault(c => c.Id.ToString() == selections.GetValueOrDefault(CollectionSwitcher)) ?? chosen;

        async Task<StandardsSet> LoadAsync(TrackCollection? trackCollection)
        {
            var key = trackCollection?.Id ?? 0;

            if (!sets.TryGetValue(key, out var set) || set.Error != null)
            {
                var result = await Client.GetPlayerStandardsAsync(playerData.Id, trackCollection?.Id);

                if (!result.Success || result.Response == null)
                {
                    set = new StandardsSet([], null, [], null, $"The standards couldn't be loaded: {result.ErrorMessage ?? "unknown error"}");
                }
                else
                {
                    var meta = result.Response.Meta;
                    var tiers = meta.Tiers.OrderBy(t => tierOrder.GetValueOrDefault(t.Id, t.Id)).ToList();
                    set = new StandardsSet(result.Response.Data, meta, tiers, await Catalog.GetGameModeAsync(meta.GameModeId), null);
                }

                sets[key] = set;
            }

            return set;
        }

        var card = await new PaginatedCardBuilder<PlayerTrackStandards>(paginationComponentHandler)
            .WithPageSize(EntriesPerPage)
            .WithSwitcher(CollectionSwitcher, "Collection", _ => [.. collections.Select(c => new CardViewOption(c.Id.ToString(), c.DisplayName, Emote: SaphiIcons.Collection(c)))], chosen?.Id.ToString())
            .WithFetch(async request =>
            {
                var set = await LoadAsync(SelectedCollection(request.Selections));
                return new PageResult<PlayerTrackStandards>([.. set.Tracks.Skip((request.Page - 1) * request.PageSize).Take(request.PageSize)], set.Tracks.Count);
            })
            .WithEmbedRenderer(page =>
            {
                var trackCollection = SelectedCollection(page.Selections);
                var set = sets[trackCollection?.Id ?? 0];
                var categories = set.Meta?.Categories ?? [];

                var details = new List<string>();

                if (set.Mode != null)
                {
                    details.Add(Stat("Game Mode", SaphiFormat.Join(SaphiIcons.GameMode(set.Mode)?.ToString(), set.Mode.Name)));
                }

                details.Add(Stat("Collection", SaphiFormat.Join(SaphiIcons.Collection(trackCollection).ToString(), trackCollection?.DisplayName ?? TrackCollection.ToDisplayName("Saphi"))));
                details.Add(Stat("Tracks", $"{page.TotalItems:N0}"));

                var embed = new EmbedBuilder()
                    .WithColor(CardColor.Primary)
                    .WithTitle($"{playerData.Name}'s standards")
                    .WithUrl(Client.ToAbsoluteUrl($"/user/profile/{playerData.Id}"))
                    .WithThumbnailUrl(avatarUrl)
                    .WithDescription(string.Join("\n", details));

                if (page.Items.Count == 0)
                {
                    return embed.WithDescription(string.Join("\n", details) + "\n\n" + (set.Error ?? "There are no tracks with standards in this collection."));
                }

                foreach (var category in categories)
                {
                    embed.AddField($"{SaphiIcons.Category(category.Id)} {category.Name}".Trim(), BuildSummary(set.Tracks, category.Id, set.Tiers), inline: true);
                }

                embed.WithEmptyLine();

                foreach (var track in page.Items)
                {
                    var tiers = categories.Select(category => SaphiFormat.Join(
                        categories.Count > 1 ? MessageTextFormat.Bold(category.Name) : null,
                        FormatTier(BestTier(track, category.Id, set.Tiers))));

                    embed.AddField(track.TrackName, string.Join(SaphiFormat.Separator, tiers), inline: true);
                }

                return embed;
            })
            .WithOwner(Context.User.Id)
            .BuildAsync();

        await FollowupEmbedAsync(card.Embed!, card.Components);
    }

    private static NamedReference? BestTier(PlayerTrackStandards track, int categoryId, List<NamedReference> tiersHardestFirst)
    {
        var reached = track.GetTiers(categoryId);
        return tiersHardestFirst.FirstOrDefault(t => reached.TryGetValue(t.Id, out var standard) && standard.Achieved);
    }

    private static string FormatTier(NamedReference? tier) =>
        tier == null ? NoStandard : SaphiFormat.Standard(tier.Id, tier.Name);

    /// <summary>One line per tier with how many tracks reach it as their best, then the tracks without any.</summary>
    private static string BuildSummary(List<PlayerTrackStandards> tracks, int categoryId, List<NamedReference> tiers)
    {
        var best = tracks.Select(t => BestTier(t, categoryId, tiers)).ToList();

        var lines = tiers
            .Select(tier => $"{FormatTier(tier)} {MessageTextFormat.Bold(tier.Name)}: {best.Count(b => b?.Id == tier.Id)}")
            .Append($"{NoStandard} {MessageTextFormat.Bold("None")}: {best.Count(b => b == null)}");

        return EmbedLayout.Column(lines);
    }

    private static string Stat(string label, string value) => $"{MessageTextFormat.Bold(label)}: {value}";
}
