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

namespace Nagwag.Devices.Service.Tests.Health.TimedOut;

/// <summary>
/// A call with a deadline lets its caller go at the deadline, and not a tick before, whatever its driver does; while
/// the call still runs past it, a call for any of its parts is refused without reaching the driver, and once it ends,
/// calls reach the driver again, wherever the time of day jumps meanwhile. Each overdue call is logged once at its
/// deadline and once at its end.
/// </summary>
// An instance for each test: a held call reads the hold only when it runs, which can be after its test has ended.
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public class OverdueCallsTests
{
    /// <summary>The deadline every test's call is given.</summary>
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(1);

    /// <summary>The smallest step the clock can take.</summary>
    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);

    /// <summary>How far the time of day jumps when a device's clock is set right, well past any deadline.</summary>
    private static readonly TimeSpan Jump = TimeSpan.FromHours(1);

    /// <summary>How long a test waits, in real time, for what happens off its own thread.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>A short real wait, in which a caller no longer held would have been let go.</summary>
    private static readonly TimeSpan Moment = TimeSpan.FromMilliseconds(200);

    /// <summary>The parts a presence read is for.</summary>
    private static readonly DevicePart[] Presence = [DevicePart.Radar, DevicePart.HeatSensor];

    private SteppedClock _clock = null!;
    private RecordingLogger<OverdueCalls> _log = null!;
    private OverdueCalls _overdue = null!;
    private DriverHold _hold = null!;

    /// <summary>Calls on a clock that moves only when the test moves it, their log kept, and a driver's gate.</summary>
    [SetUp]
    public void SetUp()
    {
        _clock = new SteppedClock();
        _log = new RecordingLogger<OverdueCalls>();
        _overdue = new OverdueCalls(_clock, _log);
        _hold = new DriverHold();
    }

    /// <summary>Lets go of any call a test left held, so no thread stays blocked.</summary>
    [TearDown]
    public void TearDown() => _hold.LetGo();

    /// <summary>A call that answers within the deadline gives back its answer, and nothing is logged.</summary>
    [Test]
    public async Task AnAnswerWithinTheDeadline_ComesBack()
    {
        var answer = await _overdue.RunAsync(Presence, _ => Task.FromResult(42), Deadline, OnCancellation,
            CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(answer, Is.EqualTo(42));
            Assert.That(_log.Lines, Is.Empty);
        });
    }

    /// <summary>
    /// A hung call that ignores its token lets its caller go at the deadline and not a tick before, naming its parts,
    /// and its token is cancelled at the deadline.
    /// </summary>
    [Test]
    public async Task AHungCall_LetsItsCallerGoAtTheDeadline_NotATickBefore()
    {
        var token = new TaskCompletionSource<CancellationToken>();
        var timedOut = new CallTimedOutHoles("radar, heat_sensor", Deadline);
        _hold.Hold();

        var running = _overdue.RunAsync(Presence, given =>
        {
            token.SetResult(given);
            return HeldAnswerAsync();
        }, Deadline, OnCancellation, CancellationToken.None);
        _clock.Advance(Deadline - Tick);
        await Task.Delay(Moment);
        var stillWaiting = !running.IsCompleted;
        _clock.Advance(Tick);
        var thrown = await FailureOfAsync(running);
        var given = await token.Task.WaitAsync(Patience);

        Assert.Multiple(() =>
        {
            Assert.That(stillWaiting, Is.True);
            Assert.That(thrown, Is.TypeOf<DriverTimedOutException>());
            Assert.That((thrown as DriverTimedOutException)?.Parts, Is.EqualTo(Presence));
            Assert.That(thrown?.Message, Is.EqualTo(MessageText.Format(TimedOutMessage.CallTimedOut, timedOut)));
            Assert.That(given.IsCancellationRequested, Is.True);
        });
    }

    /// <summary>
    /// While a call runs past its deadline, a call for any one of its parts is refused without reaching the driver,
    /// and a call for another part still runs.
    /// </summary>
    [Test]
    public async Task WhileOverdue_ACallForOneOfItsParts_IsRefused_AndAnotherPartRuns()
    {
        var refused = new CallRefusedWhileOverdueHoles("heat_sensor");
        await OverdueCallAsync();
        var reached = _hold.Reached;

        var refusal = await FailureOfAsync(_overdue.RunAsync([DevicePart.HeatSensor], _ => HeldAnswerAsync(), Deadline,
            OnCancellation, CancellationToken.None));
        var other = await _overdue.RunAsync([DevicePart.ThermalSensor], _ => Task.FromResult(7), Deadline,
            OnCancellation, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(refusal, Is.TypeOf<DriverTimedOutException>());
            Assert.That(refusal?.Message,
                Is.EqualTo(MessageText.Format(TimedOutMessage.CallRefusedWhileOverdue, refused)));
            Assert.That(_hold.Reached, Is.EqualTo(reached));
            Assert.That(other, Is.EqualTo(7));
        });
    }

    /// <summary>
    /// A call still within its deadline fences nothing: a second call for its parts reaches the driver.
    /// </summary>
    [Test]
    public async Task ACallStillWithinItsDeadline_FencesNothing()
    {
        _hold.Hold();
        _ = _overdue.RunAsync(Presence, _ => HeldAnswerAsync(), Deadline, OnCancellation, CancellationToken.None);
        _clock.Advance(Deadline - Tick);

        var second = await _overdue.RunAsync(Presence, _ => Task.FromResult(3), Deadline, OnCancellation,
            CancellationToken.None);

        Assert.That(second, Is.EqualTo(3));
    }

    /// <summary>
    /// The time of day jumping forward past the deadline, with no time passing, fences nothing: a call still within
    /// its deadline lets a second call for its parts reach the driver.
    /// </summary>
    [Test]
    public async Task TheTimeOfDayJumpingForward_FencesNoCallStillWithinItsDeadline()
    {
        var reached = false;
        _hold.Hold();
        _ = _overdue.RunAsync(Presence, _ => HeldAnswerAsync(), Deadline, OnCancellation, CancellationToken.None);

        _clock.Jump(Jump);
        var refusal = await FailureOfAsync(_overdue.RunAsync(Presence, _ => Task.FromResult(reached = true), Deadline,
            OnCancellation, CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(refusal, Is.Null, "The call within its deadline was counted as overdue.");
            Assert.That(reached, Is.True);
        });
    }

    /// <summary>
    /// The time of day jumping back to before the deadline lets nothing past an overdue call: a call for its parts is
    /// still refused without reaching the driver.
    /// </summary>
    [Test]
    public async Task TheTimeOfDayJumpingBack_KeepsAnOverdueCallsPartsFenced()
    {
        var reached = false;
        var refused = new CallRefusedWhileOverdueHoles("radar, heat_sensor");
        await OverdueCallAsync();

        _clock.Jump(-Jump);
        var refusal = await FailureOfAsync(_overdue.RunAsync(Presence, _ => Task.FromResult(reached = true), Deadline,
            OnCancellation, CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(reached, Is.False, "The driver was reached while its overdue call still ran.");
            Assert.That(refusal?.Message,
                Is.EqualTo(MessageText.Format(TimedOutMessage.CallRefusedWhileOverdue, refused)));
        });
    }

    /// <summary>
    /// A caller let go by a timer that fired a tick early, by the steady time, leaves no gap behind it, whichever way
    /// it waits: a call for the parts is refused at once without reaching the driver.
    /// </summary>
    [TestCase(OnCancellation)]
    [TestCase(WhenTheCallEnds)]
    public async Task ACallerLetGoByAnEarlyTimer_LeavesTheCallsPartsFenced(CallerRelease release)
    {
        var reached = false;
        var refused = new CallRefusedWhileOverdueHoles("radar, heat_sensor");
        _hold.Hold();
        var running = _overdue.RunAsync(Presence, _ => HeldAnswerAsync(), Deadline, release, CancellationToken.None);

        _clock.Drift(-Tick);
        _clock.Advance(Deadline);
        var letGo = await FailureOfAsync(running);
        var refusal = await FailureOfAsync(_overdue.RunAsync(Presence, _ => Task.FromResult(reached = true), Deadline,
            release, CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(letGo, Is.TypeOf<DriverTimedOutException>());
            Assert.That(reached, Is.False,
                "The driver was reached while the call its caller was let go from still ran.");
            Assert.That(refusal?.Message,
                Is.EqualTo(MessageText.Format(TimedOutMessage.CallRefusedWhileOverdue, refused)));
        });
    }

    /// <summary>
    /// A timer that hasn't fired yet, though the deadline has passed on the steady time, holds nothing open: the first
    /// caller still waits, and a call for the parts is refused without reaching the driver.
    /// </summary>
    [Test]
    public async Task ATimerThatFiresLate_StillFencesAtTheDeadline()
    {
        var reached = false;
        var refused = new CallRefusedWhileOverdueHoles("radar, heat_sensor");
        _hold.Hold();
        var running = _overdue.RunAsync(Presence, _ => HeldAnswerAsync(), Deadline, OnCancellation,
            CancellationToken.None);

        _clock.Drift(Deadline);
        var refusal = await FailureOfAsync(_overdue.RunAsync(Presence, _ => Task.FromResult(reached = true), Deadline,
            OnCancellation, CancellationToken.None));
        var stillWaiting = !running.IsCompleted;

        Assert.Multiple(() =>
        {
            Assert.That(stillWaiting, Is.True, "The first caller was let go, so its timer wasn't late.");
            Assert.That(reached, Is.False, "The driver was reached past the first call's deadline.");
            Assert.That(refusal?.Message,
                Is.EqualTo(MessageText.Format(TimedOutMessage.CallRefusedWhileOverdue, refused)));
        });
    }

    /// <summary>Once the overdue call ends, the next call for its parts reaches the driver again.</summary>
    [Test]
    public async Task OnceTheOverdueCallEnds_TheNextCallReachesTheDriver()
    {
        await OverdueCallAsync();

        _hold.LetGo();
        await UntilAsync(() => _log.Lines.Count == 2, "The overdue call's end");
        var next = await _overdue.RunAsync(Presence, _ => Task.FromResult(5), Deadline, OnCancellation,
            CancellationToken.None);

        Assert.That(next, Is.EqualTo(5));
    }

    /// <summary>A driver that blocks the thread that called it still lets its caller go at the deadline.</summary>
    [Test]
    public async Task ADriverThatBlocksItsCallersThread_StillLetsTheCallerGo()
    {
        _hold.Hold(blockingTheThread: true);

        var calling = Task.Factory.StartNew(() =>
                _overdue.RunAsync(Presence, _ => HeldAnswerAsync(), Deadline, OnCancellation, CancellationToken.None),
            CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        var handedBack = await Task.WhenAny(calling, Task.Delay(Patience)) == calling;
        // The driver must be blocking its thread as the deadline comes, so the clock moves only once it is there.
        await UntilAsync(() => _hold.Reached == 1, "The call reaching the driver");
        _clock.Advance(Deadline);
        var thrown = handedBack ? await FailureOfAsync(calling.Result) : null;

        Assert.Multiple(() =>
        {
            Assert.That(handedBack, Is.True, "The call held its caller's thread.");
            Assert.That(thrown, Is.TypeOf<DriverTimedOutException>());
        });
    }

    /// <summary>
    /// The caller's cancellation ends its wait at once, though the driver ignores its token, and the call, still
    /// running at its deadline, fences its parts anyway.
    /// </summary>
    [Test]
    public async Task TheCallersCancellation_EndsItsWaitAtOnce_AndTheCallStillFences()
    {
        _hold.Hold();
        using var caller = new CancellationTokenSource();
        var running = _overdue.RunAsync(Presence, _ => HeldAnswerAsync(), Deadline, OnCancellation, caller.Token);

        await caller.CancelAsync();
        var cancelled = await FailureOfAsync(running);
        _clock.Advance(Deadline);
        var refusal = await FailureOfAsync(_overdue.RunAsync(Presence, _ => Task.FromResult(1), Deadline,
            OnCancellation, CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(cancelled, Is.InstanceOf<OperationCanceledException>());
            Assert.That(refusal, Is.TypeOf<DriverTimedOutException>());
        });
    }

    /// <summary>
    /// A caller held to the call's end who cancels waits on while the driver, deaf to its token, is still in the
    /// call, and is given the driver's answer once it comes.
    /// </summary>
    [Test]
    public async Task ACallHeldToItsEnd_WaitsOutItsCallersCancellation_UntilTheDriverAnswers()
    {
        _hold.Hold();
        using var caller = new CancellationTokenSource();
        var running = _overdue.RunAsync(Presence, _ => HeldAnswerAsync(), Deadline, WhenTheCallEnds, caller.Token);
        await UntilAsync(() => _hold.Reached == 1, "The call reaching the driver");

        await caller.CancelAsync();
        await Task.Delay(Moment);
        var stillWaiting = !running.IsCompleted;
        _hold.LetGo();
        var answer = await running.WaitAsync(Patience);

        Assert.Multiple(() =>
        {
            Assert.That(stillWaiting, Is.True, "The caller was let go before the driver's call ended.");
            Assert.That(answer, Is.EqualTo(1));
        });
    }

    /// <summary>A caller held to the call's end still passes its cancellation on to the driver at once.</summary>
    [Test]
    public async Task ACallHeldToItsEnd_PassesItsCallersCancellationOnToTheDriver()
    {
        var token = new TaskCompletionSource<CancellationToken>();
        _hold.Hold();
        using var caller = new CancellationTokenSource();
        _ = _overdue.RunAsync(Presence, given =>
        {
            token.SetResult(given);
            return HeldAnswerAsync();
        }, Deadline, WhenTheCallEnds, caller.Token);
        var given = await token.Task.WaitAsync(Patience);
        var beforeTheCancellation = given.IsCancellationRequested;

        await caller.CancelAsync();

        Assert.Multiple(() =>
        {
            Assert.That(beforeTheCancellation, Is.False);
            Assert.That(given.IsCancellationRequested, Is.True);
        });
    }

    /// <summary>
    /// A caller held to the call's end, whose driver ignores the cancellation, is let go at the deadline and not a
    /// tick before, as a driver timed out.
    /// </summary>
    [Test]
    public async Task ACallHeldToItsEnd_WhoseDriverIgnoresTheCancellation_IsLetGoAtTheDeadline_NotATickBefore()
    {
        _hold.Hold();
        using var caller = new CancellationTokenSource();
        var running = _overdue.RunAsync(Presence, _ => HeldAnswerAsync(), Deadline, WhenTheCallEnds, caller.Token);
        await UntilAsync(() => _hold.Reached == 1, "The call reaching the driver");

        await caller.CancelAsync();
        _clock.Advance(Deadline - Tick);
        await Task.Delay(Moment);
        var stillWaiting = !running.IsCompleted;
        _clock.Advance(Tick);
        var thrown = await FailureOfAsync(running);

        Assert.Multiple(() =>
        {
            Assert.That(stillWaiting, Is.True, "The caller was let go before the deadline.");
            Assert.That(thrown, Is.TypeOf<DriverTimedOutException>());
        });
    }

    /// <summary>
    /// A driver's own timeout and its own part fault within the deadline come back as themselves, fence nothing and
    /// log nothing.
    /// </summary>
    [Test]
    public async Task ADriversOwnTimeoutAndFault_ComeBackAsThemselves_Unfenced()
    {
        var ownTimeout = new TimeoutException();
        var ownFault = new PartFailedException(DevicePart.Radar, PartReason.NoResponse);

        var timedOut = await FailureOfAsync(_overdue.RunAsync(Presence, _ => Task.FromException<int>(ownTimeout),
            Deadline, OnCancellation, CancellationToken.None));
        var failed = await FailureOfAsync(_overdue.RunAsync(Presence, _ => Task.FromException<int>(ownFault),
            Deadline, OnCancellation, CancellationToken.None));
        _clock.Advance(Deadline);
        var next = await _overdue.RunAsync(Presence, _ => Task.FromResult(9), Deadline, OnCancellation,
            CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(timedOut, Is.SameAs(ownTimeout));
            Assert.That(failed, Is.SameAs(ownFault));
            Assert.That(next, Is.EqualTo(9));
            Assert.That(_log.Lines, Is.Empty);
        });
    }

    /// <summary>
    /// An overdue call is logged once at its deadline and once as it finishes, and never per refusal.
    /// </summary>
    [Test]
    public async Task AnOverdueCall_IsLoggedAtItsDeadline_AndAtItsEnd_NeverPerRefusal()
    {
        var timedOut = new CallTimedOutHoles("radar, heat_sensor", Deadline);
        var finished = new OverdueCallFinishedHoles("radar, heat_sensor");
        await OverdueCallAsync();
        // The line is written by the call's own watch, not by the caller let go at the same deadline.
        await UntilAsync(() => _log.Lines.Count == 1, "The deadline's line");

        await FailureOfAsync(_overdue.RunAsync(Presence, _ => Task.FromResult(1), Deadline, OnCancellation,
            CancellationToken.None));
        await FailureOfAsync(_overdue.RunAsync(Presence, _ => Task.FromResult(1), Deadline, OnCancellation,
            CancellationToken.None));
        var whileOverdue = _log.Lines.Count;
        _hold.LetGo();
        await UntilAsync(() => _log.Lines.Count == 2, "The overdue call's end");

        Assert.Multiple(() =>
        {
            Assert.That(whileOverdue, Is.EqualTo(1));
            Assert.That(_log.Lines,
                Is.EqualTo(new[]
                {
                    (LogLevel.Warning, MessageText.Format(TimedOutMessage.CallTimedOut, timedOut)),
                    (LogLevel.Information, MessageText.Format(TimedOutMessage.OverdueCallFinished, finished))
                }));
        });
    }

    /// <summary>An overdue call that ends in a failure is logged as ended in failure, its words cleaned.</summary>
    [Test]
    public async Task ALateFailure_IsLoggedAsEndedInFailure()
    {
        var lost = new IOException("lost /dev/gpiochip0\r\nfail: forged line");
        var failed = new OverdueCallFailedHoles("radar, heat_sensor", DiagnosticText.From(lost));
        await OverdueCallAsync();

        _hold.LetGo(lost);
        await UntilAsync(() => _log.Lines.Count == 2, "The overdue call's end");

        Assert.That(_log.Lines[1],
            Is.EqualTo((LogLevel.Warning, MessageText.Format(TimedOutMessage.OverdueCallFailed, failed))));
    }

    /// <summary>A presence read the hold keeps, run past its deadline, its caller already let go.</summary>
    private async Task OverdueCallAsync()
    {
        _hold.Hold();
        var running = _overdue.RunAsync(Presence, _ => HeldAnswerAsync(), Deadline, OnCancellation,
            CancellationToken.None);
        // The call runs on a thread of its own, so the clock moves only once it has reached the driver.
        await UntilAsync(() => _hold.Reached == 1, "The call reaching the driver");
        _clock.Advance(Deadline);
        await FailureOfAsync(running);
    }

    /// <summary>A driver's answer once the hold lets it go.</summary>
    private async Task<int> HeldAnswerAsync()
    {
        await _hold.PassAsync();
        return 1;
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

    /// <summary>Waits, in real time, until this holds.</summary>
    private static async Task UntilAsync(Func<bool> holds, string what)
    {
        using var patience = new CancellationTokenSource(Patience);
        while (!holds())
        {
            if (patience.IsCancellationRequested)
                Assert.Fail($"{what} never came.");
            await Task.Delay(TimeSpan.FromMilliseconds(5), CancellationToken.None);
        }
    }
}
