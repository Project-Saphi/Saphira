using Microsoft.Extensions.Configuration;

namespace Saphira.Core.Settings;

public class AutocompleteSettings
{
    /// <summary>How many suggestions are shown while typing a command option; Discord allows at most 25.</summary>
    [ConfigurationKeyName("max_suggestions")]
    public int MaxSuggestions { get; set; } = 15;
}
