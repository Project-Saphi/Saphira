using Discord;
using Discord.Interactions;
using Microsoft.Extensions.DependencyInjection;
using Saphira.Core;
using Saphira.Discord.Core.Interaction.Autocompletion.ValueProvider;

namespace Saphira.Discord.Core.Interaction.Autocompletion;

public class GenericAutocompleteHandler<TProvider> : AutocompleteHandler
    where TProvider : IValueProvider
{
    public override async Task<AutocompletionResult> GenerateSuggestionsAsync(
        IInteractionContext context,
        IAutocompleteInteraction autocompleteInteraction,
        IParameterInfo parameter,
        IServiceProvider services
        )
    {
        try
        {
            var configuration = services.GetRequiredService<Configuration>();
            var provider = services.GetRequiredService<TProvider>();
            var userInput = (autocompleteInteraction.Data.Current.Value?.ToString() ?? "").Trim();
            var suggestionCount = GetMaxSuggestionCount(configuration);

            var values = provider is ISearchableValueProvider searchable
                ? await searchable.SearchAsync(userInput, suggestionCount)
                : Filter(await provider.GetValuesAsync(), userInput);

            var suggestions = (values ?? [])
                .Take(suggestionCount)
                .Select(v => new AutocompleteResult(Truncate(v.Name), v.Id.ToString()));

            return AutocompletionResult.FromSuccess(suggestions);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in {typeof(TProvider).Name} autocompletion: {ex.Message}");
            return AutocompletionResult.FromError(InteractionCommandError.Unsuccessful, "An error occurred");
        }
    }

    /// <summary>Matches anywhere in the name, listing names that start with the input first.</summary>
    private static List<Value> Filter(List<Value>? values, string userInput)
    {
        if (values == null)
        {
            return [];
        }

        return [.. values
            .Where(v => v.Name.Contains(userInput, StringComparison.OrdinalIgnoreCase) || v.Id.ToString() == userInput)
            .OrderBy(v => v.Name.StartsWith(userInput, StringComparison.OrdinalIgnoreCase) ? 0 : 1)];
    }

    // Discord rejects suggestion names longer than 100 characters
    private static string Truncate(string name) => name.Length <= 100 ? name : name[..99] + "…";

    private int GetMaxSuggestionCount(Configuration botConfiguration)
    {
        var suggestionsCount = botConfiguration.MaxAutocompleteSuggestions;

        // Discord is limited to 25 suggestions at most
        // We default to 15 if the owner configures some bullshit
        if (suggestionsCount < 1 || suggestionsCount > 25)
        {
            suggestionsCount = 15;
        }

        return suggestionsCount;
    }
}
