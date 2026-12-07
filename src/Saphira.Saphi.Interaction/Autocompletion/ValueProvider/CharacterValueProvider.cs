using Saphira.Core.Extensions.DependencyInjection;
using Saphira.Discord.Core.Interaction.Autocompletion.ValueProvider;
using Saphira.Saphi.Api;

namespace Saphira.Saphi.Interaction.Autocompletion.ValueProvider;

[AutoRegister]
public class CharacterValueProvider(SaphiCatalog catalog) : IValueProvider
{
    public async Task<List<Value>> GetValuesAsync()
    {
        var characters = await catalog.GetCharactersAsync();
        return [.. characters.Select(c => new Value(c.Id, c.Name))];
    }
}
