using System.Text.Json.Serialization;

namespace Saphira.Saphi.Core.Entity;

public class CustomTrack
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; }

    [JsonPropertyName("author")]
    public string Author { get; set; }

    [JsonPropertyName("is_active")]
    public bool IsActive { get; set; }

    [JsonPropertyName("has_leaderboard")]
    public bool HasLeaderboard { get; set; }

    [JsonPropertyName("created_at")]
    public string? CreatedAt { get; set; }

    [JsonPropertyName("submission_count")]
    public int SubmissionCount { get; set; }

    [JsonPropertyName("standards")]
    public List<CustomTrackStandard>? Standards { get; set; }
}
