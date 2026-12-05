using Discord.Interactions;
using Discord.WebSocket;
using Saphira.Discord.Pagination.Component;

namespace Saphira.Discord.Pagination;

public class PaginationInteraction(PaginationComponentHandler paginationComponentHandler) : InteractionModuleBase<SocketInteractionContext>
{
    [ComponentInteraction($"{PaginationComponentHandler.PreviousPrefix}*")]
    public async Task HandlePreviousPage(string paginationId)
    {
        if (!Guid.TryParse(paginationId, out var guid))
        {
            await RespondAsync("Invalid pagination ID.", ephemeral: true);
            return;
        }

        await paginationComponentHandler.HandlePreviousPage(guid, (SocketMessageComponent) Context.Interaction);
    }

    [ComponentInteraction($"{PaginationComponentHandler.NextPrefix}*")]
    public async Task HandleNextPage(string paginationId)
    {
        if (!Guid.TryParse(paginationId, out var guid))
        {
            await RespondAsync("Invalid pagination ID.", ephemeral: true);
            return;
        }

        await paginationComponentHandler.HandleNextPage(guid, (SocketMessageComponent) Context.Interaction);
    }

    /// <summary>A switcher: the dropdown carries the switcher, the option chosen comes as its value.</summary>
    [ComponentInteraction($"{PaginationComponentHandler.ViewPrefix}*:*")]
    public async Task HandleSelect(string paginationId, string switcherKey, string[] selectedValues)
    {
        if (!Guid.TryParse(paginationId, out var guid) || selectedValues.Length == 0)
        {
            await RespondAsync("Invalid pagination ID.", ephemeral: true);
            return;
        }

        await paginationComponentHandler.HandleSwitch(guid, (SocketMessageComponent) Context.Interaction, switcherKey, selectedValues[0]);
    }
}
