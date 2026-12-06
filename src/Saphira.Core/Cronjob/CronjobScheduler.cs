using Discord;
using Saphira.Core.Logging;

namespace Saphira.Core.Cronjob;

/// <summary>
/// Runs each registered cronjob on a timer: first after its start delay, then every interval. A failing run is
/// logged and does not stop the next one.
/// </summary>
public class CronjobScheduler(IMessageLogger logger, TimeProvider time) : IDisposable
{
    private readonly List<ICronjob> _cronjobs = [];
    private readonly List<ITimer> _timers = [];

    public IReadOnlyList<ICronjob> Cronjobs => _cronjobs;

    public void RegisterCronjob(ICronjob cronjob)
    {
        if (!_cronjobs.Contains(cronjob))
        {
            _cronjobs.Add(cronjob);
        }
    }

    public void UnregisterCronjob(ICronjob cronjob)
    {
        _cronjobs.Remove(cronjob);
    }

    public void ScheduleCronjobs()
    {
        foreach (var cronjob in _cronjobs)
        {
            var timer = time.CreateTimer(
                _ => _ = ExecuteCronjobAsync(cronjob),
                null,
                cronjob.GetStartDelay(),
                cronjob.GetInterval());

            _timers.Add(timer);
            logger.Log(LogSeverity.Verbose, "Saphira", $"Added timer for cronjob {cronjob}");
        }
    }

    /// <summary>Runs a cronjob once. It never throws: a failure is logged.</summary>
    public async Task ExecuteCronjobAsync(ICronjob cronjob)
    {
        try
        {
            logger.Log(LogSeverity.Verbose, "Saphira", $"Executing cronjob {cronjob} ...");
            await Task.Run(cronjob.ExecuteAsync);
        }
        catch (Exception ex)
        {
            logger.Log(LogSeverity.Error, "Saphira", $"Cronjob {cronjob} failed: {ex.Message}", ex);
        }
    }

    public void Dispose()
    {
        foreach (var timer in _timers)
        {
            timer.Dispose();
        }

        _timers.Clear();
        GC.SuppressFinalize(this);
    }
}
