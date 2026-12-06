using Discord;
using Discord.WebSocket;
using Saphira.Core.Logging;
using System.Collections.Concurrent;

namespace Saphira.Discord.Pagination.Component;

public class PaginationComponentHandler(IMessageLogger logger, TimeProvider time)
{
    public const string PreviousPrefix = "pagination:prev:";
    public const string NextPrefix = "pagination:next:";
    public const string PagePrefix = "pagination:page:";
    public const string ViewPrefix = "pagination:view:";

    /// <summary>The page a card opens on and returns to after a switch: the first, unless the card starts on its last.</summary>
    public const int StartPage = 0;

    private readonly ConcurrentDictionary<Guid, PaginationState> _paginationStates = [];
    private readonly ConcurrentDictionary<Guid, CancellationTokenSource> _cleanupTokens = [];
    /// <summary>How long a card's controls keep working after it was sent.</summary>
    public static readonly TimeSpan Timeout = TimeSpan.FromMinutes(10);

    public void RegisterPagination(Guid paginationId, PaginationState state)
    {
        if (!_paginationStates.TryAdd(paginationId, state))
        {
            throw new ArgumentException($"Pagination {paginationId} is already registered.");
        }

        var cts = new CancellationTokenSource();
        _cleanupTokens[paginationId] = cts;

        _ = Task.Delay(Timeout, time, cts.Token).ContinueWith(t =>
        {
            if (!t.IsCanceled)
            {
                UnregisterPagination(paginationId);
            }
        }, TaskScheduler.Default);
    }

    public void UnregisterPagination(Guid paginationId)
    {
        _paginationStates.TryRemove(paginationId, out _);

        if (_cleanupTokens.TryRemove(paginationId, out var cts))
        {
            cts.Cancel();
            cts.Dispose();
        }
    }

    /// <summary>Whether the card's controls still work, i.e. it was registered and has not expired.</summary>
    public bool IsRegistered(Guid paginationId) => _paginationStates.ContainsKey(paginationId);

    public Task HandlePreviousPage(Guid paginationId, SocketMessageComponent component) =>
        HandleAsync(paginationId, component, state => (state.Pagination.GetPreviousPage(), state.Selections));

    public Task HandleNextPage(Guid paginationId, SocketMessageComponent component) =>
        HandleAsync(paginationId, component, state => (state.Pagination.GetNextPage(), state.Selections));

    /// <summary>Switching starts over at the start page.</summary>
    public Task HandleSwitch(Guid paginationId, SocketMessageComponent component, string switcherKey, string value) =>
        HandleAsync(paginationId, component, state =>
        {
            var selections = new Dictionary<string, string?>(state.Selections) { [switcherKey] = value };
            return (StartPage, selections);
        });

    private async Task HandleAsync(Guid paginationId, SocketMessageComponent component, Func<PaginationState, (int Page, IReadOnlyDictionary<string, string?> Selections)> target)
    {
        if (!_paginationStates.TryGetValue(paginationId, out var state))
        {
            await component.RespondAsync("These controls have expired. Run the command again to browse.", ephemeral: true);
            return;
        }

        if (state.Filter != null)
        {
            var result = await state.Filter(component);

            if (!result.Success)
            {
                await component.RespondAsync(result.CustomErrorMessage ?? "You cannot use these controls.", ephemeral: true);
                return;
            }
        }

        await component.DeferAsync();

        var (page, selections) = target(state);

        try
        {
            var (pagination, newSelections) = await state.RenderCallback(component, page, selections);
            _paginationStates.TryUpdate(paginationId, state with { Pagination = pagination, Selections = newSelections }, state);
        }
        catch (Exception ex)
        {
            logger.Log(LogSeverity.Error, "Saphira", $"Failed to render page {page} of pagination {paginationId}", ex);
            await component.FollowupAsync("That page could not be loaded. Please try again in a moment.", ephemeral: true);
        }
    }
}
