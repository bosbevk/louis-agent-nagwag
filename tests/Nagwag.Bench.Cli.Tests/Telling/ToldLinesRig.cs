using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Bench.Cli.Telling;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Telling;
using Nagwag.Packs.Watch.Telling.Kinds;

namespace Nagwag.Bench.Cli.Tests.Telling;

/// <summary>The chat's own lines with a pretend screen, a kept log and a clock the test moves.</summary>
internal sealed class ToldLinesRig : IAsyncDisposable
{
    /// <summary>How long a test waits in real time for what should come at once.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    private readonly KeptLines _log = new();

    /// <summary>Lines that run already, at six in the evening.</summary>
    public ToldLinesRig(NoticingSensors sensors = NoticingSensors.MotionSensor | NoticingSensors.Radar,
        FakeTimeProvider? clock = null, bool awaitsPhotos = false)
    {
        Clock = clock ?? new FakeTimeProvider(Began);
        Told = new ToldLines(LineLimits.Default, Screen.Show, sensors, Clock, _log)
        {
            IsAwake = awaitsPhotos,
            AwaitsPhotos = awaitsPhotos
        };
    }

    /// <summary>When every test begins.</summary>
    public static DateTimeOffset Began { get; } = new(2027, 1, 10, 18, 0, 0, TimeSpan.Zero);

    public FakeTimeProvider Clock { get; }
    public PretendScreen Screen { get; } = new();
    public ToldLines Told { get; }

    /// <summary>The lines of the log.</summary>
    public IReadOnlyList<string> Log => [.. _log.Lines];

    /// <summary>Hands in news that happened now, of a movement of its own unless one is given.</summary>
    public News.Walk Tell(EyeNews kind, News.Walk? walk = null)
    {
        var movement = walk ?? new News.Walk(Clock.GetUtcNow());
        Told.Tell(new News(kind, Clock.GetUtcNow(), movement));
        return movement;
    }

    /// <summary>Lets this many seconds pass.</summary>
    public void Pass(double seconds) => Clock.Advance(TimeSpan.FromSeconds(seconds));

    /// <summary>Waits until exactly these texts are on the screen, in this order.</summary>
    public async Task UntilSaidAsync(params string[] texts)
    {
        await WaitAsync(() => Screen.Texts.SequenceEqual(texts));
        Assert.That(Screen.Texts, Is.EqualTo(texts));
    }

    /// <summary>Waits until the screen, drawn 80 wide, reads like this.</summary>
    public async Task UntilDrawnAsync(string rows)
    {
        await WaitAsync(() => Screen.Draw(80) == rows);
        Assert.That(Screen.Draw(80), Is.EqualTo(rows));
    }

    /// <summary>Waits until the log has this many lines.</summary>
    public async Task UntilLoggedAsync(int lines)
    {
        await WaitAsync(() => _log.Lines.Count >= lines);
        Assert.That(_log.Lines, Has.Count.EqualTo(lines));
    }

    /// <summary>Lets it go, and the screen too, or a blocked thread would outlive the test.</summary>
    public async ValueTask DisposeAsync()
    {
        Screen.Unblock();
        await Told.DisposeAsync();
    }

    /// <summary>Waits until this holds, or the patience is over.</summary>
    private static async Task WaitAsync(Func<bool> holds)
    {
        using var over = new CancellationTokenSource(Patience);
        while (!holds() && !over.IsCancellationRequested)
            await Task.Delay(TimeSpan.FromMilliseconds(5), CancellationToken.None);
    }

    /// <summary>A log that keeps its lines.</summary>
    private sealed class KeptLines : ILogger
    {
        public ConcurrentQueue<string> Lines { get; } = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            Lines.Enqueue($"{logLevel}: {formatter(state, exception)}{exception?.Message}");
    }
}
