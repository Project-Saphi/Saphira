using Discord;
using Saphira.Core.Extensions.DependencyInjection;
using Saphira.Core.Logging;
using Saphira.Discord.Core.Interaction.Autocompletion.ValueProvider;
using Saphira.Saphi.Api;
using Saphira.Saphi.Core.Entity.Reference;

namespace Saphira.Saphi.Interaction.Autocompletion.ValueProvider;

/// <summary>
/// Every track of every collection. The collection is part of the name because track names can repeat across them.
/// </summary>
[AutoRegister]
public class TrackValueProvider(ISaphiApiClient client, SaphiCatalog catalog, IMessageLogger logger) : IValueProvider
{
    public async Task<List<Value>> GetValuesAsync()
    {
        var result = await client.GetTracksAsync();

        if (!result.Success || result.Response == null)
        {
            logger.Log(LogSeverity.Error, "Saphira", $"Failed to fetch tracks: {result.ErrorMessage ?? "Unknown error"}");
            return [];
        }

        var collections = (await catalog.GetCollectionsAsync()).ToDictionary(c => c.Id, c => c.DisplayName);

        return [.. result.Response.Data
            .OrderBy(t => t.CollectionId)
            .ThenBy(t => t.Name)
            .Select(t => new Value(t.Id, $"{t.Name} · {collections.GetValueOrDefault(t.CollectionId, TrackCollection.ToDisplayName(t.Collection))}"))];
    }
}
