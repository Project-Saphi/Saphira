using Discord;
using Saphira.Core.Extensions.DependencyInjection;
using Saphira.Core.Logging;
using Saphira.Discord.Core.Interaction.Autocompletion.ValueProvider;
using Saphira.Saphi.Api;

namespace Saphira.Saphi.Interaction.Autocompletion.ValueProvider;

/// <summary>
/// Searches players by what has been typed so far. There are far more players than autocomplete can hold,
/// so loading a fixed list would leave most of them unreachable.
/// </summary>
[AutoRegister]
public class PlayerValueProvider(ISaphiApiClient client, IMessageLogger logger) : ISearchableValueProvider
{
    public Task<List<Value>> GetValuesAsync() => SearchAsync("", 25);

    public async Task<List<Value>> SearchAsync(string input, int limit)
    {
        var result = await client.SearchPlayersAsync(username: input, perPage: limit);

        if (!result.Success || result.Response == null)
        {
            logger.Log(LogSeverity.Error, "Saphira", $"Failed to search players for '{input}': {result.ErrorMessage ?? "Unknown error"}");
            return [];
        }

        return [.. result.Response.Data
            .OrderBy(p => p.Username.StartsWith(input, StringComparison.OrdinalIgnoreCase) ? 0 : 1)
            .ThenBy(p => p.Username.Length)
            .Select(p => new Value(p.Id, p.Name == p.Username ? p.Name : $"{p.Name} ({p.Username})"))];
    }
}
