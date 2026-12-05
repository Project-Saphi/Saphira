using Saphira.Core.Extensions.DependencyInjection;
using Saphira.Discord.Core.Interaction.Autocompletion.ValueProvider;
using Saphira.Saphi.Api;

namespace Saphira.Saphi.Interaction.Autocompletion.ValueProvider;

/// <summary>
/// Only ranked modes have boards, records and rankings; the API rejects the others.
/// </summary>
[AutoRegister]
public class GameModeValueProvider(SaphiCatalog catalog) : IValueProvider
{
    public async Task<List<Value>> GetValuesAsync()
    {
        var modes = await catalog.GetRankedGameModesAsync();
        return [.. modes.Select(m => new Value(m.Id, m.Name))];
    }
}
