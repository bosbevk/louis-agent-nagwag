using LouisAgent.Choices;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Bounds;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Cases.Entry;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Measurements;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Ownership;

namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.Cases;

/// <summary>
/// Runs a check on a real part, one at a time for the whole run. However the check ends, the part is left stopped and
/// free, or no later case of the run gets it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class BenchCase
{
    /// <summary>What to look for by hand once a camera's stop went wrong, since only the camera has children.</summary>
    private const string ChildMayHoldIt = ", and a child the driver couldn't reap may still hold it";

    private readonly SemaphoreSlim _turn = new(1, 1);
    private readonly CaseEntry _entry;
    private readonly SpentParts _spent;
    private readonly Action<MeasurementRow> _writeRow;
    private readonly string _procRoot;
    private readonly string _deviceRoot;
    private readonly int _ownPid;
    private readonly TimeProvider _time;

    /// <summary>One that is told where the processes and the devices are, and who it is itself.</summary>
    internal BenchCase(BenchGate gate, SpentParts spent, Action<MeasurementRow> writeRow, string procRoot,
        string deviceRoot, int ownPid, TimeProvider time)
    {
        _entry = new CaseEntry(gate, spent);
        _spent = spent;
        _writeRow = writeRow;
        _procRoot = procRoot;
        _deviceRoot = deviceRoot;
        _ownPid = ownPid;
        _time = time;
    }

    /// <summary>The run's own, over this machine. Every test that drives a part goes through this one.</summary>
    public static BenchCase ForTheRun { get; } = new(BenchGate.ForTheRun, SpentParts.ForTheRun,
        BenchMeasurements.ForTheRun.Append, "/proc", "/dev", Environment.ProcessId, TimeProvider.System);

    /// <summary>
    /// What a case goes by everywhere, which is the whole name NUnit gives its test. The run's file has no room for a
    /// comma in it, so each becomes a semicolon.
    /// </summary>
    internal static string CaseId => TestContext.CurrentContext.Test.FullName.Replace(',', ';');

    /// <summary>Which time this is that NUnit runs the same test, from 0.</summary>
    private static int Repeat => TestContext.CurrentContext.CurrentRepeatCount;

    /// <summary>
    /// Waits for its turn, has a new rig prove its hardware, runs the check on it and stops it. It throws what makes
    /// NUnit give the test this case's outcome, so nothing may come after it in a test.
    /// </summary>
    public async Task RunAsync<TRig>(Func<TRig, CancellationToken, Task> check,
        CancellationToken cancellationToken = default) where TRig : class, IBenchRig, new()
    {
        // Nothing is asked before its turn, or the case before it could still change the answer.
        await _turn.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var outcome = await RunInTurnAsync(check, cancellationToken).ConfigureAwait(false);
            outcome.Settle();
        }
        finally
        {
            _turn.Release();
        }
    }

    /// <summary>Runs the case if it may start, and writes down its readings whatever came of it.</summary>
    private async Task<CaseOutcome> RunInTurnAsync<TRig>(Func<TRig, CancellationToken, Task> check,
        CancellationToken cancellationToken) where TRig : class, IBenchRig, new()
    {
        var outcome = new CaseOutcome();
        var reads = HolderReads.For<TRig>(_procRoot, _deviceRoot, _ownPid, _time);
        bool mayStart = false;
        try
        {
            await _entry.EnterAsync<TRig>(reads).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            mayStart = true;
        }
        catch (Exception refusal)
        {
            outcome.EndWith(refusal);
        }

        if (mayStart) await DriveAsync(check, reads, outcome, cancellationToken).ConfigureAwait(false);

        WriteDown(reads, outcome);
        return outcome;
    }

    /// <summary>
    /// Builds the rig, has it checked, stops it and finds out what it left behind. Nothing that goes wrong on the way
    /// is thrown, so no step after it is skipped.
    /// </summary>
    private async Task DriveAsync<TRig>(Func<TRig, CancellationToken, Task> check, HolderReads reads,
        CaseOutcome outcome, CancellationToken cancellationToken) where TRig : class, IBenchRig, new()
    {
        // This case's own, so a call of an earlier case that still runs is never held against this part.
        var bound = new BenchBound(_time);

        var rig = Build<TRig>(outcome);
        if (rig is not null)
        {
            if (await QualifyAsync(rig, bound, outcome, cancellationToken).ConfigureAwait(false))
                await CheckAsync(rig, check, bound, outcome, cancellationToken).ConfigureAwait(false);
            await ReadDuringAsync(reads, outcome).ConfigureAwait(false);
            await StopAsync(rig, bound, outcome).ConfigureAwait(false);
        }

        // A rig that broke while it was built may have left something too.
        await LookForLateCallsAsync(rig, bound, outcome).ConfigureAwait(false);
        await ReadAfterAsync<TRig>(reads, outcome).ConfigureAwait(false);
    }

    /// <summary>A new rig, or none when it couldn't be built.</summary>
    private static TRig? Build<TRig>(CaseOutcome outcome) where TRig : class, IBenchRig, new()
    {
        try
        {
            return new TRig();
        }
        catch (Exception failure)
        {
            outcome.Fail($"{typeof(TRig).Name} couldn't be built", failure);
            return null;
        }
    }

    /// <summary>Whether the rig could prove its hardware in its time. A check may have it only then.</summary>
    private static async Task<bool> QualifyAsync<TRig>(
        TRig rig, BenchBound bound, CaseOutcome outcome, CancellationToken cancellationToken) where TRig : IBenchRig
    {
        string call = $"the qualification of {typeof(TRig).Name}";
        try
        {
            await bound.RunAsync(rig.QualifyAsync, TRig.QualifyDeadline, cancellationToken, call).ConfigureAwait(false);
            return true;
        }
        catch (Exception failure)
        {
            outcome.Fail($"{call} failed", failure);
            return false;
        }
    }

    /// <summary>
    /// Runs the check until it ends or its time is up, and keeps how long that took. One whose time is up is told to
    /// end, and what it still says after that is no longer heard.
    /// </summary>
    private async Task CheckAsync<TRig>(TRig rig, Func<TRig, CancellationToken, Task> check, BenchBound bound,
        CaseOutcome outcome, CancellationToken cancellationToken) where TRig : IBenchRig
    {
        string call = $"the check of {typeof(TRig).Name}";
        long startedAt = _time.GetTimestamp();
        try
        {
            await bound.RunAsync(token => check(rig, token), TRig.WholeCheckDeadline, cancellationToken, call)
                .ConfigureAwait(false);
        }
        catch (Exception ending)
        {
            outcome.EndWith(ending);
        }

        // On the clock of the deadline itself, which a change of the time of day can't move.
        var took = _time.GetElapsedTime(startedAt);
        outcome.CheckTime = new MeasurementRow(CaseId, Repeat, _time.GetUtcNow(), "check", "ms")
        {
            Expected = InMilliseconds(TRig.WholeCheckDeadline),
            Observed = InMilliseconds(took)
        };
    }

    /// <summary>A time as a row writes it, to a tenth of a millisecond.</summary>
    private static decimal InMilliseconds(TimeSpan time) => Math.Round((decimal)time.TotalMilliseconds, 1);

    /// <summary>Finds out whether anyone but the rig has the part, while the rig still has it.</summary>
    private static async Task ReadDuringAsync(HolderReads reads, CaseOutcome outcome)
    {
        try
        {
            var reading = await reads.ReadDuringAsync().ConfigureAwait(false);
            if (reading.Verdict.Outcome != HolderVerdict.Answer.Proceed) outcome.Doubt(reading.Explanation);
        }
        catch (Exception failure)
        {
            outcome.Fail("who held the device during the case couldn't be read", failure);
        }
    }

    /// <summary>Stops the rig under its own deadline, which nobody can give up.</summary>
    private async Task StopAsync<TRig>(TRig rig, BenchBound bound, CaseOutcome outcome) where TRig : IBenchRig
    {
        Exception? rigsOwn = null;
        try
        {
            await bound.StopAsync(StopRigAsync, TRig.StopDeadline, $"the stop of {typeof(TRig).Name}")
                .ConfigureAwait(false);
        }
        catch (Exception failure)
        {
            // A timeout that isn't the rig's own is the bound's, at the deadline.
            bool isTooLate = failure is TimeoutException && !ReferenceEquals(failure, rigsOwn);
            string remark = TRig.Part == BenchPart.Camera ? ChildMayHoldIt : "";
            Spend<TRig>(isTooLate ? SpentReason.StopMissedDeadline : SpentReason.StopFailed, remark, failure, outcome);
        }

        async Task StopRigAsync(CancellationToken token)
        {
            try
            {
                await rig.StopAsync(token).ConfigureAwait(false);
            }
            catch (Exception own)
            {
                rigsOwn = own;
                throw;
            }
        }
    }

    /// <summary>Spends the part when a call to it still runs, and one that is just ending gets a moment more.</summary>
    private async Task LookForLateCallsAsync<TRig>(TRig? rig, BenchBound bound, CaseOutcome outcome)
        where TRig : class, IBenchRig
    {
        try
        {
            if (!HasCallsRunning()) return;
            await Task.Delay(HolderReads.SecondLookAfter, _time).ConfigureAwait(false);
            if (HasCallsRunning()) Spend<TRig>(SpentReason.CallStillRunning, "", null, outcome);
        }
        catch (Exception unknown)
        {
            // A rig that can't say is taken for one whose calls still run.
            Spend<TRig>(SpentReason.CallStillRunning, " is assumed, since the rig can't say", unknown, outcome);
        }

        // The rig counts what its check called, and the bound the qualification, the check itself and the stop.
        bool HasCallsRunning() => bound.HasCallsRunning || rig is { HasCallsRunning: true };
    }

    /// <summary>Finds out whether the part was left free, by the runner and by everyone else.</summary>
    private async Task ReadAfterAsync<TRig>(HolderReads reads, CaseOutcome outcome) where TRig : IBenchRig
    {
        try
        {
            var reading = await reads.ReadAfterAsync().ConfigureAwait(false);
            if (reading.Verdict.Outcome == HolderVerdict.Answer.LeftBehind)
            {
                Spend<TRig>(SpentReason.HeldAfterCase, $": {reading.Verdict.Because}", null, outcome);
                return;
            }

            // The next case's first look leaves the runner's own hold out, so only this one could have found it.
            if (reading.MayHideTheRunner)
            {
                string unread = $" is assumed, since nobody can tell what the runner holds. {reading.Explanation}";
                Spend<TRig>(SpentReason.HeldAfterCase, unread.TrimEnd(), null, outcome);
                return;
            }

            if (reading.Verdict.Outcome == HolderVerdict.Answer.HeldByAnother) outcome.Doubt(reading.Explanation);
        }
        catch (Exception unknown)
        {
            // For the same reason a look that broke counts as a hold.
            Spend<TRig>(SpentReason.HeldAfterCase, " is assumed, since that couldn't be read", unknown, outcome);
        }
    }

    /// <summary>Lets no later case of this run have the part, and fails this one for it.</summary>
    private void Spend<TRig>(SpentReason reason, string remark, Exception? cause, CaseOutcome outcome)
        where TRig : IBenchRig
    {
        _spent.Mark(TRig.Part, reason, CaseId);
        outcome.Fail($"{typeof(TRig).Name} wasn't left stopped and free: {reason.Wire()}{remark}", cause);
    }

    /// <summary>
    /// Puts who held the part in the test's output, and its counts in the run's file with the time the check took.
    /// </summary>
    private void WriteDown(HolderReads reads, CaseOutcome outcome)
    {
        try
        {
            // The words go first, so they are there also when the file takes no row.
            foreach (string line in reads.WriteLines()) TestContext.Out.WriteLine(line);
            foreach (var row in reads.WriteRows(CaseId, Repeat)) _writeRow(row);
            if (outcome.CheckTime is { } checkTime) _writeRow(checkTime);
        }
        catch (Exception failure)
        {
            outcome.Fail("the case's readings couldn't be written down", failure);
        }
    }
}
