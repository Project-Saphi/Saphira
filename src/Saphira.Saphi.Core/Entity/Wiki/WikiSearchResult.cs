using System.Text.Json.Serialization;

namespace Saphira.Saphi.Core.Entity.Wiki;

/// <summary>A section of the wiki or the installation guide that matches a search.</summary>
public class WikiSearchResult
{
    [JsonPropertyName("page_title")]
    public string PageTitle { get; set; } = "";

    /// <summary>Null for the intro of the page.</summary>
    [JsonPropertyName("section_title")]
    public string? SectionTitle { get; set; }

    /// <summary>The heading the section belongs to; null at the top level of the page.</summary>
    [JsonPropertyName("parent_section_title")]
    public string? ParentSectionTitle { get; set; }

    /// <summary>Relative to the site root, with the section's anchor if it has one.</summary>
    [JsonPropertyName("url")]
    public string Url { get; set; } = "";

    /// <summary>
    /// The best matching part as plain text, at most 500 characters. Each paragraph, list item and table row is a line;
    /// the cells of a row are separated by <c> | </c>.
    /// </summary>
    [JsonPropertyName("excerpt")]
    public string Excerpt { get; set; } = "";

    /// <summary>Relevance from 0 to 1, relative to the best result of the same search.</summary>
    [JsonPropertyName("score")]
    public double Score { get; set; }
}
