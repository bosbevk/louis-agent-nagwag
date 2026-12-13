using Microsoft.Extensions.Logging;

namespace Nagwag.Devices.Service.Tests.Health.Fakes;

/// <summary>
/// A logger whose sink is gone: every line written to it throws, as a log whose stream broke would, and it counts how
/// many lines were tried.
/// </summary>
internal sealed class FailingLogger<TCategory> : ILogger<TCategory>
{
    private int _tries;

    /// <summary>How many lines were tried.</summary>
    public int Tries => Volatile.Read(ref _tries);

    /// <summary>Counts the line, then throws instead of writing it.</summary>
    public void Log<TState>(
        LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        Interlocked.Increment(ref _tries);
        throw new IOException("the log's stream is gone");
    }

    /// <summary>Every level is tried.</summary>
    public bool IsEnabled(LogLevel logLevel) => true;

    /// <summary>A scope changes nothing here.</summary>
    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;
}
