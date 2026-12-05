using System.Text.Json.Serialization;

namespace Saphira.Saphi.Core.Entity.User;

public class UserProfile
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("username")]
    public string Username { get; set; } = "";

    [JsonPropertyName("display_name")]
    public string? DisplayName { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("avatar_url")]
    public string? AvatarUrl { get; set; }

    /// <summary>Always present; both fields are null for a player who has not set a country.</summary>
    [JsonPropertyName("country")]
    public ProfileCountry? Country { get; set; }

    [JsonPropertyName("stats")]
    public UserStats Stats { get; set; } = new();
}

public class ProfileCountry
{
    [JsonPropertyName("id")]
    public int? Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }
}
