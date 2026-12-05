using System.Text.Json.Serialization;

namespace Saphira.Saphi.Api.Response;

public class SaphiApiResponse<T> : SaphiApiResponse<T, PaginationMeta>
{
}

public class SaphiApiResponse<T, TMeta> where TMeta : PaginationMeta, new()
{
    [JsonPropertyName("data")]
    public List<T> Data { get; set; } = new();

    [JsonPropertyName("meta")]
    public TMeta Meta { get; set; } = new();
}

public class PaginationMeta
{
    [JsonPropertyName("current_page")]
    public int CurrentPage { get; set; }

    [JsonPropertyName("per_page")]
    public int PerPage { get; set; }

    [JsonPropertyName("total")]
    public int Total { get; set; }

    [JsonPropertyName("total_pages")]
    public int TotalPages { get; set; }
}

/// <summary>
/// Standings are always of one collection and one game mode, which these endpoints echo back.
/// </summary>
public class ScopedMeta : PaginationMeta
{
    [JsonPropertyName("collection_id")]
    public int? CollectionId { get; set; }

    [JsonPropertyName("collection")]
    public string? Collection { get; set; }

    [JsonPropertyName("game_mode_id")]
    public int? GameModeId { get; set; }
}
