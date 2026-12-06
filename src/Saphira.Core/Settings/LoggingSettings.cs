using Discord;
using Microsoft.Extensions.Configuration;

namespace Saphira.Core.Settings;

public class LoggingSettings
{
    /// <summary>The least severe messages still logged, by name (e.g. "Info") or number.</summary>
    [ConfigurationKeyName("minimum_level")]
    public LogSeverity MinimumLevel { get; set; } = LogSeverity.Info;
}
