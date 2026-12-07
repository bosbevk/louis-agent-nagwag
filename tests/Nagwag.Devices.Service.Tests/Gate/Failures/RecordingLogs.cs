using Microsoft.Extensions.Logging;

namespace Nagwag.Devices.Service.Tests.Gate.Failures;

/// <summary>
/// Keeps every log line of every category, the MCP SDK's too, with the exception each was given, so a test can see
/// what of a failure reached a log.
/// </summary>
internal sealed class RecordingLogs : ILoggerProvider
{
    private readonly Lock _gate = new();
    private readonly List<LogEntry> _entries = [];

    /// <summary>The lines kept so far, in order.</summary>
    public IReadOnlyList<LogEntry> Entries
    {
        get
        {
            lock (_gate)
                return [.. _entries];
        }
    }

    /// <summary>A logger for this category that keeps its lines here.</summary>
    public ILogger CreateLogger(string categoryName) => new CategoryLogger(this, categoryName);

    /// <summary>Nothing is held to let go.</summary>
    public void Dispose()
    {
    }

    /// <summary>Keeps one line.</summary>
    private void Keep(LogEntry entry)
    {
        lock (_gate)
            _entries.Add(entry);
    }

    /// <summary>One category's logger, writing to the logs it came from.</summary>
    private sealed class CategoryLogger(RecordingLogs logs, string category) : ILogger
    {
        /// <summary>Keeps the line, its words, and the exception it was given.</summary>
        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            var entry = new LogEntry(category, logLevel, formatter(state, exception), exception);
            logs.Keep(entry);
        }

        /// <summary>Every level is kept.</summary>
        public bool IsEnabled(LogLevel logLevel) => true;

        /// <summary>No scope is kept.</summary>
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;
    }
}
