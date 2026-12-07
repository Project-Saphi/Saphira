using Saphira.Core.Extensions.DependencyInjection;
using Saphira.Discord.Core.Interaction.Autocompletion.ValueProvider;
using Saphira.Saphi.Api;

namespace Saphira.Saphi.Interaction.Autocompletion.ValueProvider;

/// <summary>Every skin with its character, since skins of different characters can share a name.</summary>
[AutoRegister]
public class SkinValueProvider(ISaphiApiClient client, SaphiCatalog catalog) : IValueProvider
{
    public async Task<List<Value>> GetValuesAsync()
    {
        var skins = (await client.GetSkinsAsync()).Response?.Data ?? [];
        var characters = (await catalog.GetCharactersAsync()).ToDictionary(c => c.Id, c => c.Name);

        return [.. skins
            .OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
            .Select(s => new Value(s.Id, characters.TryGetValue(s.CharacterId, out var character) ? $"{s.Name} · {character}" : s.Name))];
    }
}
