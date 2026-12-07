using Saphira.Core.Extensions.DependencyInjection;
using Saphira.Discord.Core.Interaction.Autocompletion.ValueProvider;
using Saphira.Saphi.Api;

namespace Saphira.Saphi.Interaction.Autocompletion.ValueProvider;

[AutoRegister]
public class WheelsValueProvider(ISaphiApiClient client) : IValueProvider
{
    public async Task<List<Value>> GetValuesAsync()
    {
        var wheels = (await client.GetWheelsAsync()).Response?.Data ?? [];

        return [.. wheels
            .OrderBy(w => w.Name, StringComparer.OrdinalIgnoreCase)
            .Select(w => new Value(w.Id, w.Name))];
    }
}
