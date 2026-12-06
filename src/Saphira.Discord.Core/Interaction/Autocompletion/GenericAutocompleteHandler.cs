using Discord;
using Discord.Interactions;
using Microsoft.Extensions.DependencyInjection;
using Saphira.Core;
using Saphira.Core.Logging;
using Saphira.Discord.Core.Interaction.Autocompletion.ValueProvider;

namespace Saphira.Discord.Core.Interaction.Autocompletion;

public class GenericAutocompleteHandler<TProvider> : AutocompleteHandler
    where TProvider : IValueProvider
{
    /// <summary>Discord shows at most 25 suggestions.</summary>
    public const int MaxSuggestions = 25;

    /// <summary>Used when the configured number is outside what Discord allows.</summary>
    public const int DefaultSuggestions = 15;

    /// <summary>Discord rejects suggestion names longer than this.</summary>
    public const int MaxNameLength = 100;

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
            var userInput = autocompleteInteraction.Data.Current.Value?.ToString() ?? "";

            var suggestions = await SuggestAsync(provider, userInput, SuggestionCount(configuration.MaxAutocompleteSuggestions));

            return AutocompletionResult.FromSuccess(suggestions);
        }
        catch (Exception ex)
        {
            services.GetService<IMessageLogger>()?.Log(LogSeverity.Error, "Saphira", $"Error in {typeof(TProvider).Name} autocompletion: {ex.Message}");
            return AutocompletionResult.FromError(InteractionCommandError.Unsuccessful, "An error occurred");
        }
    }

    /// <summary>
    /// The suggestions for what the user has typed so far. A searchable provider is asked directly; otherwise the
    /// values are filtered here.
    /// </summary>
    public static async Task<List<AutocompleteResult>> SuggestAsync(IValueProvider provider, string userInput, int count)
    {
        userInput = userInput.Trim();

        var values = provider is ISearchableValueProvider searchable
            ? await searchable.SearchAsync(userInput, count)
            : Filter(await provider.GetValuesAsync(), userInput);

        return [.. (values ?? [])
            .Take(count)
            .Select(v => new AutocompleteResult(Truncate(v.Name), v.Id.ToString()))];
    }

    /// <summary>The configured number of suggestions, or <see cref="DefaultSuggestions"/> if Discord doesn't allow it.</summary>
    public static int SuggestionCount(int configured) =>
        configured is >= 1 and <= MaxSuggestions ? configured : DefaultSuggestions;

    /// <summary>Matches anywhere in the name, or the id exactly, listing names that start with the input first.</summary>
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

    private static string Truncate(string name) => name.Length <= MaxNameLength ? name : name[..(MaxNameLength - 1)] + "…";
}
