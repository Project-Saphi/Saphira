namespace Saphira.Core.Security.Cooldown;

/// <summary>
/// When each user last did an action. Users are keyed by id: the same Discord user can arrive as different
/// objects from one interaction to the next. Interactions run concurrently, so every access is locked.
/// </summary>
public class CooldownRegistry(TimeSpan cooldown, TimeProvider time)
{
    private readonly Dictionary<(ulong UserId, string ActionName), CooldownRegistryEntry> _entries = [];
    private readonly Lock _lock = new();

    public TimeSpan Cooldown => cooldown;

    public void AddEntry(ulong userId, string actionName, bool overrideIfExists = false)
    {
        lock (_lock)
        {
            if (_entries.ContainsKey((userId, actionName)) && !overrideIfExists)
            {
                throw new ArgumentException($"There is already a cooldown entry for user {userId} and action {actionName}");
            }

            _entries[(userId, actionName)] = new CooldownRegistryEntry(userId, actionName, time.GetUtcNow());
        }
    }

    /// <summary>Whether the user may do the action again: they never did, or the cooldown has passed since.</summary>
    public bool IsEntryExpired(ulong userId, string actionName)
    {
        lock (_lock)
        {
            return !_entries.TryGetValue((userId, actionName), out var entry) || IsExpired(entry);
        }
    }

    public void RemoveEntry(ulong userId, string actionName)
    {
        lock (_lock)
        {
            if (!_entries.Remove((userId, actionName)))
            {
                throw new ArgumentException($"No cooldown entry for user {userId} and action {actionName} exists.");
            }
        }
    }

    public void CleanupExpiredEntries()
    {
        lock (_lock)
        {
            foreach (var key in _entries.Where(e => IsExpired(e.Value)).Select(e => e.Key).ToList())
            {
                _entries.Remove(key);
            }
        }
    }

    public int CountEntries(ulong? userId = null, string? actionName = null)
    {
        lock (_lock)
        {
            return _entries.Values.Count(e =>
                (userId == null || e.UserId == userId) &&
                (actionName == null || e.ActionName == actionName));
        }
    }

    private bool IsExpired(CooldownRegistryEntry entry) => time.GetUtcNow() - entry.LastExecuted > cooldown;
}
