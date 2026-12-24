using Microsoft.Extensions.Logging;

namespace Nagwag.Packs.Watch.Tests.Speaking.Voices;

/// <summary>
/// A log that keeps its lines as a person would read them, each with its level, so a test can see what reached it.
/// </summary>
internal sealed class KeptLog<TCategory> : ILogger<TCategory>
{
    private readonly Lock _gate = new();
    private readonly List<(LogLevel Level, string Text)> _lines = [];

    /// <summary>The lines kept so far, in order, as a copy.</summary>
    public IReadOnlyList<(LogLevel Level, string Text)> Lines
    {
        get
        {
            lock (_gate)
                return [.. _lines];
        }
    }

    /// <summary>Keeps the line's words, and those of an exception given with it.</summary>
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        lock (_gate)
            _lines.Add((logLevel, $"{formatter(state, exception)}{exception}"));
    }

    /// <summary>Every level is kept.</summary>
    public bool IsEnabled(LogLevel logLevel) => true;

    /// <summary>No scope is kept.</summary>
    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;
}
