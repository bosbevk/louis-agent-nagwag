using Microsoft.Extensions.Logging;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Line;

/// <summary>A log that keeps each line it is given.</summary>
internal sealed class KeptLog : ILogger
{
    private readonly List<string> _lines = [];

    public IReadOnlyList<string> Lines => [.. _lines];

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter) => _lines.Add(formatter(state, exception));
}
