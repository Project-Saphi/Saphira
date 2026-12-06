using Discord;
using Discord.Interactions;
using Discord.WebSocket;
using Saphira.Core;
using Saphira.Discord.Core.Entity.Guild;
using Saphira.Discord.Core.Interaction.Precondition;
using Saphira.Discord.Interaction.SlashCommand.Metadata;
using Saphira.Discord.Messaging;
using Saphira.Discord.Messaging.EmoteMapper;
using Saphira.Discord.Pagination.Builder;
using Saphira.Discord.Pagination.Component;

namespace Saphira.Discord.Interaction.SlashCommand;

[RequireTextChannel]
[RequireCommandAllowedChannel]
public class LivestreamsCommand(PaginationComponentHandler paginationComponentHandler, Configuration configuration) : BaseCommand
{
    private const string Name = "livestreams";

    private int EntriesPerPage => configuration.Commands.For(Name).EntriesPerPage;

    public override SlashCommandMetadata GetMetadata()
    {
        return new SlashCommandMetadata(
            "/livestreams",
            "This command can only detect streams from users whose Discord status is set to `Streaming`"
        );
    }

    [CommandContextType(InteractionContextType.Guild)]
    [SlashCommand(Name, "List all CTR livestreams from server members")]
    public async Task HandleCommand()
    {
        await DeferAsync();

        var activities = GuildManager.FindCTRStreamActivities(Context.Guild.Users);
        var streams = activities
            .Where(a => a.Activity is StreamingGame)
            .Select(a => (a.User, Stream: (StreamingGame)a.Activity))
            .ToList();

        if (streams.Count == 0)
        {
            await FollowupInfoAsync("There is currently nobody streaming Crash Team Racing.");
            return;
        }

        var card = await new PaginatedCardBuilder<(IGuildUser User, StreamingGame Stream)>(paginationComponentHandler)
            .WithPageSize(EntriesPerPage)
            .WithItems(streams)
            .WithRenderer(page => Card.Create(new Color(0x9146FF))
                .WithHeader("🔴 Live now", $"{page.TotalItems} CTR {(page.TotalItems == 1 ? "stream" : "streams")}")
                .WithDivider()
                .WithLines(page.Items.Select(s =>
                {
                    var platform = StreamingPlatformEmoteMapper.MapStreamingPlatformToEmote(s.Stream.Name);
                    var title = string.IsNullOrWhiteSpace(s.Stream.Details) ? "" : $"\n{MessageTextFormat.Subtext(s.Stream.Details)}";
                    return $"{s.User.Mention} {platform} {MessageTextFormat.MaskedLink($"Watch on {s.Stream.Name}", s.Stream.Url)}{title}";
                })))
            .WithOwner(Context.User.Id)
            .BuildAsync();

        await FollowupCardAsync(card.Components);
    }
}
