using Discord;

namespace Saphira.Discord.Messaging;

/// <summary>
/// Layout helpers for classic embeds. Discord wants a name and a value on every field, so a zero-width space
/// stands in where nothing should show, which lets empty fields act as spacing.
/// </summary>
public static class EmbedLayout
{
    /// <summary>A zero-width space: takes up a field name or value but renders as nothing.</summary>
    public const string Invisible = "​";

    public const string LineBreak = "\n";

    /// <summary>A full-width field showing nothing, which reads as an empty line and ends the current row of inline fields.</summary>
    public static EmbedBuilder WithEmptyLine(this EmbedBuilder embed) =>
        embed.AddField(Invisible, Invisible);

    /// <summary>An inline field showing nothing, which keeps a gap between the columns beside it.</summary>
    public static EmbedBuilder WithEmptyColumn(this EmbedBuilder embed) =>
        embed.AddField(Invisible, Invisible, inline: true);

    /// <summary>
    /// Lines split over two columns. Only the left column carries the heading; the right one gets an invisible
    /// heading so the two line up. With <paramref name="spacer"/> an invisible column sits between them, which
    /// takes a row of three inline fields: only embeds without a thumbnail fit that.
    /// </summary>
    public static EmbedBuilder WithTwoColumns(this EmbedBuilder embed, string heading, IReadOnlyList<string> lines, bool spacer = false)
    {
        var half = (lines.Count + 1) / 2;
        var left = Column(lines.Take(half));
        var right = Column(lines.Skip(half));

        embed.AddField(heading, left, inline: true);

        if (spacer)
        {
            embed.WithEmptyColumn();
        }

        return embed.AddField(Invisible, right, inline: true);
    }

    /// <summary>Lines as one field value, keeping whole lines within Discord's limit of 1024 characters.</summary>
    public static string Column(IEnumerable<string> lines)
    {
        const string more = "…";
        var kept = new List<string>();
        var length = 0;

        foreach (var line in lines)
        {
            if (length + line.Length + LineBreak.Length > EmbedFieldBuilder.MaxFieldValueLength - more.Length - LineBreak.Length)
            {
                kept.Add(more);
                break;
            }

            kept.Add(line);
            length += line.Length + LineBreak.Length;
        }

        return kept.Count > 0 ? string.Join(LineBreak, kept) : Invisible;
    }
}
