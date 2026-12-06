using Discord;
using Discord.Interactions;
using Saphira.Core;
using Saphira.Discord.Core.Interaction.Autocompletion;
using Saphira.Discord.Core.Interaction.Precondition;
using Saphira.Discord.Interaction.Formatting;
using Saphira.Discord.Interaction.SlashCommand.Metadata;
using Saphira.Discord.Messaging;
using Saphira.Discord.Pagination.Builder;
using Saphira.Discord.Pagination.Component;
using Saphira.Saphi.Api;
using Saphira.Saphi.Core.Entity.Track;
using Saphira.Saphi.Interaction.Autocompletion.ValueProvider;
using System.Globalization;

namespace Saphira.Discord.Interaction.SlashCommand;

[RequireCooldownExpired]
[RequireTextChannel]
[RequireCommandAllowedChannel]
public class TracksCommand(ISaphiApiClient client, SaphiCatalog catalog, PaginationComponentHandler paginationComponentHandler, Configuration configuration) : SaphiCommand(client, catalog)
{
    private const string Name = "tracks";

    private int EntriesPerPage => configuration.Commands.For(Name).EntriesPerPage;

    public override SlashCommandMetadata GetMetadata()
    {
        return new SlashCommandMetadata(
            "/tracks collection:Community",
            $"{EntriesPerPage} tracks per page. Use /track for the details of one track"
        );
    }

    [SlashCommand(Name, "List the tracks of a collection")]
    public async Task HandleCommand(
        [Summary(description: "Track collection (default: Saphi Tracks)")]
        [Autocomplete(typeof(GenericAutocompleteHandler<CollectionValueProvider>))] int? collection = null,
        [Summary(description: "Only tracks of this kind, e.g. battle arenas")]
        [Autocomplete(typeof(GenericAutocompleteHandler<TrackTypeValueProvider>))] int? type = null
        )
    {
        await DeferAsync();

        var collectionData = await Catalog.GetCollectionAsync(collection);

        if (collectionData == null)
        {
            await FollowupErrorAsync($"There is no track collection with ID {collection}.");
            return;
        }

        var result = await Client.GetTracksAsync();

        if (!result.Success || result.Response == null)
        {
            await FollowupApiErrorAsync("the track list", result.ErrorMessage);
            return;
        }

        var tracks = result.Response.Data
            .Where(t => t.IsActive && t.CollectionId == collectionData.Id && (!type.HasValue || t.TypeId == type.Value))
            .OrderBy(t => t.Id)
            .ToList();

        if (tracks.Count == 0)
        {
            await FollowupWarningAsync($"There are no {Bold(collectionData.DisplayName)} of this kind yet.");
            return;
        }

        var trackTypes = (await Catalog.GetTrackTypesAsync()).ToDictionary(t => t.Id, t => t.Name);
        var typeName = type.HasValue ? trackTypes.GetValueOrDefault(type.Value) : null;

        var card = await new PaginatedCardBuilder<Track>(paginationComponentHandler)
            .WithPageSize(EntriesPerPage)
            .WithItems(tracks)
            .WithEmbedRenderer(page =>
            {
                var embed = new EmbedBuilder()
                    .WithColor(CardColor.Primary)
                    .WithTitle($"{SaphiIcons.Collection(collectionData)} {collectionData.DisplayName}")
                    .WithDescription(SaphiFormat.Dotted(typeName, $"{page.TotalItems} tracks"))
                    .WithFooter("Use /track for the details of a track");

                foreach (var track in page.Items)
                {
                    embed.AddField(track.Name, DescribeTrack(track, type.HasValue ? null : trackTypes.GetValueOrDefault(track.TypeId)), inline: true);
                }

                return embed;
            })
            .WithOwner(Context.User.Id)
            .BuildAsync();

        await FollowupEmbedAsync(card.Embed!, card.Components);
    }

    private static string DescribeTrack(Track track, string? typeName)
    {
        var rating = track.AverageRating.HasValue
            ? $"⭐ {track.AverageRating.Value.ToString("0.0", CultureInfo.InvariantCulture)}"
            : "⭐ –";

        var lines = new List<string>
        {
            track.Author != null ? $"by {MessageTextFormat.Bold(SaphiFormat.Escape(track.Author))}" : MessageTextFormat.Italic("unknown author"),
            SaphiFormat.Dotted(rating, $"{track.SubmissionCount:N0} submissions"),
            MessageTextFormat.Subtext(SaphiFormat.Dotted($"Track #{track.Id}", typeName))
        };

        return string.Join("\n", lines);
    }
}
