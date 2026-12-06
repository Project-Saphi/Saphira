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
using Saphira.Saphi.Core.Entity.Event;
using Saphira.Saphi.Interaction.Autocompletion.ValueProvider;

namespace Saphira.Discord.Interaction.SlashCommand;

[RequireCooldownExpired]
[RequireTextChannel]
[RequireCommandAllowedChannel]
public class EventsCommand(ISaphiApiClient client, SaphiCatalog catalog, PaginationComponentHandler paginationComponentHandler, Configuration configuration) : SaphiCommand(client, catalog)
{
    private const string Name = "events";

    private int EntriesPerPage => configuration.Commands.For(Name).EntriesPerPage;

    private const int MaxDescriptionLength = 160;

    public override SlashCommandMetadata GetMetadata()
    {
        return new SlashCommandMetadata(
            "/events track:Drive Thru Danger",
            "Shortcut and tech discoveries, track updates and other milestones, newest first"
        );
    }

    [SlashCommand(Name, "Browse the timeline of discoveries and track changes")]
    public async Task HandleCommand(
        [Summary(description: "Only events of this track")]
        [Autocomplete(typeof(GenericAutocompleteHandler<TrackValueProvider>))] int? track = null,
        [Summary(description: "Only events whose name contains this")]
        [MaxLength(100)] string? search = null
        )
    {
        await DeferAsync();

        string? fetchError = null;
        var trackName = track.HasValue ? (await GetTrackAsync(track.Value))?.Name : null;

        if (track.HasValue && trackName == null)
        {
            return;
        }

        var card = await new PaginatedCardBuilder<TimelineEvent>(paginationComponentHandler)
            .WithPageSize(EntriesPerPage)
            .WithFetch(async request =>
            {
                var result = await Client.GetEventsAsync(track, search, request.Page, request.PageSize);
                fetchError = result.Success ? null : result.ErrorMessage;

                return new PageResult<TimelineEvent>(result.Response?.Data ?? [], result.Response?.Meta.Total ?? 0);
            })
            .WithRenderer(page =>
            {
                var subtitle = SaphiFormat.Dotted(trackName, search != null ? $"matching “{search}”" : null, $"{page.TotalItems} events");

                return Card.Create(CardColor.Primary)
                    .WithHeader("Timeline", subtitle)
                    .WithDivider()
                    .WithLines(page.Items.Select(FormatEvent));
            })
            .WithOwner(Context.User.Id)
            .BuildAsync();

        if (fetchError != null)
        {
            paginationComponentHandler.UnregisterPagination(card.Id);
            await FollowupApiErrorAsync("the timeline", fetchError);
            return;
        }

        if (card.TotalItems == 0)
        {
            paginationComponentHandler.UnregisterPagination(card.Id);
            await FollowupInfoAsync("No events match these filters.");
            return;
        }

        await FollowupCardAsync(card.Components);
    }

    private static string FormatEvent(TimelineEvent timelineEvent)
    {
        var headline = SaphiFormat.Dotted(
            SaphiFormat.Join(SaphiFormat.Date(timelineEvent.EventDate), MessageTextFormat.Bold(timelineEvent.Name)),
            timelineEvent.EventTypeName,
            timelineEvent.TrackName ?? "Site-wide",
            timelineEvent.CategoryName);

        if (string.IsNullOrWhiteSpace(timelineEvent.Description))
        {
            return headline;
        }

        var description = timelineEvent.Description.ReplaceLineEndings(" ");

        if (description.Length > MaxDescriptionLength)
        {
            description = description[..(MaxDescriptionLength - 1)] + "…";
        }

        return $"{headline}\n{MessageTextFormat.Subtext(description)}";
    }
}
