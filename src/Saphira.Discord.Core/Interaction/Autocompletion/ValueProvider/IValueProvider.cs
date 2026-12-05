namespace Saphira.Discord.Core.Interaction.Autocompletion.ValueProvider;

public class Value(int id, string name)
{
    public readonly int Id = id;
    public readonly string Name = name;
}

public interface IValueProvider
{
    public Task<List<Value>> GetValuesAsync();
}

/// <summary>
/// A provider whose values are too many to load up front, so it searches for what the user has typed so far.
/// The autocomplete handler then shows the results as they come, without filtering them again.
/// </summary>
public interface ISearchableValueProvider : IValueProvider
{
    public Task<List<Value>> SearchAsync(string input, int limit);
}
