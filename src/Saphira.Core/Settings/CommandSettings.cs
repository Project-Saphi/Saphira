using Microsoft.Extensions.Configuration;

namespace Saphira.Core.Settings;

public class CommandSettings
{
    /// <summary>The cooldown of every command with a cooldown that doesn't set its own.</summary>
    [ConfigurationKeyName("default_cooldown")]
    public TimeSpan DefaultCooldown { get; set; } = TimeSpan.FromSeconds(15);

    /// <summary>Settings of single commands, by command name. Configured commands are merged with these defaults.</summary>
    [ConfigurationKeyName("per_command")]
    public Dictionary<string, CommandOptions> PerCommand { get; set; } = new(StringComparer.OrdinalIgnoreCase)
    {
        ["events"] = new() { EntriesPerPage = 12 },
        ["leaderboard"] = new() { EntriesPerPage = 40 },
        ["livestreams"] = new() { EntriesPerPage = 15 },
        ["matchup"] = new() { EntriesPerPage = 30 },
        ["pbs"] = new() { EntriesPerPage = 10 },
        ["rankings"] = new() { EntriesPerPage = 50 },
        ["site-records"] = new() { EntriesPerPage = 15 },
        ["sr-history"] = new() { EntriesPerPage = 10 },
        ["standards"] = new() { EntriesPerPage = 12 },
        ["tracks"] = new() { Cooldown = TimeSpan.FromSeconds(30), EntriesPerPage = 12 },
        ["unlockables"] = new() { EntriesPerPage = 30 },
        ["paintjobs"] = new() { EntriesPerPage = 12 },
        ["skins"] = new() { EntriesPerPage = 12 },
        ["wheels"] = new() { EntriesPerPage = 12 }
    };

    /// <summary>The settings of a command; one that isn't configured gets the defaults of <see cref="CommandOptions"/>.</summary>
    public CommandOptions For(string commandName) => PerCommand.GetValueOrDefault(commandName) ?? new();

    public TimeSpan CooldownOf(string commandName) => For(commandName).Cooldown ?? DefaultCooldown;
}

public class CommandOptions
{
    /// <summary>Overrides <see cref="CommandSettings.DefaultCooldown"/>; only used by commands that have a cooldown.</summary>
    [ConfigurationKeyName("cooldown")]
    public TimeSpan? Cooldown { get; set; }

    /// <summary>How many entries a page of the command's results shows.</summary>
    [ConfigurationKeyName("entries_per_page")]
    public int EntriesPerPage { get; set; } = 10;
}
