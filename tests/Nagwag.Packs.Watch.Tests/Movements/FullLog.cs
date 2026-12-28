using Microsoft.Extensions.Logging;

namespace Nagwag.Packs.Watch.Tests.Movements;

/// <summary>A log on a disk with no room left: every line throws.</summary>
internal sealed class FullLog : ILogger
{
    /// <summary>There is no room for it.</summary>
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter) => throw new IOException("There is no space left.");

    /// <summary>It would take every level.</summary>
    public bool IsEnabled(LogLevel logLevel) => true;

    /// <summary>No scope is kept.</summary>
    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;
}
