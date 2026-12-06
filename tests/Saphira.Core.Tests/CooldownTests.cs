using Microsoft.Extensions.Time.Testing;
using Moq;
using Saphira.Core.Logging;
using Saphira.Core.Security.Cooldown;

namespace Saphira.Core.Tests;

public class CooldownRegistryTests
{
    private static readonly TimeSpan Cooldown = TimeSpan.FromSeconds(30);

    private FakeTimeProvider _time = null!;
    private CooldownRegistry _registry = null!;

    [SetUp]
    public void SetUp()
    {
        _time = new FakeTimeProvider();
        _registry = new CooldownRegistry(Cooldown, _time);
    }

    [Test]
    public void AUserWithoutAnEntryMayActRightAway()
    {
        Assert.That(_registry.IsEntryExpired(1, "usage"), Is.True);
    }

    [Test]
    public void AUserMustWaitOutTheCooldown()
    {
        _registry.AddEntry(1, "usage");

        _time.Advance(Cooldown);
        Assert.That(_registry.IsEntryExpired(1, "usage"), Is.False, "not yet at exactly the cooldown");

        _time.Advance(TimeSpan.FromMilliseconds(1));
        Assert.That(_registry.IsEntryExpired(1, "usage"), Is.True);
    }

    [Test]
    public void CooldownsAreKeptPerUserAndAction()
    {
        _registry.AddEntry(1, "usage");

        Assert.Multiple(() =>
        {
            Assert.That(_registry.IsEntryExpired(2, "usage"), Is.True);
            Assert.That(_registry.IsEntryExpired(1, "other"), Is.True);
        });
    }

    [Test]
    public void OverridingRestartsTheCooldown()
    {
        _registry.AddEntry(1, "usage");
        _time.Advance(TimeSpan.FromSeconds(20));
        _registry.AddEntry(1, "usage", overrideIfExists: true);
        _time.Advance(TimeSpan.FromSeconds(20));

        Assert.That(_registry.IsEntryExpired(1, "usage"), Is.False);
    }

    [Test]
    public void AddingTwiceWithoutOverrideFails()
    {
        _registry.AddEntry(1, "usage");

        Assert.Throws<ArgumentException>(() => _registry.AddEntry(1, "usage"));
    }

    [Test]
    public void RemovingLiftsTheCooldownAndUnknownEntriesCannotBeRemoved()
    {
        _registry.AddEntry(1, "usage");
        _registry.RemoveEntry(1, "usage");

        Assert.Multiple(() =>
        {
            Assert.That(_registry.IsEntryExpired(1, "usage"), Is.True);
            Assert.Throws<ArgumentException>(() => _registry.RemoveEntry(1, "usage"));
        });
    }

    [Test]
    public void CleanupRemovesOnlyExpiredEntries()
    {
        _registry.AddEntry(1, "usage");
        _time.Advance(TimeSpan.FromSeconds(20));
        _registry.AddEntry(2, "usage");
        _time.Advance(TimeSpan.FromSeconds(20));

        _registry.CleanupExpiredEntries();

        Assert.Multiple(() =>
        {
            Assert.That(_registry.CountEntries(), Is.EqualTo(1));
            Assert.That(_registry.CountEntries(userId: 2), Is.EqualTo(1));
            Assert.That(_registry.CountEntries(actionName: "other"), Is.Zero);
        });
    }

    [Test]
    public void ConcurrentUseIsSafe()
    {
        Parallel.For(0, 1000, i =>
        {
            _registry.AddEntry((ulong) i, "usage");
            _registry.IsEntryExpired((ulong) i, "usage");
        });

        Assert.That(_registry.CountEntries(), Is.EqualTo(1000));
    }
}

public class CooldownServiceCooldownTests
{
    private FakeTimeProvider _time = null!;
    private CooldownService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _time = new FakeTimeProvider();
        _service = new CooldownService(new Mock<IMessageLogger>().Object, _time);
    }

    [Test]
    public void ACooldownBlocksTheUserUntilItPasses()
    {
        _service.AddRegistry("ping", TimeSpan.FromSeconds(10));
        _service.AddActionCooldown("ping", 1, "usage");

        Assert.That(_service.CanUseActionAgain("ping", 1, "usage"), Is.False);

        _time.Advance(TimeSpan.FromSeconds(11));
        Assert.That(_service.CanUseActionAgain("ping", 1, "usage"), Is.True);
    }

    [Test]
    public void EnsureRegistryKeepsAnExistingRegistry()
    {
        _service.EnsureRegistry("ping", TimeSpan.FromSeconds(10));
        _service.AddActionCooldown("ping", 1, "usage");
        _service.EnsureRegistry("ping", TimeSpan.FromSeconds(10));

        Assert.That(_service.CanUseActionAgain("ping", 1, "usage"), Is.False);
    }

    [Test]
    public void UnknownRegistriesAreRejected()
    {
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentException>(() => _service.AddActionCooldown("missing", 1, "usage"));
            Assert.Throws<ArgumentException>(() => _service.CanUseActionAgain("missing", 1, "usage"));
            Assert.Throws<ArgumentException>(() => _service.RemoveActionCooldown("missing", 1, "usage"));
        });
    }

    [Test]
    public void CleanupRunsOverEveryRegistry()
    {
        _service.AddRegistry("a", TimeSpan.FromSeconds(10));
        _service.AddActionCooldown("a", 1, "usage");
        _time.Advance(TimeSpan.FromSeconds(11));

        _service.CleanupAllExpiredEntries();

        Assert.DoesNotThrow(() => _service.AddActionCooldown("a", 1, "usage"), "the expired entry was removed");
    }
}

public class CooldownReservationTests
{
    private FakeTimeProvider _time = null!;
    private CooldownService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _time = new FakeTimeProvider();
        _service = new CooldownService(new Mock<IMessageLogger>().Object, _time);
        _service.AddRegistry("ping", TimeSpan.FromSeconds(10));
    }

    [Test]
    public void StartingIsRefusedWhileTheCooldownRuns()
    {
        Assert.Multiple(() =>
        {
            Assert.That(_service.TryStartCooldown("ping", 1, "usage", reservationId: 1), Is.True);
            Assert.That(_service.TryStartCooldown("ping", 1, "usage", reservationId: 2), Is.False);
            Assert.That(_service.TryStartCooldown("ping", 2, "usage", reservationId: 3), Is.True, "other users are not affected");
        });
    }

    [Test]
    public void AKeptCooldownStays()
    {
        _service.TryStartCooldown("ping", 1, "usage", reservationId: 1);
        _service.SettleCooldown(1, keep: true);

        Assert.That(_service.CanUseActionAgain("ping", 1, "usage"), Is.False);
    }

    [Test]
    public void AHandedBackCooldownIsLifted()
    {
        _service.TryStartCooldown("ping", 1, "usage", reservationId: 1);
        _service.SettleCooldown(1, keep: false);

        Assert.That(_service.CanUseActionAgain("ping", 1, "usage"), Is.True);
    }

    [Test]
    public void HandingBackLeavesALaterCooldownAlone()
    {
        _service.TryStartCooldown("ping", 1, "usage", reservationId: 1);
        _time.Advance(TimeSpan.FromSeconds(11));
        _service.TryStartCooldown("ping", 1, "usage", reservationId: 2);

        _service.SettleCooldown(1, keep: false);

        Assert.That(_service.CanUseActionAgain("ping", 1, "usage"), Is.False);
    }

    [Test]
    public void SettlingWorksOnceAndIgnoresUnknownIds()
    {
        _service.TryStartCooldown("ping", 1, "usage", reservationId: 1);
        _service.SettleCooldown(1, keep: true);

        Assert.Multiple(() =>
        {
            Assert.DoesNotThrow(() => _service.SettleCooldown(1, keep: false));
            Assert.DoesNotThrow(() => _service.SettleCooldown(99, keep: false));
            Assert.That(_service.CanUseActionAgain("ping", 1, "usage"), Is.False);
        });
    }

    [Test]
    public void CleanupDropsReservationsThatWereNeverSettled()
    {
        _service.TryStartCooldown("ping", 1, "usage", reservationId: 1);
        _time.Advance(TimeSpan.FromSeconds(5));
        _service.TryStartCooldown("ping", 2, "usage", reservationId: 2);
        _time.Advance(TimeSpan.FromSeconds(6));

        _service.CleanupAllExpiredEntries();

        Assert.That(_service.CountReservations(), Is.EqualTo(1), "only the one whose cooldown has passed is dropped");
    }

    [Test]
    public void CleanupDropsReservationsOfARemovedRegistry()
    {
        _service.TryStartCooldown("ping", 1, "usage", reservationId: 1);
        _service.DeleteRegistry("ping");

        _service.CleanupAllExpiredEntries();

        Assert.That(_service.CountReservations(), Is.Zero);
    }

    [Test]
    public void OnlyOneOfManySimultaneousStartsWins()
    {
        var started = 0;

        Parallel.For(0, 100, i =>
        {
            if (_service.TryStartCooldown("ping", 1, "usage", (ulong) i))
            {
                Interlocked.Increment(ref started);
            }
        });

        Assert.That(started, Is.EqualTo(1));
    }
}
