using Discord;
using Microsoft.Extensions.Time.Testing;
using Moq;
using Saphira.Core.Cronjob;
using Saphira.Core.Logging;

namespace Saphira.Core.Tests;

public class CronjobSchedulerTests
{
    private FakeTimeProvider _time = null!;
    private Mock<IMessageLogger> _logger = null!;
    private CronjobScheduler _scheduler = null!;

    [SetUp]
    public void SetUp()
    {
        _time = new FakeTimeProvider();
        _logger = new Mock<IMessageLogger>();
        _scheduler = new CronjobScheduler(_logger.Object, _time);
    }

    [TearDown]
    public void TearDown() => _scheduler.Dispose();

    /// <summary>A cronjob that starts after one minute, runs every five, and counts its runs.</summary>
    private class CountingCronjob(Func<int, Task>? run = null) : ICronjob
    {
        private int _runs;

        public int Runs => Volatile.Read(ref _runs);

        public Task ExecuteAsync() => run?.Invoke(Interlocked.Increment(ref _runs)) ?? Task.FromResult(Interlocked.Increment(ref _runs));

        public TimeSpan GetStartDelay() => TimeSpan.FromMinutes(1);

        public TimeSpan GetInterval() => TimeSpan.FromMinutes(5);
    }

    [Test]
    public void ACronjobRunsAfterItsDelayThenEveryInterval()
    {
        var cronjob = new CountingCronjob();
        _scheduler.RegisterCronjob(cronjob);
        _scheduler.ScheduleCronjobs();

        _time.Advance(TimeSpan.FromSeconds(59));
        Assert.That(cronjob.Runs, Is.Zero);

        _time.Advance(TimeSpan.FromSeconds(1));
        Assert.That(() => cronjob.Runs, Is.EqualTo(1).After(2000, 10));

        _time.Advance(TimeSpan.FromMinutes(5));
        Assert.That(() => cronjob.Runs, Is.EqualTo(2).After(2000, 10));
    }

    [Test]
    public void AFailedRunIsLoggedAndTheNextOneStillHappens()
    {
        var cronjob = new CountingCronjob(run => run == 1 ? throw new InvalidOperationException("api down") : Task.CompletedTask);
        _scheduler.RegisterCronjob(cronjob);
        _scheduler.ScheduleCronjobs();

        _time.Advance(TimeSpan.FromMinutes(1));
        _time.Advance(TimeSpan.FromMinutes(5));

        Assert.That(() => cronjob.Runs, Is.EqualTo(2).After(2000, 10));
        _logger.Verify(l => l.Log(LogSeverity.Error, "Saphira", It.Is<string>(m => m.EndsWith("failed: api down")), It.IsAny<InvalidOperationException>()));
    }

    [Test]
    public async Task ARunNeverThrows()
    {
        var cronjob = new CountingCronjob(_ => Task.FromException(new TimeoutException()));

        await _scheduler.ExecuteCronjobAsync(cronjob);

        _logger.Verify(l => l.Log(LogSeverity.Error, "Saphira", It.IsAny<string>(), It.IsAny<TimeoutException>()));
    }

    [Test]
    public async Task NothingRunsAfterDisposal()
    {
        var cronjob = new CountingCronjob();
        _scheduler.RegisterCronjob(cronjob);
        _scheduler.ScheduleCronjobs();

        _scheduler.Dispose();
        _time.Advance(TimeSpan.FromHours(1));
        await Task.Delay(50);

        Assert.That(cronjob.Runs, Is.Zero);
    }

    [Test]
    public void ACronjobIsRegisteredOnceAndCanBeRemoved()
    {
        var cronjob = new CountingCronjob();

        _scheduler.RegisterCronjob(cronjob);
        _scheduler.RegisterCronjob(cronjob);
        Assert.That(_scheduler.Cronjobs, Has.Count.EqualTo(1));

        _scheduler.UnregisterCronjob(cronjob);
        _scheduler.UnregisterCronjob(cronjob);
        Assert.That(_scheduler.Cronjobs, Is.Empty);
    }
}

public class ConsoleMessageLoggerTests
{
    private FakeTimeProvider _time = null!;
    private StringWriter _output = null!;

    [SetUp]
    public void SetUp()
    {
        _time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 6, 14, 5, 9, TimeSpan.Zero));
        _time.SetLocalTimeZone(TimeZoneInfo.Utc);
        _output = new StringWriter();
    }

    [TearDown]
    public void TearDown() => _output.Dispose();

    private ConsoleMessageLogger Logger(LogSeverity minimum = LogSeverity.Debug) =>
        new(new Configuration { Logging = { MinimumLevel = minimum } }, _time, _output);

    private string[] Lines() => _output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

    [Test]
    public void ALineNamesTheLocalTimeAndTheSource()
    {
        Logger().Log(LogSeverity.Info, "Saphira", "Ready");

        Assert.That(Lines(), Is.EqualTo(new[] { "[14:05:09] [Saphira] Ready" }));
    }

    [Test]
    public void MessagesBelowTheMinimumLevelAreLeftOut()
    {
        var logger = Logger(LogSeverity.Warning);

        logger.Log(LogSeverity.Error, "Saphira", "kept");
        logger.Log(LogSeverity.Warning, "Saphira", "kept too");
        logger.Log(LogSeverity.Info, "Saphira", "dropped");

        Assert.That(Lines().Select(l => l[11..]), Is.EqualTo(new[] { "[Saphira] kept", "[Saphira] kept too" }));
    }

    [Test]
    public void AnExceptionIsWrittenBelowTheLine()
    {
        Logger().Log(LogSeverity.Error, "Saphira", "Failed", new InvalidOperationException("boom"));

        Assert.That(Lines()[1], Is.EqualTo("System.InvalidOperationException: boom"));
    }

    [Test]
    public void DiscordsOwnLogMessagesAreWrittenTheSameWay()
    {
        Logger().Log(new LogMessage(LogSeverity.Warning, "Gateway", "Reconnecting"));

        Assert.That(Lines(), Is.EqualTo(new[] { "[14:05:09] [Gateway] Reconnecting" }));
    }

    [TestCase(LogSeverity.Critical, ConsoleColor.DarkRed)]
    [TestCase(LogSeverity.Error, ConsoleColor.Red)]
    [TestCase(LogSeverity.Warning, ConsoleColor.Yellow)]
    [TestCase(LogSeverity.Info, ConsoleColor.White)]
    [TestCase(LogSeverity.Verbose, ConsoleColor.Gray)]
    [TestCase(LogSeverity.Debug, ConsoleColor.DarkGray)]
    public void EachSeverityHasItsColour(LogSeverity severity, ConsoleColor color)
    {
        Assert.That(ConsoleMessageLogger.GetLogColor(severity), Is.EqualTo(color));
    }
}

public class ApplicationTests
{
    [Test]
    public void SaphirasAssembliesAreLoadedOnce()
    {
        var assemblies = new Application(new Mock<IMessageLogger>().Object).LoadAssemblies();

        Assert.Multiple(() =>
        {
            Assert.That(assemblies, Does.Contain(typeof(Application).Assembly));
            Assert.That(assemblies.Select(a => a.FullName), Is.Unique);
            Assert.That(assemblies.Select(a => a.GetName().Name), Has.All.StartWith("Saphira"));
        });
    }
}
