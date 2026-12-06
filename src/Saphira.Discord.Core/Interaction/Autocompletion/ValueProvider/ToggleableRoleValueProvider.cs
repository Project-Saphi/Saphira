using Saphira.Core;
using Saphira.Core.Extensions.DependencyInjection;

namespace Saphira.Discord.Core.Interaction.Autocompletion.ValueProvider;

/// <summary>The roles from <c>roles.toggleable</c> in config.json, numbered from 1 in their configured order.</summary>
[AutoRegister]
public class ToggleableRoleValueProvider(Configuration configuration) : IValueProvider
{
    public Task<List<Value>> GetValuesAsync()
    {
        var values = configuration.Roles.Toggleable.Select((name, index) => new Value(index + 1, name)).ToList();
        return Task.FromResult(values);
    }

    public string? GetToggleableRole(int id) => configuration.Roles.Toggleable.ElementAtOrDefault(id - 1);
}
