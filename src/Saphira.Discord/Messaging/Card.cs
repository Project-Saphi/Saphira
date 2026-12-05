using Discord;

namespace Saphira.Discord.Messaging;

public static class CardColor
{
    public static readonly Color Primary = new(0x6B94DF);
    public static readonly Color Info = new(3901635);
    public static readonly Color Success = new(7844437);
    public static readonly Color Warning = new(16763981);
    public static readonly Color Error = new(12458289);
    public static readonly Color Record = new(14530399);
    public static readonly Color Submission = new(5526696);
}

/// <summary>
/// Helpers for composing Components V2 cards: a container with a coloured accent bar holding a header,
/// text blocks, separators and interactive rows. All text in one message shares a budget of 4000 characters.
/// </summary>
public static class Card
{
    /// <summary>
    /// The share of the 4000 character message budget a single list may use, leaving room for the header.
    /// Page sizes are chosen so real pages stay below it; it only cuts a list short as a last resort.
    /// </summary>
    public const int DefaultListBudget = 3700;

    public static ContainerBuilder Create(Color? accentColor = null) =>
        new ContainerBuilder().WithAccentColor(accentColor ?? CardColor.Primary);

    /// <summary>
    /// Adds a heading with an optional subtitle line. With a thumbnail the two sit in a section beside the image.
    /// </summary>
    public static ContainerBuilder WithHeader(this ContainerBuilder container, string title, string? subtitle = null, string? thumbnailUrl = null) =>
        container.WithHeaderLines(title, string.IsNullOrWhiteSpace(subtitle) ? [] : [MessageTextFormat.Subtext(subtitle)], thumbnailUrl);

    /// <summary>
    /// Adds a heading followed by lines formatted by the caller, for headers that need more hierarchy than a single subtitle.
    /// </summary>
    public static ContainerBuilder WithHeaderLines(this ContainerBuilder container, string title, IEnumerable<string> lines, string? thumbnailUrl = null)
    {
        var text = string.Join("\n", lines.Where(l => !string.IsNullOrWhiteSpace(l)).Prepend(MessageTextFormat.Heading2(title)));

        if (string.IsNullOrWhiteSpace(thumbnailUrl))
        {
            return container.WithTextDisplay(text);
        }

        var section = new SectionBuilder()
            .AddComponent(new TextDisplayBuilder(text))
            .WithAccessory(new ThumbnailBuilder(new UnfurledMediaItemProperties(thumbnailUrl)));

        return container.WithSection(section);
    }

    public static ContainerBuilder WithText(this ContainerBuilder container, string text) =>
        container.WithTextDisplay(text);

    /// <summary>
    /// Adds lines as one text block. Lines that would exceed <paramref name="budget"/> characters are dropped and summarised,
    /// so a long list can never push the message over Discord's limit.
    /// </summary>
    public static ContainerBuilder WithLines(this ContainerBuilder container, IEnumerable<string> lines, int budget = DefaultListBudget)
    {
        var kept = new List<string>();
        var all = lines.ToList();
        var length = 0;

        foreach (var line in all)
        {
            if (length + line.Length + 1 > budget)
            {
                break;
            }

            kept.Add(line);
            length += line.Length + 1;
        }

        if (kept.Count < all.Count)
        {
            kept.Add(MessageTextFormat.Subtext($"…and {all.Count - kept.Count} more"));
        }

        return kept.Count == 0 ? container : container.WithTextDisplay(string.Join("\n", kept));
    }

    public static ContainerBuilder WithSubtext(this ContainerBuilder container, string text) =>
        container.WithTextDisplay(MessageTextFormat.Subtext(text));

    public static ContainerBuilder WithDivider(this ContainerBuilder container, bool large = false) =>
        container.WithSeparator(large ? SeparatorSpacingSize.Large : SeparatorSpacingSize.Small, true);

    public static ContainerBuilder WithSpacing(this ContainerBuilder container) =>
        container.WithSeparator(SeparatorSpacingSize.Small, false);

    public static MessageComponent ToMessage(this ContainerBuilder container) =>
        new ComponentBuilderV2().WithContainer(container).Build();

    public static MessageComponent ToMessage(this IEnumerable<ContainerBuilder> containers) =>
        new ComponentBuilderV2().WithComponents(containers).Build();
}
