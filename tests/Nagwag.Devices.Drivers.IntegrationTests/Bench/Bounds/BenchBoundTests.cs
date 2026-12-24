using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reasons;

namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.Bounds;

/// <summary>
/// A bench rig's call lets its caller go at its deadline and not before, whatever the driver does. A call that still
/// runs after that is seen until it ends.
/// </summary>
/// <remarks>
/// Every deadline is on a clock that only the test moves. Every wait for something that should happen is bounded in
/// real time, so a call that hangs fails its test and never the run.
/// </remarks>
[Category("Integration")]
public sealed class BenchBoundTests
{
    /// <summary>What a pretend driver answers.</summary>
    private const int Answer = 7;

    /// <summary>The deadline of every call here.</summary>
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(3);

    /// <summary>The deadline of every stop here, unlike a call's so the two can't be swapped unseen.</summary>
    private static readonly TimeSpan StopDeadline = TimeSpan.FromSeconds(2);

    /// <summary>The shortest time a timer can tell apart.</summary>
    private static readonly TimeSpan Tick = TimeSpan.FromMilliseconds(1);

    /// <summary>How long, in real time, something that should happen may take on a slow machine.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>A short real wait, in which a caller that nothing held would have been let go.</summary>
    private static readonly TimeSpan Moment = TimeSpan.FromMilliseconds(100);

    private FakeTimeProvider _clock = null!;
    private BenchBound _bound = null!;

    /// <summary>What a driver that is held waits for, deaf to its token.</summary>
    private TaskCompletionSource<int> _held = null!;

    /// <summary>The token the driver was given, once a call has reached it.</summary>
    private TaskCompletionSource<CancellationToken> _given = null!;

    /// <summary>Calls that wait on a clock that stands still, and a driver nobody has called yet.</summary>
    [SetUp]
    public void SetTheClock()
    {
        _clock = new FakeTimeProvider();
        _bound = new BenchBound(_clock);
        _held = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        _given = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    /// <summary>Lets go of a driver a test left held, so no thread stays blocked.</summary>
    [TearDown]
    public void LetTheDriverGo() => _held.TrySetResult(Answer);

    /// <summary>A call still running at its deadline fails there, by its name, and its driver is told to end.</summary>
    [Test]
    public async Task ACallPastItsDeadline_IsLetGo_AndItsTokenEnds()
    {
        var call = _bound.RunAsync(ReadUntilToldToEndAsync, Deadline, CancellationToken.None);
        var given = await InTimeAsync(_given.Task, "the call reaches the driver");
        await AssertItIsLetGoOnlyAtAsync(Deadline, call, nameof(ReadUntilToldToEndAsync));

        Assert.That(given.IsCancellationRequested, "the driver's token has ended");
    }

    /// <summary>A driver that answers just before the deadline is in time.</summary>
    [Test]
    public async Task ACallInTime_GivesItsAnswer()
    {
        var call = _bound.RunAsync(ReadWhileHeldAsync, Deadline, CancellationToken.None);
        await InTimeAsync(_given.Task, "the call reaches the driver");
        _clock.Advance(Deadline - Tick);
        _held.SetResult(Answer);

        Assert.That(await InTimeAsync(call, "the call ends"), Is.EqualTo(Answer));
    }

    /// <summary>A driver that keeps the very thread it was called on keeps none of its caller's.</summary>
    [Test]
    public async Task ACallBlockingItsThread_IsStillLetGoAtTheDeadline()
    {
        // Asked from another thread, so that a call made on the caller's own thread blocks that one and not the test.
        var asking = Task.Factory.StartNew(
            () => _bound.RunAsync(BlockTheThread, Deadline, CancellationToken.None),
            CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        var call = await InTimeAsync(asking, "the caller has its thread back");

        await AssertItIsLetGoOnlyAtAsync(Deadline, call, nameof(BlockTheThread));
    }

    /// <summary>
    /// A caller that gives up tells the driver so and then waits for what the driver makes of it, also when it gave up
    /// before it asked.
    /// </summary>
    [Test]
    public async Task AGivenUpCall_IsAnsweredByTheDriver_NeverByTheBound([Values] bool beforeItAsked)
    {
        using var caller = new CancellationTokenSource();
        if (beforeItAsked) await caller.CancelAsync();

        var call = _bound.RunAsync(ReadWhileHeldAsync, Deadline, caller.Token);
        var given = await InTimeAsync(_given.Task, "the call reaches the driver");
        await caller.CancelAsync();
        await Task.Delay(Moment);
        bool wasAnsweredForTheDriver = call.IsCompleted;
        _held.SetResult(Answer);

        Assert.That(wasAnsweredForTheDriver, Is.False, "answered while the driver hadn't");
        Assert.That(await InTimeAsync(call, "the driver's answer comes"), Is.EqualTo(Answer));
        Assert.That(given.IsCancellationRequested, "the driver was told");
    }

    /// <summary>A driver that never answers a given-up call holds its caller to the deadline and no longer.</summary>
    [Test]
    public async Task AGivenUpCallNobodyAnswers_IsLetGoAtTheDeadline()
    {
        var call = _bound.RunAsync(ReadWhileHeldAsync, Deadline, new CancellationToken(canceled: true));
        await InTimeAsync(_given.Task, "the call reaches the driver");

        await AssertItIsLetGoOnlyAtAsync(Deadline, call, nameof(ReadWhileHeldAsync));
    }

    /// <summary>What the driver itself says went wrong comes through as it is, however it says it.</summary>
    [TestCaseSource(nameof(DriversOwnFailures))]
    public async Task ADriversOwnFailure_ComesThroughUntouched(Exception failure, bool throwsAtOnce)
    {
        var thrown = await EndingOfAsync(
            _bound.RunAsync(_ => throwsAtOnce ? throw failure : Task.FromException<int>(failure), Deadline,
                CancellationToken.None),
            "the call ends");

        Assert.That(thrown, Is.SameAs(failure));
    }

    /// <summary>
    /// The deadline settles a call for good before its driver is told to end. So whatever the driver then does, and
    /// however fast, the caller reads the same: the call was too late.
    /// </summary>
    [TestCaseSource(nameof(LastMoves))]
    public async Task WhatADriverDoesAsItsTokenEnds_IsAlwaysTooLate(Action<TaskCompletionSource<int>> lastMove)
    {
        var call = _bound.RunAsync(token =>
        {
            var ending = new TaskCompletionSource<int>();
            token.Register(() => lastMove(ending));
            _given.SetResult(token);
            return ending.Task;
        }, Deadline, CancellationToken.None);
        await InTimeAsync(_given.Task, "the call reaches the driver");
        _clock.Advance(Deadline);

        Assert.That(await EndingOfAsync(call, "the caller is let go"), Is.TypeOf<TimeoutException>());
    }

    /// <summary>A driver that hangs in what it does when its token ends holds no caller at the deadline.</summary>
    [Test]
    public async Task ADriverThatHangsAsItsTokenEnds_HoldsNoCaller()
    {
        var call = _bound.RunAsync(token =>
        {
            token.Register(WaitWhileHeld);
            _given.SetResult(token);
            return _held.Task;
        }, Deadline, CancellationToken.None);
        await InTimeAsync(_given.Task, "the call reaches the driver");

        // Moved on another thread, which a driver told to end on it would keep.
        _ = Task.Run(() => _clock.Advance(Deadline));

        Assert.That(await EndingOfAsync(call, "the caller is let go"), Is.TypeOf<TimeoutException>());
    }

    /// <summary>
    /// A driver that hangs over a caller's giving up, and answers all the same, holds its caller no longer than the
    /// answer takes.
    /// </summary>
    [Test]
    public async Task ADriverThatHangsOverAGivenUpCall_HoldsNoCallerItAnswered()
    {
        using var caller = new CancellationTokenSource();
        var hanging = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var answer = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var call = _bound.RunAsync(token =>
        {
            token.Register(() =>
            {
                hanging.SetResult();
                WaitWhileHeld();
            });
            _given.SetResult(token);
            return answer.Task;
        }, Deadline, caller.Token);
        await InTimeAsync(_given.Task, "the call reaches the driver");

        var givingUp = caller.CancelAsync();
        await EndingOfAsync(hanging.Task, "the driver hangs");
        answer.SetResult(Answer);

        Assert.That(await InTimeAsync(call, "the caller has its answer"), Is.EqualTo(Answer));
        LetTheDriverGo();
        await EndingOfAsync(givingUp, "the giving up ends");
    }

    /// <summary>A stop has ended only when the driver has stopped, not once it was asked to.</summary>
    [Test]
    public async Task TheStop_IsAwaited()
    {
        var stop = _bound.StopAsync(ReadWhileHeldAsync, StopDeadline);
        await InTimeAsync(_given.Task, "the stop reaches the driver");
        await Task.Delay(Moment);
        bool endedBeforeTheDriver = stop.IsCompleted;
        _held.SetResult(Answer);

        Assert.That(endedBeforeTheDriver, Is.False, "ended while the driver was still stopping");
        Assert.That(await EndingOfAsync(stop, "the stop ends"), Is.Null);
    }

    /// <summary>A stop that hangs is let go at its own deadline, and says so.</summary>
    [Test]
    public async Task AStopPastItsDeadline_Throws()
    {
        var stop = _bound.StopAsync(ReadUntilToldToEndAsync, StopDeadline);
        var given = await InTimeAsync(_given.Task, "the stop reaches the driver");
        await AssertItIsLetGoOnlyAtAsync(StopDeadline, stop, nameof(ReadUntilToldToEndAsync));

        Assert.That(given.IsCancellationRequested, "the driver's token has ended");
    }

    /// <summary>A stop that says it couldn't is heard as just that.</summary>
    [Test]
    public async Task AStopThatFails_SaysWhy()
    {
        var failure = new PartFailedException(DevicePart.CameraModule, PartReason.HardwareFault);

        var thrown = await EndingOfAsync(_bound.StopAsync(_ => throw failure, StopDeadline), "the stop ends");

        Assert.That(thrown, Is.SameAs(failure));
    }

    /// <summary>A call or a stop whose caller has gone still counts, until the driver is done with it.</summary>
    [Test]
    public async Task ACallStillRunning_IsSeenUntilItEnds([Values] bool isAStop)
    {
        Assert.That(_bound.HasCallsRunning, Is.False, "before any call");

        var call = isAStop
            ? _bound.StopAsync(ReadWhileHeldAsync, Deadline)
            : _bound.RunAsync(ReadWhileHeldAsync, Deadline, CancellationToken.None);
        await InTimeAsync(_given.Task, "the call reaches the driver");
        _clock.Advance(Deadline);
        await EndingOfAsync(call, "the caller is let go");
        await Task.Delay(Moment);
        Assert.That(_bound.HasCallsRunning, "after its caller has gone");

        _held.SetResult(Answer);
        await UntilAsync(() => !_bound.HasCallsRunning, "the late call is no longer counted");
    }

    /// <summary>
    /// A call counts from the moment it is asked for, and no longer once its caller knows how it ended. Whoever asks in
    /// between two calls never reads the one before or misses the one after.
    /// </summary>
    [Test]
    public async Task ACall_IsCountedFromTheAskingToTheAnswer()
    {
        // Counted a moment too late or too long would mostly pass, so each is tried many times.
        for (int round = 0; round < 200; round++)
        {
            var call = _bound.RunAsync(ReadWhileHeldAsync, Deadline, CancellationToken.None);
            Assert.That(_bound.HasCallsRunning, $"as it is asked for, round {round}");

            _held.SetResult(Answer);
            await InTimeAsync(call, "the call ends");
            Assert.That(_bound.HasCallsRunning, Is.False, $"once it has answered, round {round}");

            await EndingOfAsync(
                _bound.RunAsync(_ => throw new IOException(), Deadline, CancellationToken.None), "the failure comes");
            Assert.That(_bound.HasCallsRunning, Is.False, $"once it has failed, round {round}");
            SetTheClock();
        }
    }

    /// <summary>
    /// A deadline that no clock ever reaches is no deadline, and neither is one that has already passed. The driver is
    /// never called with one.
    /// </summary>
    [TestCaseSource(nameof(DeadlinesThatAreNoBound))]
    public async Task BenchBound_RefusesADeadlineThatIsNoBound(TimeSpan deadline)
    {
        int reached = 0;
        var answering = _bound.RunAsync(_ => Task.FromResult(Interlocked.Increment(ref reached)), deadline,
            CancellationToken.None);
        var silent = _bound.RunAsync(CountAsync, deadline, CancellationToken.None);
        var stop = _bound.StopAsync(CountAsync, deadline);

        foreach (var refused in new[] { answering, silent, stop })
        {
            Assert.That(await EndingOfAsync(refused, "the call is refused"),
                Is.TypeOf<ArgumentOutOfRangeException>().With.Message.Contains("isn't a deadline"));
        }

        Assert.That(_bound.HasCallsRunning, Is.False);
        Assert.That(Volatile.Read(ref reached), Is.Zero, "calls that reached the driver");
        return;

        Task CountAsync(CancellationToken token)
        {
            Interlocked.Increment(ref reached);
            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// What a call holds of its caller's token is let go once the driver is done with it, also when that is long after
    /// its deadline, and not while the driver may still use it.
    /// </summary>
    [Test]
    public async Task ACallsToken_IsLetGoOnceTheCallEnds_ALateOneToo([Values] bool isLate)
    {
        var call = _bound.RunAsync(ReadWhileHeldAsync, Deadline, CancellationToken.None);
        var given = await InTimeAsync(_given.Task, "the call reaches the driver");
        if (isLate)
        {
            _clock.Advance(Deadline);
            await EndingOfAsync(call, "the caller is let go");
            await Task.Delay(Moment);
        }

        Assert.That(IsLetGo(given), Is.False, "while the driver still has it");

        _held.SetResult(Answer);
        await UntilAsync(() => IsLetGo(given), "the token is let go");
    }

    /// <summary>A driver that fails long after its caller has gone leaves no failure that nobody looked at.</summary>
    [Test]
    public async Task ALateFailure_IsNeverLeftUnseen()
    {
        var failure = new IOException();
        int unseen = 0;
        EventHandler<UnobservedTaskExceptionEventArgs> count = (_, e) =>
        {
            if (e.Exception.Flatten().InnerExceptions.Contains(failure)) Interlocked.Increment(ref unseen);
        };
        TaskScheduler.UnobservedTaskException += count;
        try
        {
            await FailLateAsync(failure);

            // A task tells of an unseen failure only once it is collected, so nothing here may still hold it.
            SetTheClock();
            for (int round = 0; round < 10; round++)
            {
                await Task.Delay(5);
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }

            Assert.That(Volatile.Read(ref unseen), Is.Zero);
        }
        finally
        {
            TaskScheduler.UnobservedTaskException -= count;
        }
    }

    /// <summary>
    /// The bound never needs its caller's own thread to go on. So a test that blocks that thread until the call ends,
    /// as one that expects a failure does, isn't stuck for good.
    /// </summary>
    [Test]
    public async Task TheBound_NeverGoesBackToItsCallersThread()
    {
        var before = SynchronizationContext.Current;
        var callers = new CountingContext();

        SynchronizationContext.SetSynchronizationContext(callers);
        var call = _bound.RunAsync(ReadWhileHeldAsync, Deadline, CancellationToken.None);
        var stop = _bound.StopAsync(_ => _held.Task, StopDeadline);
        SynchronizationContext.SetSynchronizationContext(before);
        _clock.Advance(StopDeadline);
        await EndingOfAsync(stop, "the stop is let go");
        _held.SetResult(Answer);
        await InTimeAsync(call, "the call ends");

        Assert.That(callers.Posts, Is.Zero);
    }

    /// <summary>Each way a driver can say that something went wrong in time, a timeout of its own among them.</summary>
    private static IEnumerable<TestCaseData> DriversOwnFailures()
    {
        foreach (bool throwsAtOnce in new[] { false, true })
        {
            yield return new TestCaseData(new PartFailedException(DevicePart.Radar, PartReason.HardwareFault),
                throwsAtOnce).SetArgDisplayNames("a failed part", $"at once: {throwsAtOnce}");
            yield return new TestCaseData(new TimeoutException(), throwsAtOnce)
                .SetArgDisplayNames("a timeout of its own", $"at once: {throwsAtOnce}");
        }

        yield return new TestCaseData(new OperationCanceledException(), true)
            .SetArgDisplayNames("a cancellation", "at once: True");
    }

    /// <summary>What a driver can still do in the very moment its token ends.</summary>
    private static IEnumerable<TestCaseData> LastMoves()
    {
        yield return Move("it answers", ending => ending.SetResult(Answer));
        yield return Move("it cancels", ending => ending.SetCanceled());
        yield return Move("it fails", ending =>
            ending.SetException(new PartFailedException(DevicePart.CameraModule, PartReason.HardwareFault)));

        static TestCaseData Move(string name, Action<TaskCompletionSource<int>> move) =>
            new TestCaseData(move).SetArgDisplayNames(name);
    }

    /// <summary>No time, less than none, for ever, and more than a timer can wait.</summary>
    private static IEnumerable<TimeSpan> DeadlinesThatAreNoBound() =>
        [TimeSpan.Zero, TimeSpan.FromSeconds(-1), Timeout.InfiniteTimeSpan, TimeSpan.MaxValue];

    /// <summary>A driver that answers once the test lets it, whatever its token says.</summary>
    private Task<int> ReadWhileHeldAsync(CancellationToken token)
    {
        _given.SetResult(token);
        return _held.Task;
    }

    /// <summary>A driver that never answers, and gives up when its token ends.</summary>
    private async Task<int> ReadUntilToldToEndAsync(CancellationToken token)
    {
        _given.SetResult(token);
        await Task.Delay(Timeout.InfiniteTimeSpan, token);
        return Answer;
    }

    /// <summary>A driver that keeps the thread it was called on until the test lets it go.</summary>
    private Task<int> BlockTheThread(CancellationToken token)
    {
        WaitWhileHeld();
        return _held.Task;
    }

    /// <summary>Keeps this thread until the test lets the driver go.</summary>
    private void WaitWhileHeld() => _held.Task.Wait(CancellationToken.None);

    /// <summary>Makes a call that fails with this after its caller has gone, and keeps nothing of it.</summary>
    private async Task FailLateAsync(Exception failure)
    {
        var call = _bound.RunAsync(ReadWhileHeldAsync, Deadline, CancellationToken.None);
        await InTimeAsync(_given.Task, "the call reaches the driver");
        _clock.Advance(Deadline);
        await EndingOfAsync(call, "the caller is let go");

        _held.SetException(failure);
        await UntilAsync(() => !_bound.HasCallsRunning, "the late call ends");
    }

    /// <summary>
    /// Holds that a call isn't let go a tick before this deadline and is at it, with a failure that names both.
    /// </summary>
    private async Task AssertItIsLetGoOnlyAtAsync(TimeSpan deadline, Task call, string name)
    {
        _clock.Advance(deadline - Tick);
        await Task.Delay(Moment);
        Assert.That(call.IsCompleted, Is.False, "let go before its deadline");

        _clock.Advance(Tick);
        var thrown = await EndingOfAsync(call, "the caller is let go");
        Assert.That(thrown, Is.TypeOf<TimeoutException>());
        Assert.That(thrown!.Message, Does.Contain(name).And.Contain($"{deadline}"));
    }

    /// <summary>Whether the source behind this token has been let go.</summary>
    private static bool IsLetGo(CancellationToken token)
    {
        try
        {
            // Only a source that is still there has a handle to give.
            _ = token.WaitHandle;
            return false;
        }
        catch (ObjectDisposedException)
        {
            return true;
        }
    }

    /// <summary>Waits for work that should end, and gives what it answered.</summary>
    private static async Task<T> InTimeAsync<T>(Task<T> work, string what)
    {
        var failure = await EndingOfAsync(work, what).ConfigureAwait(false);
        Assert.That(failure, Is.Null, what);

        return await work.ConfigureAwait(false);
    }

    /// <summary>Waits for work that should end, and gives what it threw, or none. A hang fails by its name.</summary>
    private static async Task<Exception?> EndingOfAsync(Task work, string what)
    {
        await Task.WhenAny(work, Task.Delay(Patience)).ConfigureAwait(false);
        Assert.That(work.IsCompleted, $"in time, {what}");

        try
        {
            await work.ConfigureAwait(false);
            return null;
        }
        catch (Exception failure)
        {
            return failure;
        }
    }

    /// <summary>Waits until something is so, and fails by its name when it never is.</summary>
    private static async Task UntilAsync(Func<bool> isSo, string what)
    {
        long startedAt = TimeProvider.System.GetTimestamp();
        while (!isSo() && TimeProvider.System.GetElapsedTime(startedAt) < Patience)
            await Task.Delay(1).ConfigureAwait(false);

        Assert.That(isSo(), $"in time, {what}");
    }

    /// <summary>A caller's own way back to its thread, which counts how often it is asked for.</summary>
    private sealed class CountingContext : SynchronizationContext
    {
        private int _posts;

        /// <summary>How often work was sent back.</summary>
        public int Posts => Volatile.Read(ref _posts);

        /// <inheritdoc />
        public override void Post(SendOrPostCallback d, object? state)
        {
            Interlocked.Increment(ref _posts);
            base.Post(d, state);
        }
    }
}
