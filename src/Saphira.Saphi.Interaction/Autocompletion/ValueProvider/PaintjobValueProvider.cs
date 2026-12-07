using Saphira.Core.Extensions.DependencyInjection;
using Saphira.Discord.Core.Interaction.Autocompletion.ValueProvider;
using Saphira.Saphi.Api;

namespace Saphira.Saphi.Interaction.Autocompletion.ValueProvider;

/// <summary>Every paintjob with the kart type it fits, since paintjobs of different kart types can share a name.</summary>
[AutoRegister]
public class PaintjobValueProvider(ISaphiApiClient client, SaphiCatalog catalog) : IValueProvider
{
    public async Task<List<Value>> GetValuesAsync()
    {
        var paintjobs = (await client.GetPaintjobsAsync()).Response?.Data ?? [];
        var kartTypes = (await catalog.GetKartTypesAsync()).ToDictionary(k => k.Id, k => k.Name);

        return [.. paintjobs
            .OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .Select(p => new Value(p.Id, kartTypes.TryGetValue(p.KartTypeId, out var kartType) ? $"{p.Name} · {kartType}" : p.Name))];
    }
}
