using Discord;

namespace Saphira.Discord.Pagination;

/// <summary>
/// The live state of a paginated card. <see cref="RenderCallback"/> renders the requested page and switcher selections onto the
/// message and returns the resulting pagination and selections, since switching can change how many items there are and
/// which options remain valid.
/// </summary>
public record PaginationState(
    Pagination Pagination,
    IReadOnlyDictionary<string, string?> Selections,
    Func<IComponentInteraction, int, IReadOnlyDictionary<string, string?>, Task<(Pagination Pagination, IReadOnlyDictionary<string, string?> Selections)>> RenderCallback,
    Func<IComponentInteraction, Task<PaginationFilterResult>>? Filter = null
);
