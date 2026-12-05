using Saphira.Core.Extensions.DependencyInjection;
using Saphira.Discord.Core.Interaction.Autocompletion.ValueProvider;
using Saphira.Saphi.Api;

namespace Saphira.Saphi.Interaction.Autocompletion.ValueProvider;

[AutoRegister]
public class CategoryValueProvider(SaphiCatalog catalog) : IValueProvider
{
    public async Task<List<Value>> GetValuesAsync()
    {
        var categories = await catalog.GetCategoryNamesAsync();
        return [.. categories.Select(c => new Value(c.Key, c.Value))];
    }
}
