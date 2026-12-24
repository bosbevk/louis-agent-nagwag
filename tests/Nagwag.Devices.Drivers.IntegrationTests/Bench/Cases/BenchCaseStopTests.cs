using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reasons;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Bounds;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Fakes;
using NUnit.Framework.Interfaces;
using static Nagwag.Devices.Drivers.IntegrationTests.Bench.Cases.HolderReads;
using static Nagwag.Devices.Drivers.IntegrationTests.Bench.Fakes.PlantedProcesses;
using static Nagwag.Devices.Drivers.IntegrationTests.Bench.Fakes.PretendRig;

namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.Cases;

/// <summary>
/// A bench case that couldn't leave its part stopped and free fails, and no later case of the run gets that part. What
/// its check had to say is kept beside that.
/// </summary>
/// <remarks>
/// Every deadline and every second look is on a clock that only the test moves. Every wait for a case that should end
/// is bounded in real time.
/// </remarks>
[Category("Integration")]
public sealed class BenchCaseStopTests
{
    private const int Other = 202;
    private const int Child = 501;

    private const string StopsWords = "the stop's own words";

    /// <summary>What is said of a camera that couldn't be left stopped.</summary>
    private const string MayStillBeHeld = "a child the driver couldn't reap may still hold it";

    /// <summary>The shortest time a timer can tell apart.</summary>
    private static readonly TimeSpan Tick = TimeSpan.FromMilliseconds(1);

    /// <summary>A short real wait, in which a case that nothing held would have gone on.</summary>
    private static readonly TimeSpan Moment = TimeSpan.FromMilliseconds(100);

    private BenchCaseScene _scene = null!;

    /// <summary>What a call that hangs waits for, deaf to its token.</summary>
    private TaskCompletionSource _held = null!;

    /// <summary>Whose call hasn't ended once the rig has stopped.</summary>
    public enum LateCall
    {
        /// <summary>One a check made, which the rig counts.</summary>
        OfTheCheck,

        /// <summary>The qualification, deaf to its token.</summary>
        Qualification,

        /// <summary>The check itself, deaf to its token.</summary>
        Check,

        /// <summary>The rig can't say whether there is one.</summary>
        Unknown
    }

    /// <summary>What can go unread that may hide a hold of the runner's own.</summary>
    public enum Unread
    {
        /// <summary>The whole list of processes.</summary>
        Processes,

        /// <summary>Where a node leads.</summary>
        Node,

        /// <summary>What the runner holds.</summary>
        Runner,

        /// <summary>The same, for a runner whose name is one that a login's own process may refuse under.</summary>
        RunnerNamedAsALogin
    }

    /// <summary>A case nothing stands in the way of, and something to hang on.</summary>
    [SetUp]
    public void SetTheScene()
    {
        _scene = new BenchCaseScene();
        _held = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    /// <summary>Lets go of whatever still hangs.</summary>
    [TearDown]
    public void ClearTheScene()
    {
        _held.TrySetResult();
        _scene.Dispose();
    }

    /// <summary>
    /// A stop that hangs is let go at the rig's own deadline and not before. The case fails though its check passed,
    /// and the part is spent.
    /// </summary>
    [TestCase(6, TypeArgs = [typeof(PinsRig)])]
    [TestCase(2, TypeArgs = [typeof(OtherPinsRig)])]
    public async Task TheStop_IsBoundedByTheRigsOwnDeadline<TRig>(int seconds) where TRig : class, IBenchRig, new()
    {
        var deadline = TimeSpan.FromSeconds(seconds);
        _scene.Rig.Stop = _ => _held.Task;

        var running = _scene.StartAsync<TRig>();
        await _scene.Clock.UntilWaitedForAsync(deadline);
        _scene.Clock.Advance(deadline - Tick);
        await Task.Delay(Moment);
        Assert.That(_scene.Spent.ReasonFor(BenchPart.Presence), Is.Null, "spent before the deadline");

        _scene.Clock.Advance(Tick);
        (await _scene.InTimeAsync(running)).AssertFailedSaying($"the stop of {typeof(TRig).Name}", $"{deadline}");
        await _scene.AssertItIsSpentAsync<TRig>(SpentReason.StopMissedDeadline);
    }

    /// <summary>
    /// A stop that hangs after a check that failed loses neither failure. Of the camera it says as well what may still
    /// be holding it.
    /// </summary>
    [Test]
    public async Task AStopPastItsDeadline_FailsTheCase_SpendsThePart_AndKeepsTheChecksFailure()
    {
        _scene.Rig.Stop = _ => _held.Task;

        var running = _scene.StartAsync<CameraRig>(_ => throw new IOException(CheckEnding.OwnWords));
        await _scene.Clock.LetPassAsync(CameraRig.StopDeadline);

        (await _scene.InTimeAsync(running)).AssertFailedSaying(CheckEnding.OwnWords, "StopMissedDeadline",
            MayStillBeHeld);
        await _scene.AssertItIsSpentAsync<CameraRig>(SpentReason.StopMissedDeadline);
    }

    /// <summary>
    /// A stop that says it couldn't is no missed deadline, not even when it says so with a timeout of its own. Only its
    /// own part is spent, so a case of another part still runs.
    /// </summary>
    [TestCaseSource(nameof(StopFailures))]
    public async Task AStopThatFails_FailsTheCase_SpendsThePart_AsStopFailed(Exception failure)
    {
        _scene.Rig.Stop = _ => Task.FromException(failure);

        var result = await _scene.RunAsync<CameraRig>(_ => throw new IOException(CheckEnding.OwnWords));

        result.AssertFailedSaying(CheckEnding.OwnWords, failure.Message, "StopFailed", MayStillBeHeld);
        await _scene.AssertItIsSpentAsync<CameraRig>(SpentReason.StopFailed);
        await _scene.AssertTheNextCasePassesAsync<PinsRig>();
    }

    /// <summary>A bad stop fails the case whatever its check came to, and whatever word the stop itself uses.</summary>
    [TestCaseSource(typeof(CheckEnding), nameof(CheckEnding.Cases))]
    public async Task ABadStop_FailsTheCase_HoweverTheCheckEnded(CheckEnding ending)
    {
        _scene.Rig.Stop = _ => throw new SuccessException(StopsWords);

        var result = await _scene.RunAsync<PinsRig>(ending.Check);

        result.AssertFailedSaying(StopsWords, ending.HasWords ? CheckEnding.OwnWords : "");
        Assert.That(result.Message, Does.Not.Contain(MayStillBeHeld), "said of a part with no such child");
    }

    /// <summary>
    /// A call that still runs once the rig has stopped fails the case and spends the part, the qualification's too. It
    /// counts against no other part, though it goes on running.
    /// </summary>
    [Test]
    public async Task ACallStillRunningAfterTheStop_SpendsThePart([Values] LateCall call)
    {
        var running = await StartWithALateCallAsync(call);

        (await _scene.InTimeAsync(running)).AssertFailedSaying("CallStillRunning");
        await _scene.AssertItIsSpentAsync<CameraRig>(SpentReason.CallStillRunning);
        await _scene.AssertTheNextCasePassesAsync<PinsRig>();
    }

    /// <summary>
    /// A call that is just ending as the rig stops gets one more moment, as long as an unread process gets, and spends
    /// nothing when it ends in that.
    /// </summary>
    [TestCase(LateCall.OfTheCheck, TestStatus.Passed)]
    [TestCase(LateCall.Qualification, TestStatus.Failed)]
    [TestCase(LateCall.Check, TestStatus.Failed)]
    public async Task ACallThatEndsWithinTheSecondLook_SpendsNothing(LateCall call, TestStatus status)
    {
        var running = await StartWithALateCallAsync(call);
        await _scene.Clock.UntilWaitedForAsync(SecondLookAfter);
        _scene.Clock.Advance(SecondLookAfter - Tick);
        await Task.Delay(Moment);
        Assert.That(running.IsCompleted, Is.False, "ended before the second look was due");

        _scene.Rig.HasCallsRunning = () => false;
        _held.SetResult();
        await Task.Delay(Moment);
        _scene.Clock.Advance(Tick);

        // A qualification or a check that hung still fails its case, and only that.
        Assert.That((await _scene.InTimeAsync(running)).Status, Is.EqualTo(status));
        await _scene.AssertTheNextCasePassesAsync<CameraRig>();
    }

    /// <summary>
    /// A check that was let go may still fail much later, among several asserts too. By then another test runs, and
    /// that one's outcome is its own.
    /// </summary>
    [Test]
    public async Task ACheckThatFailsOnceItWasLetGo_NeverReachesTheNextTest()
    {
        var late = Task.CompletedTask;
        var letGo = _scene.StartAsync<CameraRig>(_ => late = Assert.MultipleAsync(async () =>
        {
            await _held.Task.ConfigureAwait(false);
            Assert.Fail(CheckEnding.OwnWords);
        }));
        await _scene.Clock.LetPassAsync(CameraRig.WholeCheckDeadline);
        (await _scene.InTimeAsync(letGo)).AssertFailedSaying("the check of CameraRig", "CallStillRunning");

        var next = await _scene.RunAsync<PinsRig>(async _ =>
        {
            _held.SetResult();
            await Task.WhenAny(late, Task.Delay(WaitedClock.Patience)).ConfigureAwait(false);
        });

        Assert.That(late.Exception?.InnerException, Is.InstanceOf<MultipleAssertException>(), "it failed meanwhile");
        Assert.That((next.Status, next.Message), Is.EqualTo((TestStatus.Passed, "")));
    }

    /// <summary>What the runner or its own child still holds after the stop fails the case and is named.</summary>
    [Test]
    public async Task ANodeHeldAfterTheCase_SpendsThePart_TheRunnersOwnProcessCounted(
        [Values(Runner, Child)] int pid)
    {
        _scene.Rig.Stop = _ => Do(() => _scene.HoldThePins(pid, isTheRunnersChild: pid == Child));

        (await _scene.RunAsync<PinsRig>()).AssertFailedSaying("HeldAfterCase", $"pid {pid} (python3)");
        await _scene.AssertItIsSpentAsync<PinsRig>(SpentReason.HeldAfterCase);
    }

    /// <summary>
    /// When nobody can tell what the runner itself still holds, the part counts as held. The next case's first look
    /// leaves the runner's own holds out, so it would never notice.
    /// </summary>
    [TestCase(Unread.Processes, "the processes couldn't be listed")]
    [TestCase(Unread.Node, "leads couldn't be read")]
    [TestCase(Unread.Runner, "what pid 500 (runner) holds couldn't be read")]
    [TestCase(Unread.RunnerNamedAsALogin, "nobody can tell what the runner holds")]
    public async Task WhatTheRunnerHoldsUnreadAfterTheCase_SpendsThePart(Unread unread, string because)
    {
        List<string> nodes = [_scene.Planted.PathOf(Pins)];
        _scene.Rig.Nodes = _ => nodes;
        _scene.Rig.Stop = _ => Do(() => Hide(unread, nodes));

        (await _scene.RunAsync<PinsRig>()).AssertFailedSaying("HeldAfterCase is assumed", because);
        await _scene.AssertItIsSpentAsync<PinsRig>(SpentReason.HeldAfterCase);
    }

    /// <summary>
    /// Somebody else on the part after the case, or a process that couldn't be read, leaves nothing to say and spends
    /// nothing. The next case is let in once that is over, and not before.
    /// </summary>
    [Test]
    public async Task AnOutsiderAfterTheCase_IsInconclusive_AndThePartIsNotSpent([Values] bool isUnread)
    {
        _scene.Rig.Stop = _ => Do(() =>
        {
            if (isUnread) _scene.Planted.WriteUnreadProcess(Other, "python3");
            else _scene.HoldThePins(Other);
        });

        var first = await _scene.RunAsync<PinsRig>();
        var second = await _scene.RunAsync<PinsRig>();

        string says = isUnread ? "it couldn't be told whether the device was held" : "the device was held";
        foreach (var result in new[] { first, second })
        {
            Assert.That(result.Status, Is.EqualTo(TestStatus.Inconclusive));
            Assert.That(result.Message, Does.StartWith(says).And.Contain("pid 202 (python3)"));
        }

        Assert.That(_scene.RigsBuilt, Is.EqualTo(1));
        _scene.Planted.EndProcess(Other);
        await _scene.AssertTheNextCasePassesAsync<PinsRig>();
    }

    /// <summary>
    /// A run that is stopped in the middle of a check still stops the rig. That stop isn't given up with it, and has
    /// its own deadline.
    /// </summary>
    [Test]
    public async Task ACaseGivenUpDuringItsCheck_StillStopsItsRig_UnderItsOwnDeadline()
    {
        using var caller = new CancellationTokenSource();
        bool? wasGivenUp = null;
        _scene.Rig.Stop = token =>
        {
            wasGivenUp = token.IsCancellationRequested;
            return _held.Task;
        };

        var running = _scene.StartAsync<PinsRig>(async token =>
        {
            await caller.CancelAsync();
            token.ThrowIfCancellationRequested();
        }, caller.Token);
        await _scene.Clock.LetPassAsync(PinsRig.StopDeadline);

        (await _scene.InTimeAsync(running)).AssertFailedSaying("StopMissedDeadline");
        Assert.That(wasGivenUp, Is.False, "the stop was given up too");
    }

    /// <summary>Each way a driver can say that it couldn't stop.</summary>
    private static IEnumerable<TestCaseData> StopFailures() =>
    [
        new TestCaseData(new PartFailedException(DevicePart.CameraModule, PartReason.HardwareFault))
            .SetArgDisplayNames("a failed part"),
        new TestCaseData(new TimeoutException(StopsWords)).SetArgDisplayNames("a timeout of its own"),
        new TestCaseData(new OperationCanceledException(StopsWords)).SetArgDisplayNames("a cancellation")
    ];

    /// <summary>Starts a camera case that leaves this call behind, up to where its rig stops.</summary>
    private async Task<Task<BenchCaseScene.Result>> StartWithALateCallAsync(LateCall call)
    {
        if (call == LateCall.OfTheCheck) _scene.Rig.HasCallsRunning = () => true;
        if (call == LateCall.Unknown) _scene.Rig.HasCallsRunning = () => throw new IOException();
        if (call == LateCall.Qualification) _scene.Rig.Qualify = _ => _held.Task;

        var running = _scene.StartAsync<CameraRig>(call == LateCall.Check ? _ => _held.Task : null);
        if (call == LateCall.Qualification) await _scene.Clock.LetPassAsync(CameraRig.QualifyDeadline);
        if (call == LateCall.Check) await _scene.Clock.LetPassAsync(CameraRig.WholeCheckDeadline);
        return running;
    }

    /// <summary>Keeps this from being read from now on.</summary>
    private void Hide(Unread unread, List<string> nodes)
    {
        switch (unread)
        {
            case Unread.Processes:
                Directory.Delete(_scene.Planted.PathOf("proc"), recursive: true);
                return;

            case Unread.Node:
                // No system looks up a name this long, so it is refused where a missing one would only be missing.
                nodes[0] = _scene.Planted.PathOf($"dev/{new string('n', 300)}");
                return;

            case Unread.Runner:
                _scene.Planted.WriteUnreadProcess(Runner, "runner");
                return;

            case Unread.RunnerNamedAsALogin:
                _scene.Planted.WriteUnreadProcess(Runner, "systemd");
                return;

            default:
                throw new ArgumentOutOfRangeException(nameof(unread));
        }
    }

    /// <summary>Does something at once, as a rig that stops without a wait.</summary>
    private static Task Do(Action act)
    {
        act();
        return Task.CompletedTask;
    }
}
