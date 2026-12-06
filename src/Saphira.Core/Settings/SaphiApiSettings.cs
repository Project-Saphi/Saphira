using Microsoft.Extensions.Configuration;

namespace Saphira.Core.Settings;

public class SaphiApiSettings
{
    /// <summary>The address of the leaderboard website's API; must be https.</summary>
    [ConfigurationKeyName("base_url")]
    public string BaseUrl { get; set; } = "";

    [ConfigurationKeyName("api_key")]
    public string ApiKey { get; set; } = "";

    /// <summary>How long a request may take before it fails.</summary>
    [ConfigurationKeyName("timeout")]
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);

    [ConfigurationKeyName("cache_durations")]
    public CacheDurationSettings CacheDurations { get; set; } = new();
}
