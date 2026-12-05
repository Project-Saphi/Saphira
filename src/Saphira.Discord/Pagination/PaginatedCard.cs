using Discord;

namespace Saphira.Discord.Pagination;

/// <summary>What a fetch callback is asked for: a page, its size and the option chosen on every switcher.</summary>
public record PageRequest(int Page, int PageSize, IReadOnlyDictionary<string, string?> Selections)
{
    /// <summary>The option chosen on the main switcher (see <c>WithViews</c>), or null when the card has none.</summary>
    public string? View => Get(CardSwitcher.ViewKey);

    public string? Get(string switcherKey) => Selections.GetValueOrDefault(switcherKey);
}

/// <summary>One page of items plus the total across all pages, which decides how many pages there are.</summary>
public record PageResult<T>(IReadOnlyList<T> Items, int TotalItems);

/// <summary>Everything a renderer needs to draw one page.</summary>
public record PageView<T>(IReadOnlyList<T> Items, int Page, int PageCount, int TotalItems, int PageSize, IReadOnlyDictionary<string, string?> Selections)
{
    /// <summary>Zero-based position of the first item on this page within the whole list.</summary>
    public int Offset => (Page - 1) * PageSize;

    /// <summary>The option chosen on the main switcher (see <c>WithViews</c>), or null when the card has none.</summary>
    public string? View => Get(CardSwitcher.ViewKey);

    public string? Get(string switcherKey) => Selections.GetValueOrDefault(switcherKey);
}

/// <summary>An option of a switcher, e.g. a category or a ranking type.</summary>
public record CardViewOption(string Value, string Label, string? Description = null, IEmote? Emote = null);

/// <summary>
/// A control that switches what a card shows. Its options may depend on what the other switchers are set to,
/// e.g. the categories a game mode is timed in. Every switcher renders as a dropdown, so they all work alike.
/// </summary>
public record CardSwitcher(string Key, string Placeholder, Func<IReadOnlyDictionary<string, string?>, IReadOnlyList<CardViewOption>> Options, string? InitialValue)
{
    public const string ViewKey = "view";
}

/// <summary>
/// The first page. A card is sent as <see cref="Components"/> with <see cref="MessageFlags.ComponentsV2"/>;
/// an embed page (see <c>WithEmbedRenderer</c>) as <see cref="Embed"/> with <see cref="Components"/> holding its controls.
/// A card that ends up not being sent should be unregistered by its <see cref="Id"/>, so its controls don't linger.
/// </summary>
public record PaginatedCard(Guid Id, MessageComponent Components, int TotalItems, Embed? Embed = null);
