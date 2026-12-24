using Nagwag.Devices.Drivers.IntegrationTests.Bench.Bounds;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Fakes;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Measurements;
using NUnit.Framework.Interfaces;
using static Nagwag.Devices.Drivers.IntegrationTests.Bench.Fakes.PlantedProcesses;
using static Nagwag.Devices.Drivers.IntegrationTests.Bench.Fakes.PretendRig;

namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.Cases;

/// <summary>
/// A bench case runs alone, builds its rig only when it may, and stops it however the case goes. What it comes to is
/// what NUnit makes of it, and nothing that happens later makes a failure look better.
/// </summary>
/// <remarks>
/// Every deadline and every second look is on a clock that only the test moves. Every wait for a case that should end
/// is bounded in real time.
/// </remarks>
[Category("Integration")]
public sealed class BenchCaseTests
{
    private const int Other = 202;
    private const int Child = 501;

    /// <summary>Every step of a case that goes well.</summary>
    private static readonly Step[] WholeCase = [Step.Built, Step.Qualified, Step.Checked, Step.Stopped];

    /// <summary>The shortest time a timer can tell apart.</summary>
    private static readonly TimeSpan Tick = TimeSpan.FromMilliseconds(1);

    /// <summary>A short real wait, in which a case that nothing held would have gone on.</summary>
    private static readonly TimeSpan Moment = TimeSpan.FromMilliseconds(100);

    private BenchCaseScene _scene = null!;

    /// <summary>What a call that hangs waits for, deaf to its token.</summary>
    private TaskCompletionSource _held = null!;

    /// <summary>The rows so far that say how long a check took.</summary>
    private IEnumerable<MeasurementRow> CheckRows => _scene.Rows.Where(row => row.Instrument == "check");

    /// <summary>What can keep a case from starting.</summary>
    public enum Obstacle
    {
        /// <summary>Nobody started a bench run.</summary>
        ShutGate,

        /// <summary>A case before it couldn't leave the part.</summary>
        SpentPart,

        /// <summary>The rig itself gives no time for its qualification.</summary>
        NoTime,

        /// <summary>Somebody else has the part.</summary>
        HeldNode,

        /// <summary>The rig names nothing to look for.</summary>
        NoNodes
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
    /// Whatever keeps a case from starting, no rig is built for it and no check runs. A shut gate comes before anybody
    /// even asks the rig for its nodes.
    /// </summary>
    [TestCase(Obstacle.ShutGate, TestStatus.Skipped, "NAGWAG_BENCH_RUN isn't eye", TypeArgs = [typeof(PinsRig)])]
    [TestCase(Obstacle.SpentPart, TestStatus.Inconclusive, "spent by case-1: StopFailed",
        TypeArgs = [typeof(PinsRig)])]
    [TestCase(Obstacle.NoTime, TestStatus.Failed, "the qualification of NoTimeRig", TypeArgs = [typeof(NoTimeRig)])]
    [TestCase(Obstacle.HeldNode, TestStatus.Inconclusive, "the device was held: pid 202",
        TypeArgs = [typeof(PinsRig)])]
    [TestCase(Obstacle.NoNodes, TestStatus.Failed, "PinsRig names no node", TypeArgs = [typeof(PinsRig)])]
    public async Task ACaseThatMayNotStart_BuildsNoRig<TRig>(Obstacle obstacle, TestStatus status, string because)
        where TRig : class, IBenchRig, new()
    {
        Plant(obstacle);

        var result = await _scene.RunAsync<TRig>();

        Assert.That((result.Status, _scene.Rig.Steps.Count), Is.EqualTo((status, 0)));
        Assert.That(result.Message, Does.Contain(because));
    }

    /// <summary>A case given up while it was still being let in builds nothing, and the next one can run.</summary>
    [Test]
    public async Task ACaseGivenUpBeforeItsRig_BuildsNone()
    {
        using var caller = new CancellationTokenSource();
        _scene.Planted.WriteUnreadProcess(Other, "python3");
        var running = _scene.StartAsync<PinsRig>(cancellationToken: caller.Token);

        // The first look is over once the wait for the second has begun, so nobody still reads what is taken away.
        await _scene.Clock.UntilWaitedForAsync(HolderReads.SecondLookAfter);
        await caller.CancelAsync();
        _scene.Planted.EndProcess(Other);
        _scene.Clock.Advance(HolderReads.SecondLookAfter);

        var result = await _scene.InTimeAsync(running);

        Assert.That((result.Status, _scene.Rig.Steps.Count), Is.EqualTo((TestStatus.Failed, 0)));
        await _scene.AssertTheNextCasePassesAsync<PinsRig>();
    }

    /// <summary>
    /// A rig that can't be built fails its case, since the part was free, whatever word it ends with. With nothing left
    /// behind the part may be tried again.
    /// </summary>
    [Test]
    public async Task ARigThatThrowsWhileBuilt_FailsTheCase([Values] bool withAnIgnore)
    {
        _scene.Rig.Build = () => throw EndingOf(withAnIgnore);

        (await _scene.RunAsync<PinsRig>()).AssertFailedSaying("PinsRig couldn't be built", CheckEnding.OwnWords);

        Assert.That(_scene.Rig.Steps, Is.EqualTo(new[] { Step.Built }));
        await _scene.AssertTheNextCasePassesAsync<PinsRig>();
    }

    /// <summary>Nobody can stop a rig that opened its part and then broke, so what it left is found.</summary>
    [Test]
    public async Task ARigThatBreaksWithItsNodeOpen_SpendsThePart()
    {
        _scene.Rig.Build = () =>
        {
            _scene.HoldThePins(Runner);
            throw EndingOf(withAnIgnore: false);
        };

        (await _scene.RunAsync<PinsRig>()).AssertFailedSaying(CheckEnding.OwnWords, "HeldAfterCase");
        await _scene.AssertItIsSpentAsync<PinsRig>(SpentReason.HeldAfterCase);
    }

    /// <summary>
    /// A qualification that hangs fails its case at the rig's own deadline and not before, and the rig is stopped.
    /// </summary>
    [TestCase(3, TypeArgs = [typeof(PinsRig)])]
    [TestCase(7, TypeArgs = [typeof(OtherPinsRig)])]
    public async Task TheQualification_IsBoundedByTheRigsOwnDeadline<TRig>(int seconds)
        where TRig : class, IBenchRig, new()
    {
        var deadline = TimeSpan.FromSeconds(seconds);
        _scene.Rig.Qualify = token => Task.Delay(Timeout.InfiniteTimeSpan, token);

        var running = _scene.StartAsync<TRig>();
        await _scene.Clock.UntilWaitedForAsync(deadline);
        AssertItGetsTo(Step.Built, Step.Qualified);
        _scene.Clock.Advance(deadline - Tick);
        await Task.Delay(Moment);
        Assert.That(_scene.Rig.Steps, Is.EqualTo(new[] { Step.Built, Step.Qualified }), "before the deadline");

        _scene.Clock.Advance(Tick);
        var result = await _scene.InTimeAsync(running);

        result.AssertFailedSaying($"the qualification of {typeof(TRig).Name}", $"{deadline}");
        Assert.That(_scene.Rig.Steps, Is.EqualTo(new[] { Step.Built, Step.Qualified, Step.Stopped }));
        await _scene.AssertTheNextCasePassesAsync<TRig>();
    }

    /// <summary>A qualification that fails does the same at once, also when it ends with a word of NUnit's.</summary>
    [Test]
    public async Task AQualificationThatFails_FailsTheCase_AndStopsTheRig([Values] bool withAnIgnore)
    {
        _scene.Rig.Qualify = _ => throw EndingOf(withAnIgnore);

        (await _scene.RunAsync<PinsRig>()).AssertFailedSaying(CheckEnding.OwnWords);

        Assert.That(_scene.Rig.Steps, Is.EqualTo(new[] { Step.Built, Step.Qualified, Step.Stopped }));
        Assert.That(CheckRows, Is.Empty, "the time of a check that never began");
        await _scene.AssertTheNextCasePassesAsync<PinsRig>();
    }

    /// <summary>
    /// A check that hangs fails its case at the rig's own deadline and not before, and the rig is stopped. One that
    /// ends when it is told to leaves nothing running, so the part may be used again.
    /// </summary>
    [TestCase(20, TypeArgs = [typeof(PinsRig)])]
    [TestCase(11, TypeArgs = [typeof(OtherPinsRig)])]
    public async Task TheCheck_IsBoundedByTheRigsOwnDeadline<TRig>(int seconds) where TRig : class, IBenchRig, new()
    {
        var deadline = TimeSpan.FromSeconds(seconds);

        var running = _scene.StartAsync<TRig>(token => Task.Delay(Timeout.InfiniteTimeSpan, token));
        await _scene.Clock.UntilWaitedForAsync(deadline);
        AssertItGetsTo(WholeCase[..3]);
        _scene.Clock.Advance(deadline - Tick);
        await Task.Delay(Moment);
        Assert.That(_scene.Rig.Steps, Is.EqualTo(WholeCase[..3]), "before the deadline");

        _scene.Clock.Advance(Tick);
        var result = await _scene.InTimeAsync(running);

        result.AssertFailedSaying($"the check of {typeof(TRig).Name} hadn't ended at its deadline of {deadline}");
        Assert.That(_scene.Rig.Steps, Is.EqualTo(WholeCase));
        Assert.That(CheckRows.Select(row => (row.Observed >= seconds * 1000, row.Expected)),
            Is.EqualTo(new (bool, decimal?)[] { (true, seconds * 1000) }));
        await _scene.AssertTheNextCasePassesAsync<TRig>();
    }

    /// <summary>
    /// However a check ends, one row says how long it took beside how long it might. That is the check's time alone,
    /// and a change of the time of day can't move it.
    /// </summary>
    [TestCaseSource(typeof(CheckEnding), nameof(CheckEnding.Cases))]
    public async Task TheChecksOwnTime_IsWrittenDown_HoweverItEnds(CheckEnding ending)
    {
        _scene.Rig.Qualify = _ => Do(() => _scene.Clock.Advance(TimeSpan.FromSeconds(1)));
        _scene.Rig.Stop = _ => Do(() => _scene.Clock.Advance(TimeSpan.FromSeconds(1)));

        await _scene.RunAsync<PinsRig>(token =>
        {
            _scene.Clock.Advance(TimeSpan.FromSeconds(2.5));
            _scene.Clock.Jump(TimeSpan.FromHours(1));
            return ending.Check(token);
        });

        Assert.That(CheckRows.Select(row => (row.CaseId, row.Unit, row.Expected, row.Observed, row.Verdict)),
            Is.EqualTo(new (string, string, decimal?, decimal?, BenchVerdict?)[]
            {
                (BenchCase.CaseId, "ms", 20_000, 2_500, null)
            }));
    }

    /// <summary>On whatever thread a check runs, it knows its test and writes in that one's output.</summary>
    [Test]
    public async Task TheCheck_HasTheTestsOwnContext()
    {
        string? seen = null;

        var result = await _scene.RunAsync<PinsRig>(_ => Do(() =>
        {
            seen = TestContext.CurrentContext.Test.FullName;
            TestContext.Out.WriteLine(CheckEnding.OwnWords);
        }));

        Assert.That(seen, Is.EqualTo(TestContext.CurrentContext.Test.FullName));
        Assert.That(result.Output, Does.Contain(CheckEnding.OwnWords));
    }

    /// <summary>
    /// The file of a run has no room for a comma in a name, and a test with two arguments has one. So a case goes by
    /// the name with another mark in its place, in the rows and in what spent a part.
    /// </summary>
    [TestCase(1, 2)]
    public async Task ATestNameWithAComma_StillGetsItsRows(int first, int second)
    {
        string id = $"{typeof(BenchCaseTests).FullName}.ATestNameWithAComma_StillGetsItsRows({first};{second})";
        _scene.Rig.Stop = _ => throw new IOException();

        await _scene.RunAsync<PinsRig>();
        var next = await _scene.RunAsync<PinsRig>();

        Assert.That(_scene.Rows.Select(row => row.CaseId).Distinct(), Is.EqualTo(new[] { id }));
        Assert.That(next.Message, Is.EqualTo($"spent by {id}: StopFailed"));
    }

    /// <summary>A check may end in any way it likes. The rig is stopped after it, and its own word stands.</summary>
    [TestCaseSource(typeof(CheckEnding), nameof(CheckEnding.Cases))]
    public async Task HoweverACheckEnds_TheRigIsStopped_AndItsWordStands(CheckEnding ending)
    {
        var result = await _scene.RunAsync<PinsRig>(ending.Check);

        Assert.That((result.Status, result.Message.Contains(CheckEnding.OwnWords)),
            Is.EqualTo((ending.Alone, ending.HasWords)));
        Assert.That(_scene.Rig.Steps, Is.EqualTo(WholeCase));
        await _scene.AssertTheNextCasePassesAsync<PinsRig>();
    }

    /// <summary>
    /// Somebody else on the part during the case leaves nothing to say, and he is named. A failure stays a failure,
    /// also one that was only recorded.
    /// </summary>
    [TestCaseSource(typeof(CheckEnding), nameof(CheckEnding.Cases))]
    public async Task AnOutsiderDuringTheCase_NeverSoftensAFailure(CheckEnding ending)
    {
        _scene.Rig.Stop = _ => Do(() => _scene.Planted.EndProcess(Other));

        var result = await _scene.RunAsync<PinsRig>(token =>
        {
            _scene.HoldThePins(Other);
            return ending.Check(token);
        });

        var expected = ending.Alone == TestStatus.Failed ? TestStatus.Failed : TestStatus.Inconclusive;
        string named = expected == TestStatus.Failed ? result.Output : result.Message;
        Assert.That((result.Status, result.Message.Contains(CheckEnding.OwnWords)),
            Is.EqualTo((expected, ending.HasWords)));
        Assert.That(named, Does.Contain("the device was held: pid 202"));
        await _scene.AssertTheNextCasePassesAsync<PinsRig>();
    }

    /// <summary>What the rig holds while it runs, itself or through its own child, stands in nobody's way.</summary>
    [Test]
    public async Task AChildOfTheRigDuringTheCase_KeepsThePass()
    {
        _scene.Rig.Stop = _ => Do(() =>
        {
            _scene.Planted.EndProcess(Child);
            _scene.Planted.WriteProcess(Runner, "runner");
        });

        var result = await _scene.RunAsync<PinsRig>(_ => Do(() =>
        {
            _scene.HoldThePins(Child, isTheRunnersChild: true);
            _scene.HoldThePins(Runner);
        }));

        Assert.That((result.Status, result.Message), Is.EqualTo((TestStatus.Passed, "")));
        await _scene.AssertTheNextCasePassesAsync<PinsRig>();
    }

    /// <summary>A case waits for the one before it to be over, its stop too, before it builds anything.</summary>
    [Test]
    public async Task TwoBenchCases_NeverOverlap()
    {
        var first = _scene.StartAsync<PinsRig>(_ => _held.Task);
        var second = _scene.StartAsync<CameraRig>();
        AssertItGetsTo(WholeCase[..3]);
        await Task.Delay(Moment);
        Assert.That(_scene.Rig.Steps, Is.EqualTo(WholeCase[..3]), "while the first one runs");

        _held.SetResult();
        await _scene.InTimeAsync(first);
        await _scene.InTimeAsync(second);

        Assert.That(_scene.Rig.Steps, Is.EqualTo(WholeCase.Concat(WholeCase)));
    }

    /// <summary>
    /// A waiting case asks whether it may start only when its turn comes. So one that waited behind a bad stop finds
    /// the part spent.
    /// </summary>
    [Test]
    public async Task ACaseThatWaited_FindsThePartSpent()
    {
        _scene.Rig.Stop = _ => throw new IOException();
        var first = _scene.StartAsync<PinsRig>(_ => _held.Task);
        var second = _scene.StartAsync<PinsRig>();
        _held.SetResult();
        await _scene.InTimeAsync(first);
        var result = await _scene.InTimeAsync(second);

        Assert.That((result.Message, _scene.RigsBuilt),
            Is.EqualTo(($"spent by {BenchCase.CaseId}: StopFailed", 1)));
    }

    /// <summary>A case that gives up while it waits lets nobody else in, since it never had the turn.</summary>
    [Test]
    public async Task AGivenUpWait_LetsNobodyIn()
    {
        using var caller = new CancellationTokenSource();
        var first = _scene.StartAsync<PinsRig>(_ => _held.Task);
        var givenUp = _scene.StartAsync<PinsRig>(cancellationToken: caller.Token);
        var third = _scene.StartAsync<PinsRig>();
        await caller.CancelAsync();
        Assert.That((await _scene.InTimeAsync(givenUp)).Status, Is.EqualTo(TestStatus.Failed));
        AssertItGetsTo(WholeCase[..3]);
        await Task.Delay(Moment);
        Assert.That(_scene.Rig.Steps, Is.EqualTo(WholeCase[..3]), "while the first one runs");

        _held.SetResult();
        await _scene.InTimeAsync(first);
        Assert.That((await _scene.InTimeAsync(third)).Status, Is.EqualTo(TestStatus.Passed));
    }

    /// <summary>Whatever became of a case, each reading it came to is in its rows and in the test's output.</summary>
    [TestCaseSource(nameof(CasesToWriteDown))]
    public async Task TheReadings_AreWrittenDown_WhateverBecameOfTheCase(
        Action<BenchCaseScene> arrange, Func<CancellationToken, Task>? check, string[] moments)
    {
        arrange(_scene);

        var result = await _scene.RunAsync<PinsRig>(check);

        string[] told =
            [.. new[] { "before", "during", "after" }.Where(moment => result.Output.Contains($"holders {moment}, "))];
        Assert.That(_scene.Rows.Except(CheckRows).Select(row => row.Instrument.Split(' ')[^1]).Distinct(),
            Is.EqualTo(moments), "rows");
        Assert.That(_scene.Rows.Select(row => row.CaseId), Is.All.EqualTo(BenchCase.CaseId));
        Assert.That(told, Is.EqualTo(moments), "in words");
    }

    /// <summary>
    /// A row that can't be written fails its case, after the rig has stopped and with the check's own failure kept. The
    /// words are in the test's output all the same.
    /// </summary>
    [Test]
    public async Task ARowThatCantBeWritten_FailsTheCase_OnceItsRigHasStopped([Values] bool afterAFailure)
    {
        _scene.WriteRow = _ => throw new IOException("no room for the row");

        var result = await _scene.RunAsync<PinsRig>(afterAFailure ? _ => throw EndingOf(withAnIgnore: false) : null);

        result.AssertFailedSaying("the case's readings couldn't be written down", "no room for the row",
            afterAFailure ? CheckEnding.OwnWords : "");
        Assert.That(result.Output, Does.Contain("holders after, "));
        Assert.That(_scene.Rig.Steps, Is.EqualTo(WholeCase));
        _scene.WriteRow = _scene.KeepRow;
        await _scene.AssertTheNextCasePassesAsync<PinsRig>();
    }

    /// <summary>
    /// A reading that throws never skips the stop, and never lets the case pass. After the stop nobody then knows
    /// whether the part is free, so it is spent.
    /// </summary>
    [Test]
    public async Task AReadThatThrows_FailsTheCase_AndSkipsNothing([Values] bool isAfterTheStop)
    {
        string pins = _scene.Planted.PathOf(Pins);
        List<string> nodes = [pins];
        _scene.Rig.Nodes = _ => nodes;

        // A node with no name can't be followed, and the reader doesn't expect one.
        _scene.Rig.Stop = _ => Do(() => nodes[0] = isAfterTheStop ? "" : pins);
        var result = await _scene.RunAsync<PinsRig>(_ => Do(() => nodes[0] = isAfterTheStop ? pins : ""));

        result.AssertFailedSaying("couldn't be read");
        Assert.That(_scene.Rig.Steps, Is.EqualTo(WholeCase));
        if (isAfterTheStop) await _scene.AssertItIsSpentAsync<PinsRig>(SpentReason.HeldAfterCase);
        else await _scene.AssertTheNextCasePassesAsync<PinsRig>();
    }

    /// <summary>A case never needs its caller's own thread to go on, so a test may block that until it ends.</summary>
    [Test]
    public async Task ACase_NeverGoesBackToItsCallersThread()
    {
        var before = SynchronizationContext.Current;
        var callers = new CountingContext();
        _scene.Rig.Qualify = _ => _held.Task;
        _scene.Rig.HasCallsRunning = () => true;

        SynchronizationContext.SetSynchronizationContext(callers);
        var running = _scene.StartAsync<PinsRig>();
        SynchronizationContext.SetSynchronizationContext(before);
        _held.SetResult();
        await _scene.InTimeAsync(running);

        Assert.That((_scene.Rig.Steps.Count, callers.Posts), Is.EqualTo((WholeCase.Length, 0)));
    }

    /// <summary>The run's own case is behind the run's own gate, which is shut when no bench run was started.</summary>
    [Test]
    public void TheRunsOwnCase_IsBehindTheRunsGate()
    {
        if (BenchGate.ForTheRun.IsOpenFor(PinsRig.Part, out _)) Assert.Ignore("This is a bench run.");

        Assert.ThrowsAsync<IgnoreException>(() => BenchCase.ForTheRun.RunAsync<PinsRig>((_, _) => Task.CompletedTask));
        Assert.That(_scene.Rig.Steps, Is.Empty);
    }

    /// <summary>Holds that the rigs come this far in time, since each step may wait for a free thread.</summary>
    private void AssertItGetsTo(params Step[] steps) =>
        Assert.That(() => _scene.Rig.Steps.ToArray(),
            Is.EqualTo(steps).After((int)WaitedClock.Patience.TotalMilliseconds, 1), "in time");

    /// <summary>What a case can come to, and the moments whose readings it got to.</summary>
    private static IEnumerable<TestCaseData> CasesToWriteDown()
    {
        string[] all = ["before", "during", "after"];
        Func<CancellationToken, Task> failing = _ => throw EndingOf(withAnIgnore: false);

        yield return Case("the gate is shut", scene => scene.IsShut = true, null, []);
        yield return Case("it may not start", scene => scene.HoldThePins(Other), null, ["before"]);
        yield return Case("its rig breaks", scene => scene.Rig.Build = () => throw EndingOf(withAnIgnore: false), null,
            ["before", "after"]);
        yield return Case("its rig doesn't qualify", scene => scene.Rig.Qualify = failing, null, all);
        yield return Case("it passes", _ => { }, null, all);
        yield return Case("its check fails", _ => { }, failing, all);
        yield return Case("its check is ignored", _ => { }, _ => throw EndingOf(withAnIgnore: true), all);
        yield return Case("its rig doesn't stop", scene => scene.Rig.Stop = failing, null, all);

        static TestCaseData Case(string name, Action<BenchCaseScene> arrange, Func<CancellationToken, Task>? check,
            string[] moments) => new TestCaseData(arrange, check, moments).SetArgDisplayNames(name);
    }

    /// <summary>What somebody who can't go on ends with, a plain failure or NUnit's word to ignore the test.</summary>
    private static Exception EndingOf(bool withAnIgnore) =>
        withAnIgnore ? new IgnoreException(CheckEnding.OwnWords) : new IOException(CheckEnding.OwnWords);

    /// <summary>Does something at once, as work that waits for nothing.</summary>
    private static Task Do(Action act)
    {
        act();
        return Task.CompletedTask;
    }

    /// <summary>Puts this in the way of a case.</summary>
    private void Plant(Obstacle obstacle)
    {
        switch (obstacle)
        {
            case Obstacle.ShutGate:
                _scene.IsShut = true;
                _scene.Rig.Nodes = _ => throw new DirectoryNotFoundException();
                return;

            case Obstacle.SpentPart:
                _scene.Spent.Mark(BenchPart.Presence, SpentReason.StopFailed, "case-1");
                return;

            case Obstacle.NoTime:
                return;

            case Obstacle.HeldNode:
                _scene.HoldThePins(Other);
                return;

            case Obstacle.NoNodes:
                _scene.Rig.Nodes = _ => [];
                return;

            default:
                throw new ArgumentOutOfRangeException(nameof(obstacle));
        }
    }
}
