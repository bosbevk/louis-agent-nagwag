using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Noticing.Asking;
using Nagwag.Packs.Watch.Noticing.Logging;
using Nagwag.Packs.Watch.Tests.Speaking.Voices;

namespace Nagwag.Packs.Watch.Tests.Noticing.Logging;

/// <summary>
/// The listening on the computer's own clock and threads: neither an ask nor a log that blocks holds up whoever
/// listens, and none of it goes by without a word.
/// </summary>
[TestFixture]
public sealed class LoggedListeningTests
{
    /// <summary>The program's limits, made short enough for a test.</summary>
    private static readonly ListeningLimits Short = new(
        Every: TimeSpan.FromMilliseconds(20),
        Patience: TimeSpan.FromMilliseconds(50),
        Silence: TimeSpan.FromMilliseconds(300),
        Gap: TimeSpan.FromSeconds(30),
        RadarQuiet: TimeSpan.FromSeconds(10),
        Together: TimeSpan.FromSeconds(3));

    /// <summary>How long a test waits for what has to come.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>
    /// The first ask blocks its thread and takes no notice of being given up. The start doesn't wait for it, the asking
    /// goes on beside it, and the next answer is heard.
    /// </summary>
    [Test]
    public async Task AnAskThatBlocksItsThread_HoldsNothingUp()
    {
        using var held = new ManualResetEventSlim();
        var asks = 0;
        var log = new KeptLog<LoggedListening>();
        var starting = Task.Run(() => LoggedListening.Start(_ =>
        {
            if (Interlocked.Increment(ref asks) == 1) held.Wait(Patience * 2);
            return Task.FromResult(new PresenceAnswer(MotionSensor: true, Radar: false));
        }, NothingToClose, log, Short));

        try
        {
            await using var listening = await starting.WaitAsync(Patience);
            await UntilAsync(() => log.Lines.Any(line => line.Text.StartsWith("The Eye noticed something at ")));

            Assert.That(held.IsSet, Is.False, "the first ask still hangs");
        }
        finally
        {
            held.Set();
        }
    }

    /// <summary>
    /// The end comes well within the three seconds a chat may take to close, while an ask blocks its thread, and while
    /// the log does.
    /// </summary>
    [Test]
    public async Task TheEnd_WaitsForNothingThatHangs([Values] bool isTheLog)
    {
        using var held = new ManualResetEventSlim();
        using var hangs = new ManualResetEventSlim();
        var log = new HeldLog(() => Hang(held, hangs));
        var starting = Task.Run(() => LoggedListening.Start(_ =>
        {
            if (!isTheLog) Hang(held, hangs);
            return Task.FromResult(new PresenceAnswer(MotionSensor: true, Radar: false));
        }, NothingToClose, log, Short));

        try
        {
            var listening = await starting.WaitAsync(Patience);
            await UntilAsync(() => hangs.IsSet);
            var began = Stopwatch.GetTimestamp();

            await listening.DisposeAsync().AsTask().WaitAsync(Patience);

            Assert.That(Stopwatch.GetElapsedTime(began), Is.LessThan(TimeSpan.FromSeconds(3)));
        }
        finally
        {
            held.Set();
        }
    }

    /// <summary>
    /// The first answer is there as it is asked for, and whoever is told of it, as a log on a disk that hangs, doesn't
    /// come back. The start still does.
    /// </summary>
    [Test]
    public async Task TheStart_ComesBack_WhileTheFirstNoticeHangs()
    {
        using var held = new ManualResetEventSlim();
        var starting = Task.Run(() => MovementListener.Start(
            _ => Task.FromResult(new PresenceAnswer(MotionSensor: true, Radar: false)),
            _ => held.Wait(Patience * 2), _ => { }, Short, TimeProvider.System));

        try
        {
            var first = await Task.WhenAny(starting, Task.Delay(Patience));

            Assert.That(first, Is.SameAs(starting), "the start came back while the first notice still hangs");
        }
        finally
        {
            held.Set();
            await (await starting).DisposeAsync();
        }
    }

    /// <summary>
    /// A program with no address to ask listens to nobody, and its log says that there is no reading.
    /// </summary>
    [Test]
    public async Task WithNoAddress_TheLogSaysThereIsNoReading()
    {
        var log = new KeptLog<LoggedListening>();
        await using var sensors = new EyeSensorReader(address: null, Short.Patience);

        await using var listening = LoggedListening.Start(sensors.ReadAsync, NothingToClose, log, Short);
        await UntilAsync(() => log.Lines.Count > 0);

        Assert.That(log.Lines[0].Text, Does.StartWith("No reading of the motion sensor and the radar since "));
    }

    /// <summary>What was asked over is closed at the end, and only once.</summary>
    [Test]
    public async Task TheEnd_ClosesWhatWasAskedOver()
    {
        var closed = 0;
        var listening = LoggedListening.Start(_ => Task.FromResult(PresenceAnswer.Nothing), () =>
        {
            Interlocked.Increment(ref closed);
            return ValueTask.CompletedTask;
        }, new KeptLog<LoggedListening>(), Short);

        await listening.DisposeAsync();

        Assert.That(closed, Is.EqualTo(1));
    }

    /// <summary>Says that it hangs, and hangs until the test lets it go.</summary>
    private static void Hang(ManualResetEventSlim held, ManualResetEventSlim hangs)
    {
        hangs.Set();
        held.Wait(Patience * 2);
    }

    /// <summary>There is no connection to close.</summary>
    private static ValueTask NothingToClose() => ValueTask.CompletedTask;

    /// <summary>Waits until this holds, and fails when it never does.</summary>
    private static async Task UntilAsync(Func<bool> holds)
    {
        using var over = new CancellationTokenSource(Patience);
        while (!holds())
        {
            if (over.IsCancellationRequested) Assert.Fail($"It never came in {Patience}.");
            await Task.Delay(TimeSpan.FromMilliseconds(5), CancellationToken.None);
        }
    }

    /// <summary>A log on which every line does this.</summary>
    private sealed class HeldLog(Action onLine) : ILogger
    {
        /// <summary>Does what the test wants done with a line.</summary>
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) => onLine();

        /// <summary>Every level is written.</summary>
        public bool IsEnabled(LogLevel logLevel) => true;

        /// <summary>No scope is kept.</summary>
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;
    }
}
