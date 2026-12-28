using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace Nagwag.Devices.Service.IntegrationTests.WatchPack.Noticing;

/// <summary>A log that keeps the words of its lines, and can be waited for.</summary>
internal sealed class LineLog : ILogger
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private readonly ConcurrentQueue<string> _lines = new();

    /// <summary>The lines so far, in order.</summary>
    public IReadOnlyList<string> Lines => [.. _lines];

    /// <summary>Waits for a line that starts so, and fails when none comes.</summary>
    public async Task WaitForAsync(string start)
    {
        using var over = new CancellationTokenSource(Patience);
        while (!Lines.Any(line => line.StartsWith(start, StringComparison.Ordinal)))
        {
            if (over.IsCancellationRequested)
                Assert.Fail($"No line starts with \"{start}\" in:\n{string.Join('\n', Lines)}");
            await Task.Delay(TimeSpan.FromMilliseconds(10), CancellationToken.None);
        }
    }

    /// <summary>Keeps the line's words.</summary>
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter) => _lines.Enqueue(formatter(state, exception));

    /// <summary>Every level is kept.</summary>
    public bool IsEnabled(LogLevel logLevel) => true;

    /// <summary>No scope is kept.</summary>
    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;
}
