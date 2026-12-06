namespace Saphira.Core.Security.Cooldown;

public record CooldownRegistryEntry(
    ulong UserId,
    string ActionName,
    DateTimeOffset LastExecuted
);
