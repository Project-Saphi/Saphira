using Discord;
using Saphira.Discord.Interaction.Formatting;
using Saphira.Discord.Messaging;
using Saphira.Saphi.Api;
using Saphira.Saphi.Core.Entity.Wiki;
using System.Text;

namespace Saphira.Discord.Interaction.Wiki;

/// <summary>Builds the answer to a question about the wiki: the best matching section, and links to others that match about as well.</summary>
public class WikiAnswerBuilder(ISaphiApiClient client)
{
    /// <summary>The relevance another section needs to be linked, compared to the best one.</summary>
    private const double MinRelatedScore = 0.8;

    /// <summary>What the website puts between the cells of a table row.</summary>
    private const string CellSeparator = " | ";

    private const string PathSeparator = " › ";

    /// <summary>The question is shown above the answer, so everyone in the channel can follow.</summary>
    public Embed Build(string question, IReadOnlyList<WikiSearchResult> results)
    {
        if (results.Count == 0)
        {
            var wiki = MessageTextFormat.Link("wiki", client.ToAbsoluteUrl("/wiki"));
            return new InfoAlertEmbedBuilder($"I couldn't find anything about that in the {wiki}. Try asking with different words.")
                .WithAuthor($"💬 {question}")
                .Build();
        }

        var best = results[0];
        var embed = new EmbedBuilder()
            .WithColor(CardColor.Primary)
            .WithAuthor($"💬 {question}")
            .WithTitle($"📖 {SaphiFormat.Escape(best.SectionTitle ?? best.PageTitle)}")
            .WithUrl(client.ToAbsoluteUrl(best.Url))
            .WithDescription(Describe(best));

        var related = results
            .Skip(1)
            .Where(r => r.Score >= MinRelatedScore)
            .Select(r => $"- {MessageTextFormat.Link(SaphiFormat.Escape(FullTitle(r)), client.ToAbsoluteUrl(r.Url))}")
            .ToList();

        if (related.Count > 0)
        {
            embed.AddField("See also", EmbedLayout.Column(related));
        }

        return embed.Build();
    }

    /// <summary>Where the section is in the wiki, its text and a link to read on.</summary>
    private string Describe(WikiSearchResult result)
    {
        var parts = new List<string>();

        if (result.SectionTitle != null)
        {
            var path = new[] { result.PageTitle, result.ParentSectionTitle }.OfType<string>().Distinct();
            parts.Add(MessageTextFormat.Subtext(SaphiFormat.Escape(string.Join(PathSeparator, path))));
        }

        parts.Add(FormatExcerpt(result.Excerpt));
        parts.Add(MessageTextFormat.Link(MessageTextFormat.Bold("Read more in the wiki →"), client.ToAbsoluteUrl(result.Url)));

        return string.Join("\n\n", parts);
    }

    /// <summary>
    /// Sets paragraphs apart and turns table rows into a list with the first cell in bold, since Discord has no tables
    /// and aligned columns would wrap on phones.
    /// </summary>
    private static string FormatExcerpt(string excerpt)
    {
        var text = new StringBuilder();
        var afterRow = false;

        foreach (var line in excerpt.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var cells = line.Split(CellSeparator).Select(SaphiFormat.Escape).ToList();
            var isRow = cells.Count > 1;

            if (text.Length > 0)
            {
                text.Append(isRow && afterRow ? "\n" : "\n\n");
            }

            text.Append(isRow ? $"- {MessageTextFormat.Bold(cells[0])}: {string.Join(" · ", cells.Skip(1))}" : cells[0]);
            afterRow = isRow;
        }

        return text.ToString();
    }

    private static string FullTitle(WikiSearchResult result) =>
        result.SectionTitle == null ? result.PageTitle : $"{result.PageTitle}{PathSeparator}{result.SectionTitle}";
}
