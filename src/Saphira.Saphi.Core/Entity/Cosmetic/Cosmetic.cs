using System.Text.Json.Serialization;

namespace Saphira.Saphi.Core.Entity.Cosmetic;

/// <summary>What paintjobs, skins and wheels share: players upload them and admins enable them on the site.</summary>
public abstract class Cosmetic
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("author")]
    public string? Author { get; set; }

    [JsonPropertyName("author_id")]
    public int? AuthorId { get; set; }

    /// <summary>The unlockable a player needs before using it, or null when it is free to use.</summary>
    [JsonPropertyName("unlockable_id")]
    public int? UnlockableId { get; set; }

    [JsonPropertyName("created_at")]
    public string? CreatedAt { get; set; }

    /// <summary>The thumbnail image, relative to the site, or null when it has none.</summary>
    [JsonPropertyName("thumbnail_url")]
    public string? ThumbnailUrl { get; set; }
}
