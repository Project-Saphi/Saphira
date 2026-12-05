using Discord;
using Discord.WebSocket;
using Saphira.Discord.Messaging;
using Saphira.Discord.Pagination.Component;

namespace Saphira.Discord.Pagination.Builder;

/// <summary>
/// Builds a Components V2 card that pages through items. The renderer draws the card for one page; the builder
/// appends the switchers (each a dropdown) and the page buttons.
/// Items either come from memory (<see cref="WithItems(IReadOnlyList{T})"/>) or are fetched page by page (<see cref="WithFetch"/>).
/// </summary>
public class PaginatedCardBuilder<T>(PaginationComponentHandler paginationComponentHandler)
{
    private int _pageSize = 10;
    private bool _startOnLastPage;
    private Func<PageRequest, Task<PageResult<T>>>? _fetch;
    private Func<PageView<T>, ContainerBuilder>? _render;
    private Func<PageView<T>, EmbedBuilder>? _renderEmbed;
    private readonly List<CardSwitcher> _switchers = [];
    private Func<SocketMessageComponent, Task<PaginationFilterResult>>? _filter;

    public PaginatedCardBuilder<T> WithPageSize(int pageSize)
    {
        _pageSize = pageSize;
        return this;
    }

    /// <summary>
    /// Opens on the last page instead of the first, and goes back there after a switch, e.g. for a history whose
    /// newest entries come last.
    /// </summary>
    public PaginatedCardBuilder<T> StartOnLastPage()
    {
        _startOnLastPage = true;
        return this;
    }

    public PaginatedCardBuilder<T> WithItems(IReadOnlyList<T> items) =>
        WithItems(_ => items);

    /// <summary>In-memory items that depend on the main switcher, e.g. filtered by category.</summary>
    public PaginatedCardBuilder<T> WithItems(Func<string?, IReadOnlyList<T>> itemsForView)
    {
        _fetch = request =>
        {
            var items = itemsForView(request.View);
            var page = items.Skip((request.Page - 1) * request.PageSize).Take(request.PageSize).ToList();
            return Task.FromResult(new PageResult<T>(page, items.Count));
        };

        return this;
    }

    public PaginatedCardBuilder<T> WithFetch(Func<PageRequest, Task<PageResult<T>>> fetch)
    {
        _fetch = fetch;
        return this;
    }

    public PaginatedCardBuilder<T> WithRenderer(Func<PageView<T>, ContainerBuilder> render)
    {
        _render = render;
        _renderEmbed = null;
        return this;
    }

    /// <summary>
    /// Draws each page as a classic embed instead of a card, for layouts only embeds have, such as inline fields
    /// side by side. The switchers and page buttons go below the embed.
    /// </summary>
    public PaginatedCardBuilder<T> WithEmbedRenderer(Func<PageView<T>, EmbedBuilder> render)
    {
        _renderEmbed = render;
        _render = null;
        return this;
    }

    /// <summary>The main switcher, read back through <see cref="PageRequest.View"/> and <see cref="PageView{T}.View"/>.</summary>
    public PaginatedCardBuilder<T> WithViews(string placeholder, IEnumerable<CardViewOption> views, string? initialView = null)
    {
        var options = views.ToList();
        return WithSwitcher(CardSwitcher.ViewKey, placeholder, _ => options, initialView);
    }

    /// <summary>
    /// A further switcher. Its options may depend on the other selections; when a change elsewhere makes the selected
    /// option disappear, the first remaining one is selected. Switchers are shown in the order they are added.
    /// </summary>
    public PaginatedCardBuilder<T> WithSwitcher(string key, string placeholder, Func<IReadOnlyDictionary<string, string?>, IReadOnlyList<CardViewOption>> options, string? initialValue = null)
    {
        _switchers.RemoveAll(s => s.Key == key);
        _switchers.Add(new CardSwitcher(key, placeholder, options, initialValue));
        return this;
    }

    public PaginatedCardBuilder<T> WithFilter(Func<SocketMessageComponent, Task<PaginationFilterResult>> filter)
    {
        _filter = filter;
        return this;
    }

    /// <summary>Only the given user may use the controls.</summary>
    public PaginatedCardBuilder<T> WithOwner(ulong userId) =>
        WithFilter(component => Task.FromResult(new PaginationFilterResult(
            component.User.Id == userId,
            "Only the person who ran this command can use these controls. Run the command yourself to browse.")));

    public async Task<PaginatedCard> BuildAsync()
    {
        if (_fetch == null || (_render == null && _renderEmbed == null))
        {
            throw new InvalidOperationException("Items or a fetch callback and a renderer must be set before building.");
        }

        var id = Guid.NewGuid();
        var initialSelections = _switchers.ToDictionary(s => s.Key, s => s.InitialValue);
        var (components, embed, pagination, selections) = await RenderAsync(id, PaginationComponentHandler.StartPage, initialSelections);

        var state = new PaginationState(pagination, selections, async (component, page, requested) =>
        {
            var (newComponents, newEmbed, newPagination, newSelections) = await RenderAsync(id, page, requested);

            await component.ModifyOriginalResponseAsync(message =>
            {
                message.Components = newComponents;

                if (newEmbed != null)
                {
                    message.Embed = newEmbed;
                }
                else
                {
                    message.Flags = MessageFlags.ComponentsV2;
                }
            });

            return (newPagination, newSelections);
        }, _filter);

        paginationComponentHandler.RegisterPagination(id, state);

        return new PaginatedCard(id, components, pagination.ItemCount, embed);
    }

    private async Task<(MessageComponent Components, Embed? Embed, Pagination Pagination, IReadOnlyDictionary<string, string?> Selections)> RenderAsync(
        Guid id,
        int page,
        IReadOnlyDictionary<string, string?> requested)
    {
        var selections = Normalize(requested);
        var startOver = page == PaginationComponentHandler.StartPage;

        if (startOver)
        {
            page = 1;
        }

        var result = await _fetch!(new PageRequest(page, _pageSize, selections));
        var pageCount = Math.Max(1, (int)Math.Ceiling((double)result.TotalItems / _pageSize));

        if (startOver && _startOnLastPage && pageCount > 1)
        {
            page = pageCount;
            result = await _fetch(new PageRequest(page, _pageSize, selections));
        }

        if (page > pageCount)
        {
            page = pageCount;
            result = await _fetch(new PageRequest(page, _pageSize, selections));
        }

        pageCount = Math.Max(1, (int)Math.Ceiling((double)result.TotalItems / _pageSize));
        page = Math.Min(page, pageCount);

        var pagination = new Pagination(id, page, _pageSize, result.TotalItems);
        var view = new PageView<T>(result.Items, page, pageCount, result.TotalItems, _pageSize, selections);
        var controls = BuildControls(pagination, pageCount, selections);

        if (_renderEmbed != null)
        {
            return (new ComponentBuilder().WithRows(controls).Build(), _renderEmbed(view).Build(), pagination, selections);
        }

        var container = _render!(view);

        if (controls.Count > 0)
        {
            container.WithDivider();
            controls.ForEach(row => container.WithActionRow(row));
        }

        return (container.ToMessage(), null, pagination, selections);
    }

    /// <summary>Resolves every switcher in order, so each one sees the selections before it, and keeps only valid options.</summary>
    private Dictionary<string, string?> Normalize(IReadOnlyDictionary<string, string?> requested)
    {
        var selections = new Dictionary<string, string?>();

        foreach (var switcher in _switchers)
        {
            var options = switcher.Options(selections);
            var value = requested.GetValueOrDefault(switcher.Key);
            selections[switcher.Key] = options.Any(o => o.Value == value) ? value : options.FirstOrDefault()?.Value;
        }

        return selections;
    }

    /// <summary>The switcher rows in the order the switchers were added, then the page buttons when there is more than one page.</summary>
    private List<ActionRowBuilder> BuildControls(Pagination pagination, int pageCount, IReadOnlyDictionary<string, string?> selections)
    {
        var rows = _switchers
            .Select(s => BuildSwitcherRow(s, s.Options(selections), selections.GetValueOrDefault(s.Key), pagination.ID))
            .OfType<ActionRowBuilder>()
            .ToList();

        if (pageCount > 1)
        {
            rows.Add(new ActionRowBuilder()
                .WithButton(new ButtonBuilder()
                    .WithCustomId($"{PaginationComponentHandler.PreviousPrefix}{pagination.ID}")
                    .WithEmote(new Emoji("◀️"))
                    .WithStyle(ButtonStyle.Secondary)
                    .WithDisabled(pagination.IsFirstPage()))
                .WithButton(new ButtonBuilder()
                    .WithCustomId($"{PaginationComponentHandler.PagePrefix}{pagination.ID}")
                    .WithLabel($"{pagination.CurrentPage} / {pageCount}")
                    .WithStyle(ButtonStyle.Secondary)
                    .WithDisabled(true))
                .WithButton(new ButtonBuilder()
                    .WithCustomId($"{PaginationComponentHandler.NextPrefix}{pagination.ID}")
                    .WithEmote(new Emoji("▶️"))
                    .WithStyle(ButtonStyle.Secondary)
                    .WithDisabled(pagination.IsLastPage())));
        }

        return rows;
    }

    /// <summary>A dropdown with the active option preselected; nothing to switch with fewer than two options.</summary>
    private static ActionRowBuilder? BuildSwitcherRow(CardSwitcher switcher, IReadOnlyList<CardViewOption> options, string? selected, Guid paginationId)
    {
        if (options.Count < 2)
        {
            return null;
        }

        var row = new ActionRowBuilder();

        var menu = new SelectMenuBuilder()
            .WithCustomId($"{PaginationComponentHandler.ViewPrefix}{paginationId}:{switcher.Key}")
            .WithPlaceholder(switcher.Placeholder)
            .WithMinValues(1)
            .WithMaxValues(1);

        foreach (var option in options)
        {
            menu.AddOption(option.Label, option.Value, option.Description, option.Emote, isDefault: option.Value == selected);
        }

        return row.WithSelectMenu(menu);
    }
}
