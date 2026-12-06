using Discord;

namespace Saphira.Core.Logging;

/// <summary>
/// Writes log lines to the console, coloured by severity. Tests pass their own <see cref="TextWriter"/> instead.
/// </summary>
public class ConsoleMessageLogger(Configuration configuration, TimeProvider time, TextWriter output) : IMessageLogger
{
    /// <summary>Lines are logged from many threads; each is written whole, in its own colour.</summary>
    private static readonly Lock WriteLock = new();

    public ConsoleMessageLogger(Configuration configuration, TimeProvider time) : this(configuration, time, Console.Out)
    {
    }

    public void Log(LogSeverity severity, string source, string message, Exception? exception = null)
    {
        if (!MeetsLogLevelRequirement(severity))
        {
            return;
        }

        var timestamp = time.GetLocalNow().ToString("HH:mm:ss");

        lock (WriteLock)
        {
            var originalColor = Console.ForegroundColor;
            Console.ForegroundColor = GetLogColor(severity);
            output.WriteLine($"[{timestamp}] [{source}] {message}");

            if (exception != null)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                output.WriteLine(exception.ToString());
            }

            Console.ForegroundColor = originalColor;
        }
    }

    public void Log(LogMessage message)
    {
        Log(message.Severity, message.Source, message.Message, message.Exception);
    }

    private bool MeetsLogLevelRequirement(LogSeverity severity)
    {
        return (int) severity <= configuration.MinimumLogLevel;
    }

    public static ConsoleColor GetLogColor(LogSeverity severity)
    {
        return severity switch
        {
            LogSeverity.Critical => ConsoleColor.DarkRed,
            LogSeverity.Error => ConsoleColor.Red,
            LogSeverity.Warning => ConsoleColor.Yellow,
            LogSeverity.Info => ConsoleColor.White,
            LogSeverity.Verbose => ConsoleColor.Gray,
            LogSeverity.Debug => ConsoleColor.DarkGray,
            _ => ConsoleColor.White
        };
    }
}
