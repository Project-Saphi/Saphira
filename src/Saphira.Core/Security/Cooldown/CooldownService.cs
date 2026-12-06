using Discord;
using Saphira.Core.Logging;
using System.Collections.Concurrent;

namespace Saphira.Core.Security.Cooldown;

public class CooldownService(IMessageLogger logger, TimeProvider time)
{
    private readonly ConcurrentDictionary<string, CooldownRegistry> _registries = [];
    private readonly ConcurrentDictionary<ulong, Reservation> _reservations = [];

    private record Reservation(string RegistryName, ulong UserId, string ActionName, DateTimeOffset StartedAt);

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

    /// <summary>
    /// Checks and starts the cooldown in one step. The start is held under <paramref name="reservationId"/>, e.g. the
    /// interaction's id, until <see cref="SettleCooldown"/> keeps or hands it back.
    /// </summary>
    public bool TryStartCooldown(string registryName, ulong userId, string actionName, ulong reservationId)
    {
        if (!GetRegistry(registryName).TryStart(userId, actionName, out var startedAt))
        {
            return false;
        }

        _reservations[reservationId] = new Reservation(registryName, userId, actionName, startedAt);
        logger.Log(LogSeverity.Verbose, "Saphira", $"Started cooldown for user {userId} for action '{actionName}' in registry '{registryName}'");
        return true;
    }

    /// <summary>
    /// Keeps the cooldown started under <paramref name="reservationId"/>, or hands it back when the action didn't happen
    /// after all, e.g. because another check refused it. Unknown ids are ignored.
    /// </summary>
    public void SettleCooldown(ulong reservationId, bool keep)
    {
        if (!_reservations.TryRemove(reservationId, out var reservation) || keep)
        {
            return;
        }

        if (_registries.TryGetValue(reservation.RegistryName, out var registry))
        {
            registry.RemoveEntryIfStartedAt(reservation.UserId, reservation.ActionName, reservation.StartedAt);
            logger.Log(LogSeverity.Verbose, "Saphira", $"Handed back cooldown for user {reservation.UserId} for action '{reservation.ActionName}' in registry '{reservation.RegistryName}'");
        }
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

        foreach (var (id, reservation) in _reservations)
        {
            if (!_registries.TryGetValue(reservation.RegistryName, out var registry) ||
                time.GetUtcNow() - reservation.StartedAt > registry.Cooldown)
            {
                _reservations.TryRemove(id, out _);
            }
        }

        logger.Log(LogSeverity.Verbose, "Saphira", $"Open cooldown reservations: {CountReservations()}");
    }

    /// <summary>How many started cooldowns are still waiting to be kept or handed back.</summary>
    public int CountReservations() => _reservations.Count;

    private CooldownRegistry GetRegistry(string registryName) =>
        _registries.TryGetValue(registryName, out var registry)
            ? registry
            : throw new ArgumentException($"No cooldown registry '{registryName}' exists.");
}
