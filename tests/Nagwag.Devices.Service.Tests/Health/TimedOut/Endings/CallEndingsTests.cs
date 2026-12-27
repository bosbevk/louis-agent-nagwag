using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Logging;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Service.Diagnostics;
using Nagwag.Devices.Service.Health.Failures;
using Nagwag.Devices.Service.Health.TimedOut;
using Nagwag.Devices.Service.Messages.TimedOut;
using Nagwag.Devices.Service.Messages.TimedOut.Holes;
using Nagwag.Devices.Service.Tests.Clocks;
using Nagwag.Devices.Service.Tests.Health.Fakes;
using static Nagwag.Devices.Service.Health.TimedOut.CallerRelease;

namespace Nagwag.Devices.Service.Tests.Health.TimedOut.Endings;

/// <summary>
/// However a call ends around its deadline, the log tells whether it missed it: a call that did has one line for that
/// and one for its end, and any other call has none.
/// </summary>
/// <remarks>
/// A deadline is two timers, the one that ends the driver's token and the one the caller's watch waits by, and a real
/// clock fires them in either order. Each test fires them itself.
/// </remarks>
// An instance for each test: a call runs on a thread of its own, which can begin after its test has ended.
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public class CallEndingsTests
{
    /// <summary>The timer that ends the driver's token, the first a call makes.</summary>
    private const int TokensTimer = 0;

    /// <summary>The timer the caller's watch waits by, the second a call makes.</summary>
    private const int WatchsTimer = 1;

    /// <summary>The deadline every call is given, which comes when the test fires it.</summary>
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(1);

    /// <summary>How long a test waits, in real time, for what happens off its own thread.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>The parts a presence read is for.</summary>
    private static readonly DevicePart[] Presence = [DevicePart.Radar, DevicePart.HeatSensor];

    /// <summary>What a driver can throw of its own, each by its case's name.</summary>
    private static readonly TestCaseData<Exception>[] OwnFailures =
    [
        new(new TimeoutException()) { TestName = "{m}(its own timeout)" },
        new(new DriverTimedOutException([DevicePart.Radar], Deadline)) { TestName = "{m}(its own late call)" },
        new(new IOException()) { TestName = "{m}(its own error)" }
    ];

    // A driver deaf to its token, which ends its call when and how the test says.
    private readonly TaskCompletionSource<int> _driver = new(TaskCreationOptions.RunContinuationsAsynchronously);

    // The token the driver was given, by which a test sees its call has ended.
    private readonly TaskCompletionSource<CancellationToken> _token =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly HandFiredClock _clock = new();
    private readonly RecordingLogger<OverdueCalls> _log = new();

    /// <summary>
    /// A driver that gives up as its token ends timed out, and says so with the same two lines, whether it gave up just
    /// before its caller's watch saw the deadline or just after.
    /// </summary>
    [Test]
    public async Task ADriverThatGivesUpAtItsDeadline_IsLoggedAsMissed_AndAsEnded(
        [Values] CallerRelease release, [Values] bool givesUpFirst)
    {
        var running = RunAsync(GiveUpWithAsync, release, CancellationToken.None);

        _clock.Fire(givesUpFirst ? TokensTimer : WatchsTimer);
        var told = await FailureOfAsync(running);
        _clock.Fire(givesUpFirst ? WatchsTimer : TokensTimer);
        await UntilTheCallIsLetGoAsync();

        Assert.Multiple(() =>
        {
            Assert.That(told, Is.TypeOf<DriverTimedOutException>());
            Assert.That(_log.Lines, Is.EqualTo(new[] { MissedLine(), FinishedLine() }));
        });
    }

    /// <summary>
    /// Whether a call was late is judged once, so a caller who cancels after the log has said it missed its deadline,
    /// and before it has heard anything itself, is still told it timed out.
    /// </summary>
    [Test]
    public async Task ACallerWhoCancels_OnceTheLogSaidTheCallWasLate_StillHearsThatItTimedOut(
        [Values] bool givesUpFirst)
    {
        using var caller = new CancellationTokenSource();
        var thread = new HeldCallerContext();
        var running = thread.Call(() => RunAsync(GiveUpWithAsync, WhenTheCallEnds, caller.Token));

        _clock.Fire(givesUpFirst ? TokensTimer : WatchsTimer);
        await thread.SentBack.WaitAsync(Patience);
        await UntilAsync(() => _log.Lines.Count > 0, "The log never said that the call was late.");
        await caller.CancelAsync();
        thread.RunQueued();
        var told = await FailureOfAsync(running);
        await UntilTheCallIsLetGoAsync();

        Assert.Multiple(() =>
        {
            Assert.That(told, Is.TypeOf<DriverTimedOutException>());
            Assert.That(_log.Lines, Is.EqualTo(new[] { MissedLine(), FinishedLine() }));
        });
    }

    /// <summary>
    /// A caller who cancelled missed no deadline, though the driver gives up only as the deadline's own token has ended
    /// too, so it hears its cancellation and the log says nothing.
    /// </summary>
    [Test]
    public async Task ACallerWhoCancelled_WhoseDriverGivesUp_LeavesNoLine(
        [Values] CallerRelease release, [Values] bool deadlineCame)
    {
        using var caller = new CancellationTokenSource();
        var running = RunAsync(_ => _driver.Task, release, caller.Token);

        await caller.CancelAsync();
        if (deadlineCame)
            _clock.Fire(TokensTimer);
        _driver.SetCanceled(CancellationToken.None);
        var told = await FailureOfAsync(running);
        await UntilTheCallIsLetGoAsync();

        Assert.Multiple(() =>
        {
            Assert.That(told, Is.InstanceOf<OperationCanceledException>());
            Assert.That(_log.Lines, Is.Empty);
        });
    }

    /// <summary>
    /// A driver deaf to its caller's cancellation still runs at the deadline and fences its parts, so that call is
    /// logged as missed and as ended, whichever way its caller was let go.
    /// </summary>
    [TestCase(OnCancellation, typeof(TaskCanceledException))]
    [TestCase(WhenTheCallEnds, typeof(DriverTimedOutException))]
    public async Task ACallerWhoCancelled_WhoseDriverRunsPastTheDeadline_LeavesBothLines(
        CallerRelease release, Type heard)
    {
        using var caller = new CancellationTokenSource();
        var running = RunAsync(_ => _driver.Task, release, caller.Token);

        await caller.CancelAsync();
        _clock.Fire(TokensTimer);
        _clock.Fire(WatchsTimer);
        var told = await FailureOfAsync(running);
        _driver.SetResult(1);
        await UntilTheCallIsLetGoAsync();

        Assert.Multiple(() =>
        {
            Assert.That(told, Is.TypeOf(heard));
            Assert.That(_log.Lines, Is.EqualTo(new[] { MissedLine(), FinishedLine() }));
        });
    }

    /// <summary>A driver that cancels itself before its deadline didn't miss it, and nobody asked it to stop.</summary>
    [Test]
    public async Task ADriverThatCancelsItselfInTime_LeavesNoLine()
    {
        var running = RunAsync(_ => _driver.Task, OnCancellation, CancellationToken.None);

        _driver.SetCanceled(CancellationToken.None);
        var told = await FailureOfAsync(running);
        await UntilTheCallIsLetGoAsync();

        Assert.Multiple(() =>
        {
            Assert.That(told, Is.InstanceOf<OperationCanceledException>());
            Assert.That(_log.Lines, Is.Empty);
        });
    }

    /// <summary>An answer that comes after the driver's token ends, but before the watch does, counts.</summary>
    [Test]
    public async Task AnAnswerJustBeforeTheWatch_StillCounts_AndLeavesNoLine()
    {
        var running = RunAsync(_ => _driver.Task, OnCancellation, CancellationToken.None);

        _clock.Fire(TokensTimer);
        _driver.SetResult(42);
        var told = await FailureOfAsync(running);
        await UntilTheCallIsLetGoAsync();

        Assert.Multiple(() =>
        {
            Assert.That(told, Is.Null);
            Assert.That(_log.Lines, Is.Empty);
        });
    }

    /// <summary>
    /// What a driver throws of its own just before the watch lets its caller go reaches the caller as it is, a timeout
    /// too, and isn't logged as a missed deadline.
    /// </summary>
    [TestCaseSource(nameof(OwnFailures))]
    public async Task ADriversOwnFailureJustBeforeTheWatch_ComesBackAsItself_AndLeavesNoLine(Exception own)
    {
        var running = RunAsync(_ => _driver.Task, OnCancellation, CancellationToken.None);

        _clock.Fire(TokensTimer);
        _driver.SetException(own);
        var told = await FailureOfAsync(running);
        await UntilTheCallIsLetGoAsync();

        Assert.Multiple(() =>
        {
            Assert.That(told, Is.SameAs(own));
            Assert.That(_log.Lines, Is.Empty);
        });
    }

    /// <summary>
    /// What a driver throws of its own just after the watch let its caller go is a late end: the call is logged as
    /// missed, and as ended in that failure.
    /// </summary>
    [TestCaseSource(nameof(OwnFailures))]
    public async Task ADriversOwnFailureJustAfterTheWatch_IsLoggedAsMissed_AndAsEndedInFailure(Exception own)
    {
        var running = RunAsync(_ => _driver.Task, OnCancellation, CancellationToken.None);

        _clock.Fire(WatchsTimer);
        var told = await FailureOfAsync(running);
        _driver.SetException(own);
        await UntilTheCallIsLetGoAsync();

        Assert.Multiple(() =>
        {
            Assert.That(told, Is.TypeOf<DriverTimedOutException>().And.Not.SameAs(own));
            Assert.That(_log.Lines, Is.EqualTo(new[] { MissedLine(), FailedLine(own) }));
        });
    }

    /// <summary>Runs one presence read, on the test's own clock and log.</summary>
    private Task<int> RunAsync(
        Func<CancellationToken, Task<int>> call, CallerRelease release, CancellationToken cancellationToken)
    {
        return new OverdueCalls(_clock, _log).RunAsync(Presence, KeepTokenAsync, Deadline, release, cancellationToken);

        Task<int> KeepTokenAsync(CancellationToken given)
        {
            // The handle is made while the call runs, so asking for it later never meets the source being let go.
            _ = given.WaitHandle;
            _token.SetResult(given);
            return call(given);
        }
    }

    /// <summary>A driver that works until its token ends, and then gives up.</summary>
    private static async Task<int> GiveUpWithAsync(CancellationToken cancellationToken)
    {
        await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        return 1;
    }

    /// <summary>
    /// Waits until the call has let go of the driver's token, the last thing it does, so every line it writes is there.
    /// </summary>
    private async Task UntilTheCallIsLetGoAsync()
    {
        var token = await _token.Task.WaitAsync(Patience).ConfigureAwait(false);
        await UntilAsync(() => IsLetGo(token), "The call never let go of the driver's token.").ConfigureAwait(false);
    }

    /// <summary>Waits, in real time, until this has happened, and fails with these words when it never does.</summary>
    private static async Task UntilAsync(Func<bool> happened, string never)
    {
        using var patience = new CancellationTokenSource(Patience);
        while (!happened())
        {
            if (patience.IsCancellationRequested)
                Assert.Fail(never);
            await Task.Delay(TimeSpan.FromMilliseconds(5), CancellationToken.None).ConfigureAwait(false);
        }
    }

    /// <summary>Whether the source behind this token was let go, which only its wait handle tells.</summary>
    private static bool IsLetGo(CancellationToken token)
    {
        try
        {
            _ = token.WaitHandle;
            return false;
        }
        catch (ObjectDisposedException)
        {
            return true;
        }
    }

    /// <summary>What the call failed with, waited for in real time, or nothing when it answered.</summary>
    private static async Task<Exception?> FailureOfAsync(Task call)
    {
        try
        {
            await call.WaitAsync(Patience);
            return null;
        }
        catch (Exception failure)
        {
            return failure;
        }
    }

    /// <summary>The line of a call that missed its deadline.</summary>
    private static (LogLevel Level, string Text) MissedLine()
    {
        var timedOut = new CallTimedOutHoles("radar, heat_sensor", Deadline);
        return (LogLevel.Warning, MessageText.Format(TimedOutMessage.CallTimedOut, timedOut));
    }

    /// <summary>The line of a late call that ended without a failure of its own.</summary>
    private static (LogLevel Level, string Text) FinishedLine()
    {
        var finished = new OverdueCallFinishedHoles("radar, heat_sensor");
        return (LogLevel.Information, MessageText.Format(TimedOutMessage.OverdueCallFinished, finished));
    }

    /// <summary>The line of a late call that ended in this failure.</summary>
    private static (LogLevel Level, string Text) FailedLine(Exception own)
    {
        var failed = new OverdueCallFailedHoles("radar, heat_sensor", DiagnosticText.From(own));
        return (LogLevel.Warning, MessageText.Format(TimedOutMessage.OverdueCallFailed, failed));
    }
}
