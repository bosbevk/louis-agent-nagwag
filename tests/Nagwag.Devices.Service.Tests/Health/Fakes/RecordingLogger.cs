using Microsoft.Extensions.Logging;

namespace Nagwag.Devices.Service.Tests.Health.Fakes;

/// <summary>A logger that keeps every line written to it, with its level, for a test to read.</summary>
internal sealed class RecordingLogger<TCategory> : ILogger<TCategory>
{
    private readonly Lock _gate = new();
    private readonly List<(LogLevel Level, string Text)> _lines = [];

    /// <summary>Every line written, in order.</summary>
    public IReadOnlyList<(LogLevel Level, string Text)> Lines
    {
        get
        {
            lock (_gate)
                return [.. _lines];
        }
    }

    /// <summary>Keeps the line as the logger would write it.</summary>
    public void Log<TState>(
        LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        lock (_gate)
            _lines.Add((logLevel, formatter(state, exception)));
    }

    /// <summary>Every level is kept.</summary>
    public bool IsEnabled(LogLevel logLevel) => true;

    /// <summary>A scope changes nothing here.</summary>
    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;
}
