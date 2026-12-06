using Discord;
using Saphira.Core.Logging;
using System.Collections.Concurrent;

namespace Saphira.Core.Security.Cooldown;

public class CooldownService(IMessageLogger logger, TimeProvider time)
{
    private readonly ConcurrentDictionary<string, CooldownRegistry> _registries = [];

    public string CreateCooldownRegistryName(string commandName)
    {
        return $"slash_command_{commandName}";
    }

    public void AddRegistry(string registryName, TimeSpan cooldown, bool clearIfExists = false)
    {
        if (cooldown == TimeSpan.Zero)
        {
            throw new ArgumentException("The cooldown cannot be zero.");
        }

        var registry = new CooldownRegistry(cooldown, time);

        if (clearIfExists)
        {
            _registries[registryName] = registry;
        }
        else if (!_registries.TryAdd(registryName, registry))
        {
            throw new ArgumentException($"The cooldown registry '{registryName}' already exists.");
        }

        logger.Log(LogSeverity.Verbose, "Saphira", $"Added new cooldown registry '{registryName}' with cooldown of {cooldown.TotalSeconds} seconds");
    }

    /// <summary>Adds the registry unless it exists, e.g. on every run of a command that has a cooldown.</summary>
    public void EnsureRegistry(string registryName, TimeSpan cooldown)
    {
        if (_registries.ContainsKey(registryName))
        {
            return;
        }

        try
        {
            AddRegistry(registryName, cooldown);
        }
        catch (ArgumentException) when (_registries.ContainsKey(registryName))
        {
            // added concurrently, which is just as good
        }
    }

    public void DeleteRegistry(string registryName)
    {
        if (!_registries.TryRemove(registryName, out _))
        {
            throw new ArgumentException($"No cooldown registry '{registryName}' exists.");
        }

        logger.Log(LogSeverity.Verbose, "Saphira", $"Removed cooldown registry '{registryName}'");
    }

    public void AddActionCooldown(string registryName, ulong userId, string actionName, bool overrideIfExists = false)
    {
        GetRegistry(registryName).AddEntry(userId, actionName, overrideIfExists);
        logger.Log(LogSeverity.Verbose, "Saphira", $"Added new cooldown for user {userId} for action '{actionName}' to registry '{registryName}'");
    }

    public bool CanUseActionAgain(string registryName, ulong userId, string actionName) =>
        GetRegistry(registryName).IsEntryExpired(userId, actionName);

    public void RemoveActionCooldown(string registryName, ulong userId, string actionName)
    {
        GetRegistry(registryName).RemoveEntry(userId, actionName);
        logger.Log(LogSeverity.Verbose, "Saphira", $"Removed cooldown for user {userId} for action '{actionName}' from registry '{registryName}'");
    }

    public void CleanupAllExpiredEntries()
    {
        foreach (var (name, registry) in _registries)
        {
            registry.CleanupExpiredEntries();
            logger.Log(LogSeverity.Verbose, "Saphira", $"Current size of registry '{name}': {registry.CountEntries()}");
        }
    }

    private CooldownRegistry GetRegistry(string registryName) =>
        _registries.TryGetValue(registryName, out var registry)
            ? registry
            : throw new ArgumentException($"No cooldown registry '{registryName}' exists.");
}
