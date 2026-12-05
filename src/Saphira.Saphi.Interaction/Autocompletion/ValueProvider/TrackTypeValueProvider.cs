using Saphira.Core.Extensions.DependencyInjection;
using Saphira.Discord.Core.Interaction.Autocompletion.ValueProvider;
using Saphira.Saphi.Api;

namespace Saphira.Saphi.Interaction.Autocompletion.ValueProvider;

[AutoRegister]
public class TrackTypeValueProvider(SaphiCatalog catalog) : IValueProvider
{
    public async Task<List<Value>> GetValuesAsync()
    {
        var trackTypes = await catalog.GetTrackTypesAsync();
        return [.. trackTypes.Select(t => new Value(t.Id, t.Name))];
    }
}
