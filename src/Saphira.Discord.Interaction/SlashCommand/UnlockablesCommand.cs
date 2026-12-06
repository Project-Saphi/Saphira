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
using Saphira.Saphi.Core.Entity.User;
using Saphira.Saphi.Interaction.Autocompletion.ValueProvider;

namespace Saphira.Discord.Interaction.SlashCommand;

[RequireCooldownExpired]
[RequireTextChannel]
[RequireCommandAllowedChannel]
public class UnlockablesCommand(ISaphiApiClient client, SaphiCatalog catalog, PaginationComponentHandler paginationComponentHandler, Configuration configuration) : SaphiCommand(client, catalog)
{
    private const string Name = "unlockables";

    private int EntriesPerPage => configuration.Commands.For(Name).EntriesPerPage;

    private const string UnlockedView = "unlocked";
    private const string LockedView = "locked";

    public override SlashCommandMetadata GetMetadata()
    {
        return new SlashCommandMetadata(
            "/unlockables Niikasd",
            "Shows your own unlockables when no player is given. Switch to the locked ones with the buttons"
        );
    }

    [SlashCommand(Name, "Show the characters, paintjobs and other rewards a player has unlocked")]
    public async Task HandleCommand(
        [Summary(description: "The player (default: you)")]
        [Autocomplete(typeof(GenericAutocompleteHandler<PlayerValueProvider>))] int? player = null
        )
    {
        await DeferAsync();

        var playerData = await ResolvePlayerAsync(player);

        if (playerData == null)
        {
            return;
        }

        var avatarUrl = await Avatar.GetUrlAsync(playerData.Id);

        var result = await Client.GetPlayerUnlockablesAsync(playerData.Id, showLocked: true);

        if (!result.Success || result.Response == null)
        {
            await FollowupApiErrorAsync("the unlockables", result.ErrorMessage);
            return;
        }

        var unlockables = result.Response.Data;
        var unlocked = unlockables.Where(u => u.Unlocked).OrderByDescending(u => u.UnlockedAt).ToList();
        var locked = unlockables.Where(u => !u.Unlocked).OrderBy(u => u.TypeLabel).ThenBy(u => u.Name).ToList();
        var progress = unlockables.Where(u => u.Progress).ToList();

        var summary = SaphiFormat.Dotted(
            $"{unlocked.Count} / {unlockables.Count} unlocked",
            progress.Count > 0 ? $"profile progress {progress.Count(u => u.Unlocked)} / {progress.Count}" : null);

        var card = await new PaginatedCardBuilder<PlayerUnlockable>(paginationComponentHandler)
            .WithPageSize(EntriesPerPage)
            .WithViews("Show", [
                new CardViewOption(UnlockedView, $"Unlocked ({unlocked.Count})", Emote: SaphiIcons.Unlocked),
                new CardViewOption(LockedView, $"Locked ({locked.Count})", Emote: SaphiIcons.Locked)
            ])
            .WithItems(view => view == LockedView ? locked : unlocked)
            .WithRenderer(page =>
            {
                var container = Card.Create(CardColor.Success)
                    .WithHeader($"{SaphiFormat.Escape(playerData.Name)}'s unlockables", summary, avatarUrl)
                    .WithDivider();

                if (page.Items.Count == 0)
                {
                    return container.WithText(page.View == LockedView ? "Everything is unlocked. 🎉" : "Nothing unlocked yet.");
                }

                return container.WithLines(page.Items.Select(FormatUnlockable));
            })
            .WithOwner(Context.User.Id)
            .BuildAsync();

        await FollowupCardAsync(card.Components);
    }

    private static string FormatUnlockable(PlayerUnlockable unlockable)
    {
        if (unlockable.Unlocked)
        {
            return SaphiFormat.Dotted($"✅ {MessageTextFormat.Bold(unlockable.Name)}", unlockable.TypeLabel, SaphiFormat.Relative(unlockable.UnlockedAt));
        }

        var condition = unlockable.Hidden || string.IsNullOrWhiteSpace(unlockable.Description)
            ? "The unlock condition is a secret"
            : unlockable.Description;

        return $"{SaphiFormat.Dotted($"🔒 {MessageTextFormat.Bold(unlockable.Name)}", unlockable.TypeLabel)}\n{MessageTextFormat.Subtext(condition)}";
    }
}
