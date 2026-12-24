using System.Collections.Concurrent;
using LouisAgent.Choices;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Bounds;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Cases;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Measurements;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;

namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.Fakes;

/// <summary>
/// Everything around a bench case, with no Pi: an open gate, no part spent, free nodes, a clock that stands still and a
/// rig that does as it is told.
/// </summary>
public sealed class BenchCaseScene : IDisposable
{
    private const string RunVariable = "NAGWAG_BENCH_RUN";
    private const string RunWord = "eye";
    private const string MadeUpMark = "not-a-board";

    /// <summary>Sets the scene, and hands every rig built from now on its script.</summary>
    public BenchCaseScene()
    {
        PretendRig.Current = Rig;
        WriteRow = KeepRow;

        var gate = new BenchGate(ReadVariable, mark => mark == MadeUpMark);
        Case = new BenchCase(gate, Spent, row => WriteRow(row), Planted.PathOf("proc"), Planted.PathOf("dev"),
            PlantedProcesses.Runner, Clock);
    }

    /// <summary>What the tests run their checks through.</summary>
    public BenchCase Case { get; }

    /// <summary>Whether the gate is shut, for want of the run's word.</summary>
    public bool IsShut { get; set; }

    /// <summary>The parts spent in this scene.</summary>
    public SpentParts Spent { get; } = new();

    /// <summary>The processes there are, and the nodes they may hold.</summary>
    public PlantedProcesses Planted { get; } = new();

    /// <summary>The clock every deadline and every second look waits on.</summary>
    public WaitedClock Clock { get; } = new();

    /// <summary>What every rig here does.</summary>
    public PretendRig.Script Rig { get; } = new();

    /// <summary>How many rigs somebody began to build.</summary>
    public int RigsBuilt => Rig.Steps.Count(step => step == PretendRig.Step.Built);

    /// <summary>The rows written so far.</summary>
    public ConcurrentQueue<MeasurementRow> Rows { get; } = [];

    /// <summary>What becomes of a row. A test may refuse one.</summary>
    public Action<MeasurementRow> WriteRow { get; set; }

    /// <summary>The planted processes go.</summary>
    public void Dispose() => Planted.Dispose();

    /// <summary>Keeps a row, but refuses one that the run's file couldn't take.</summary>
    public void KeepRow(MeasurementRow row)
    {
        _ = row.WriteAsLine();
        Rows.Enqueue(row);
    }

    /// <summary>
    /// Starts a case, with a check that only passes if none is given. Its answer is what NUnit would make of a test
    /// that did just this.
    /// </summary>
    public async Task<Result> StartAsync<TRig>(Func<CancellationToken, Task>? check = null,
        CancellationToken cancellationToken = default) where TRig : class, IBenchRig, new()
    {
        // In a context of its own, or this test would take the case's asserts for its own.
        using var context = new TestExecutionContext.IsolatedContext();
        var result = TestExecutionContext.CurrentContext.CurrentResult;
        try
        {
            await Case.RunAsync<TRig>(CheckAsync, cancellationToken).ConfigureAwait(false);

            // NUnit passes a test that ends quietly, unless a failed assert was recorded on the way.
            result.SetResult(ResultState.Success);
            if (result.AssertionResults.Count > 0) result.RecordTestCompletion();
        }
        catch (Exception ending)
        {
            result.RecordException(ending);
        }

        return new Result(result.ResultState.Status, result.Message, result.Output);

        Task CheckAsync(TRig rig, CancellationToken token)
        {
            Rig.Steps.Enqueue(PretendRig.Step.Checked);
            return check?.Invoke(token) ?? Task.CompletedTask;
        }
    }

    /// <summary>
    /// Waits for a case that should end, and lets the time for any second look pass on the way. A hang fails by its
    /// name.
    /// </summary>
    public async Task<Result> InTimeAsync(Task<Result> running)
    {
        long startedAt = TimeProvider.System.GetTimestamp();
        while (!running.IsCompleted && TimeProvider.System.GetElapsedTime(startedAt) < WaitedClock.Patience)
        {
            if (Clock.TryNotice(HolderReads.SecondLookAfter)) Clock.Advance(HolderReads.SecondLookAfter);
            await Task.Delay(1).ConfigureAwait(false);
        }

        Assert.That(running.IsCompleted, "in time, the case ends");
        return await running.ConfigureAwait(false);
    }

    /// <summary>Runs a case to its end.</summary>
    public Task<Result> RunAsync<TRig>(Func<CancellationToken, Task>? check = null)
        where TRig : class, IBenchRig, new() => InTimeAsync(StartAsync<TRig>(check));

    /// <summary>Has a process hold the pins. One that isn't the runner's child was started by nobody here.</summary>
    public void HoldThePins(int pid, bool isTheRunnersChild = false) =>
        Planted.WriteProcess(pid, "python3", isTheRunnersChild ? PlantedProcesses.Runner : PlantedProcesses.First,
            mapped: [Planted.PathOf(PlantedProcesses.Pins)]);

    /// <summary>Holds that the part was spent for this by a case of this test, so the next one builds no rig.</summary>
    public async Task AssertItIsSpentAsync<TRig>(SpentReason reason) where TRig : class, IBenchRig, new()
    {
        int builtBefore = RigsBuilt;
        var next = await RunAsync<TRig>().ConfigureAwait(false);

        Assert.That((next.Status, next.Message),
            Is.EqualTo((TestStatus.Inconclusive, $"spent by {BenchCase.CaseId}: {reason.Wire()}")));
        Assert.That(RigsBuilt, Is.EqualTo(builtBefore), "rigs built");
    }

    /// <summary>Holds that nothing is left in the way of a next case, over a rig that does nothing wrong.</summary>
    public async Task AssertTheNextCasePassesAsync<TRig>() where TRig : class, IBenchRig, new()
    {
        Rig.DoNothingWrong();
        var next = await RunAsync<TRig>().ConfigureAwait(false);

        Assert.That((next.Status, next.Message), Is.EqualTo((TestStatus.Passed, "")));
    }

    /// <summary>What the environment of a bench run holds, but for the word when the gate is shut.</summary>
    private string? ReadVariable(string name) => name switch
    {
        RunVariable when IsShut => null,
        RunVariable => RunWord,
        _ => MadeUpMark
    };

    /// <summary>What a test came to, what NUnit says with it, and what the test wrote.</summary>
    public sealed record Result(TestStatus Status, string Message, string Output)
    {
        /// <summary>Holds that the test failed, and says all of this.</summary>
        public void AssertFailedSaying(params string[] words)
        {
            Assert.That(Status, Is.EqualTo(TestStatus.Failed), Message);
            foreach (string word in words) Assert.That(Message, Does.Contain(word));
        }
    }
}
