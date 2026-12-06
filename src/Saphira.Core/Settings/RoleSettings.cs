using Microsoft.Extensions.Configuration;

namespace Saphira.Core.Settings;

/// <summary>The server's roles Saphira uses, by name.</summary>
public class RoleSettings
{
    /// <summary>Members with this role may use team commands, have no cooldowns and are not moderated.</summary>
    [ConfigurationKeyName("team")]
    public string Team { get; set; } = "Saphi Team";

    /// <summary>Given by /verify; verified members are not limited as new members.</summary>
    [ConfigurationKeyName("verified")]
    public string Verified { get; set; } = "Verified";

    /// <summary>Given to members while they stream CTR.</summary>
    [ConfigurationKeyName("streaming")]
    public string Streaming { get; set; } = "Streaming";

    /// <summary>The roles members may give and take themselves with /toggle.</summary>
    [ConfigurationKeyName("toggleable")]
    public List<string> Toggleable { get; set; } = [];
}
