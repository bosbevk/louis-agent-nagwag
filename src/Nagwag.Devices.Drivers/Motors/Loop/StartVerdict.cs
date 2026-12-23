using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Motors.Notes;

namespace Nagwag.Devices.Drivers.Motors.Loop;

/// <summary>
/// Says when the head's start is over, why it failed if it did, and where the head stands by then. A start always ends,
/// whatever it still waits for.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class StartVerdict(SteadyRun run, HeadState state, HeadLimits limits, TimeProvider clock)
{
    private readonly TaskCompletionSource<Ending> _given = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private long _beganAt;
    private bool _wasSteady;

    /// <summary>
    /// Done once the start is decided: the head has settled with both motors cool, or what it waits for came too late
    /// or as a fault. Also done once the loop has ended, however it ended.
    /// </summary>
    public Task<Ending> Given => _given.Task;

    /// <summary>Counts the start's time from now.</summary>
    public void Begin() => _beganAt = clock.GetTimestamp();

    /// <summary>
    /// Ends the start once it has nothing left to wait for, by what a whole pass has found and whether it judged the
    /// head. A motor that is too warm or a fault of the hardware ends it at once, and its time ends it in any case.
    /// </summary>
    public void Look(bool isJudged)
    {
        if (_given.Task.IsCompleted) return;

        _wasSteady |= run.Settled is not null;
        bool isOutOfTime = clock.GetElapsedTime(_beganAt) >= limits.SampleStaleAge;

        // An angle's read that hangs lets no edge be made, so the switch's check, and the head's own time, never end.
        if (isOutOfTime && !isJudged && IsOnlyThePositionMissing()) state.LosePosition();

        // Asked once, so what decides the start is also what its caller hears.
        var fault = state.FirstFault;
        bool isDecided = fault?.Reason switch
        {
            PartReason.Overheated or PartReason.HardwareFault => true,

            // The head hasn't settled yet, or a probe hasn't given its temperature.
            PartReason.NoResponse or PartReason.BadReadings => isOutOfTime,
            _ => isJudged || isOutOfTime
        };
        if (isDecided) End(fault, run.Settled);
    }

    /// <summary>Ends a start that nobody will look at any more. One that was decided stays as it was.</summary>
    public void End() => End(state.FirstFault, null);

    /// <summary>Ends the start with this fault of the head, or none, and where the head stands.</summary>
    private void End(HeadFault? fault, SteadyRun.Reading? settled)
    {
        var ending = new Ending(fault, settled);
        _given.TrySetResult(ending);
    }

    /// <summary>
    /// Whether nothing worse is known than that the head isn't steady. A fault that is there already keeps its own
    /// name.
    /// </summary>
    private bool IsOnlyThePositionMissing() => state.CheckPosition().Reason switch
    {
        null => true,

        // A head that has stood steady in this start waits only for a probe.
        PartReason.NoResponse or PartReason.BadReadings => !_wasSteady,
        _ => false
    };

    /// <summary>
    /// How the start ended: why it failed, or none when it passed, and where the head stands when it is steady. Both
    /// are from one pass.
    /// </summary>
    internal sealed record Ending(HeadFault? Fault, SteadyRun.Reading? Settled);
}
