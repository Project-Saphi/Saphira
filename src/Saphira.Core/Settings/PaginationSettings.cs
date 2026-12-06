using Microsoft.Extensions.Configuration;

namespace Saphira.Core.Settings;

public class PaginationSettings
{
    /// <summary>How long the page buttons of a result keep working after it was sent.</summary>
    [ConfigurationKeyName("timeout")]
    public TimeSpan Timeout { get; set; } = TimeSpan.FromMinutes(10);
}
