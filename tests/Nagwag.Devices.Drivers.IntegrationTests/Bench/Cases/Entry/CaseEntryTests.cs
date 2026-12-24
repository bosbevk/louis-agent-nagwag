using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Bounds;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Fakes;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;
using static Nagwag.Devices.Drivers.IntegrationTests.Bench.Fakes.PlantedProcesses;

namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.Cases.Entry;

/// <summary>
/// A bench case starts only through an open gate, with a part this run may still drive, three deadlines that end, and
/// nobody else on the device. The first of these that isn't so ends the case, with NUnit's own word for it.
/// </summary>
/// <remarks>
/// In each test everything that is asked later is wrong as well, so a question asked too soon shows by its answer.
/// </remarks>
[Category("Integration")]
public sealed class CaseEntryTests
{
    private const string RunVariable = "NAGWAG_BENCH_RUN";
    private const string RunWord = "eye";
    private const string MadeUpMark = "not-a-board";

    private const int Other = 202;

    /// <summary>How long after the first look at the holders the second one comes.</summary>
    private static readonly TimeSpan SecondLookAfter = TimeSpan.FromMilliseconds(200);

    /// <summary>How long, in real time, something that should happen may take on a slow machine.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private string? _word;
    private SpentParts _spent = null!;
    private PlantedProcesses _planted = null!;
    private FakeTimeProvider _clock = null!;
    private HolderReads _reads = null!;

    /// <summary>An open gate, no part spent, and nobody but the runner on the pins.</summary>
    [SetUp]
    public void SetEverythingRight()
    {
        _word = RunWord;
        _spent = new SpentParts();
        _planted = new PlantedProcesses();
        _clock = new FakeTimeProvider();
        _reads = new HolderReads(_planted.PathOf("proc"), Runner, () => [_planted.PathOf(Pins)], _clock);
    }

    /// <summary>The copy goes once the test is done.</summary>
    [TearDown]
    public void RemoveTheCopy() => _planted.Dispose();

    /// <summary>
    /// With nothing in its way a case may start, also when another part was spent. The reading that let it start is
    /// kept.
    /// </summary>
    [Test]
    public async Task WithNothingInItsWay_ACaseMayStart()
    {
        _spent.Mark(BenchPart.Camera, SpentReason.StopFailed, "case-1");

        var outcome = await OutcomeOfAsync(EnterAsync<PresenceRig>());

        Assert.That(outcome, Is.EqualTo((ResultState.Success, "")));
        Assert.That(_reads.Before, Is.Not.Null);
    }

    /// <summary>A shut gate ignores the case and says what is missing, and nobody looks at the device.</summary>
    [Test]
    public async Task AShutGate_IgnoresTheCase_AndNoHolderIsRead()
    {
        _word = null;
        _spent.Mark(BenchPart.Presence, SpentReason.StopFailed, "case-1");
        HoldThePins();

        var outcome = await OutcomeOfAsync(EnterAsync<NoTimeToQualify>());

        Assert.That(outcome, Is.EqualTo((ResultState.Ignored, "NAGWAG_BENCH_RUN isn't eye")));
        Assert.That(_reads.Before, Is.Null, "holders read");
    }

    /// <summary>A part that no exception covers is ignored in the same way.</summary>
    [Test]
    public async Task AnUnlistedPart_IgnoresTheCase_AndNoHolderIsRead()
    {
        _spent.Mark(UnlistedRig.Part, SpentReason.StopFailed, "case-1");
        HoldThePins();

        var outcome = await OutcomeOfAsync(EnterAsync<UnlistedRig>());

        Assert.That(outcome, Is.EqualTo((ResultState.Ignored, "no record 0004 exception covers it")));
        Assert.That(_reads.Before, Is.Null, "holders read");
    }

    /// <summary>
    /// A part spent earlier in the run leaves a case with nothing to say. It names the case that spent the part and
    /// why, in the words a run's README uses.
    /// </summary>
    [TestCase(SpentReason.StopMissedDeadline, "StopMissedDeadline")]
    [TestCase(SpentReason.StopFailed, "StopFailed")]
    [TestCase(SpentReason.CallStillRunning, "CallStillRunning")]
    [TestCase(SpentReason.HeldAfterCase, "HeldAfterCase")]
    public async Task ASpentPart_IsInconclusive_NamingTheReasonAndTheCase(SpentReason reason, string word)
    {
        _spent.Mark(BenchPart.Presence, reason, "case-1");
        HoldThePins();

        var outcome = await OutcomeOfAsync(EnterAsync<NoTimeToQualify>());

        Assert.That(outcome, Is.EqualTo((ResultState.Inconclusive, $"spent by case-1: {word}")));
        Assert.That(_reads.Before, Is.Null, "holders read");
    }

    /// <summary>
    /// A rig that would wait for ever, or not at all, fails its case by its own name, whichever of its three deadlines
    /// is wrong. Nobody looks at the device for it.
    /// </summary>
    [TestCase("00:00:00", "the qualification of NoTimeToQualify", TypeArgs = [typeof(NoTimeToQualify)])]
    [TestCase("00:00:00", "the check of NoTimeToCheck", TypeArgs = [typeof(NoTimeToCheck)])]
    [TestCase("-00:00:01", "the stop of AStopInThePast", TypeArgs = [typeof(AStopInThePast)])]
    [TestCase("-00:00:00.0010000", "the qualification of AnEndlessQualification",
        TypeArgs = [typeof(AnEndlessQualification)])]
    [TestCase("10675199.02:48:05.4775807", "the stop of AStopPastAnyTimer", TypeArgs = [typeof(AStopPastAnyTimer)])]
    public async Task ABadDeadline_FailsTheCase_BeforeAnyHolderIsRead<TRig>(string deadline, string whose)
        where TRig : IBenchRig
    {
        HoldThePins();

        var (state, message) = await OutcomeOfAsync(EnterAsync<TRig>());

        Assert.That(state.Status, Is.EqualTo(TestStatus.Failed));
        Assert.That(message, Does.Contain($"{deadline} isn't a deadline for {whose}"));
        Assert.That(_reads.Before, Is.Null, "holders read");
    }

    /// <summary>A device somebody else has leaves the case with nothing to say but who that is.</summary>
    [Test]
    public async Task ANodeHeldBefore_IsInconclusive_NamingTheHolder()
    {
        HoldThePins();

        var outcome = await OutcomeOfAsync(EnterAsync<PresenceRig>());

        Assert.That(outcome, Is.EqualTo(
            (ResultState.Inconclusive, $"the device was held: pid 202 (python3) holds {_planted.PathOf(Pins)}")));
        Assert.That(_reads.Before, Is.Not.Null, "the reading is kept");
    }

    /// <summary>A process that wouldn't say what it holds stops the case too, and isn't called a holder.</summary>
    [Test]
    public async Task SomethingUnreadBefore_IsInconclusive_AndIsNotCalledHeld()
    {
        _planted.WriteUnreadProcess(Other, "python3");

        var entering = EnterAsync<PresenceRig>();
        _clock.Advance(SecondLookAfter);
        var outcome = await OutcomeOfAsync(entering);

        Assert.That(outcome, Is.EqualTo((ResultState.Inconclusive,
            "it couldn't be told whether the device was held: what pid 202 (python3) holds couldn't be read")));
        Assert.That(_reads.Before, Is.Not.Null, "the reading is kept");
    }

    /// <summary>
    /// The wait for a second look never needs its caller's own thread. So a test that blocks that thread until the case
    /// is let in, as one that expects a failure does, isn't stuck for good.
    /// </summary>
    [Test]
    public async Task TheEntry_NeverGoesBackToItsCallersThread()
    {
        var before = SynchronizationContext.Current;
        var callers = new CountingContext();
        _planted.WriteUnreadProcess(Other, "python3");

        SynchronizationContext.SetSynchronizationContext(callers);
        var entering = EnterAsync<PresenceRig>();
        SynchronizationContext.SetSynchronizationContext(before);
        bool waited = !entering.IsCompleted;
        _clock.Advance(SecondLookAfter);
        await OutcomeOfAsync(entering);

        Assert.That((waited, callers.Posts), Is.EqualTo((true, 0)));
    }

    /// <summary>Asks whether a case of this rig may start.</summary>
    private Task EnterAsync<TRig>() where TRig : IBenchRig
    {
        var gate = new BenchGate(name => name == RunVariable ? _word : MadeUpMark, mark => mark == MadeUpMark);
        return new CaseEntry(gate, _spent).EnterAsync<TRig>(_reads);
    }

    /// <summary>Has a process nobody of the runner's started hold the pins.</summary>
    private void HoldThePins() => _planted.WriteProcess(Other, "python3", mapped: [_planted.PathOf(Pins)]);

    /// <summary>What NUnit makes of a case that ends like this, and the words it gives with it.</summary>
    private static async Task<(ResultState State, string Message)> OutcomeOfAsync(Task entering)
    {
        await Task.WhenAny(entering, Task.Delay(Patience)).ConfigureAwait(false);
        Assert.That(entering.IsCompleted, "in time, the case is let in or ended");

        try
        {
            await entering.ConfigureAwait(false);
            return (ResultState.Success, "");
        }
        catch (Exception ending)
        {
            // Caught here, or this test itself would be the one that is ignored. NUnit then says what it would be.
            var result = TestExecutionContext.CurrentContext.CurrentTest.MakeTestResult();
            result.RecordException(ending);
            return (result.ResultState, result.Message);
        }
    }

    /// <summary>
    /// What every pretend rig here says of itself where it says nothing else. Nothing it does as a rig is ever asked
    /// for.
    /// </summary>
    private interface IPretendRig : IBenchRig
    {
        static BenchPart IBenchRig.Part => BenchPart.Presence;

        static TimeSpan IBenchRig.QualifyDeadline => TimeSpan.FromSeconds(3);

        static TimeSpan IBenchRig.WholeCheckDeadline => TimeSpan.FromSeconds(20);

        static TimeSpan IBenchRig.StopDeadline => TimeSpan.FromSeconds(6);

        bool IBenchRig.HasCallsRunning => throw new NotSupportedException();

        static IReadOnlyList<string> IBenchRig.Nodes(string deviceRoot) => throw new NotSupportedException();

        Task IBenchRig.QualifyAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        Task IBenchRig.StopAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    // Each rig is abstract, so an entry that asked for one it could build wouldn't even compile.

    /// <summary>A rig with nothing wrong.</summary>
    private abstract class PresenceRig : IPretendRig;

    /// <summary>A rig of a part no exception lets on the bench, with a wrong deadline besides.</summary>
    private abstract class UnlistedRig : IPretendRig
    {
        /// <summary>A part that isn't on the gate's list, as a new one is until a record lets it in.</summary>
        public static BenchPart Part => (BenchPart)99;

        /// <summary>No time at all.</summary>
        public static TimeSpan StopDeadline => TimeSpan.Zero;
    }

    /// <summary>A rig whose driver gets no time to prove its hardware.</summary>
    private abstract class NoTimeToQualify : IPretendRig
    {
        /// <summary>No time at all.</summary>
        public static TimeSpan QualifyDeadline => TimeSpan.Zero;
    }

    /// <summary>A rig that leaves no time to check anything on it.</summary>
    private abstract class NoTimeToCheck : IPretendRig
    {
        /// <summary>No time at all.</summary>
        public static TimeSpan WholeCheckDeadline => TimeSpan.Zero;
    }

    /// <summary>A rig that should have stopped before it was asked to.</summary>
    private abstract class AStopInThePast : IPretendRig
    {
        /// <summary>Less than no time.</summary>
        public static TimeSpan StopDeadline => TimeSpan.FromSeconds(-1);
    }

    /// <summary>A rig whose driver may take for ever to prove its hardware.</summary>
    private abstract class AnEndlessQualification : IPretendRig
    {
        /// <summary>What .NET takes for no end at all.</summary>
        public static TimeSpan QualifyDeadline => Timeout.InfiniteTimeSpan;
    }

    /// <summary>A rig that may take longer to stop than any timer waits.</summary>
    private abstract class AStopPastAnyTimer : IPretendRig
    {
        /// <summary>The longest time there is.</summary>
        public static TimeSpan StopDeadline => TimeSpan.MaxValue;
    }
}
