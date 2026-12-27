using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Notes;

namespace Nagwag.Devices.Drivers.Camera;

/// <summary>
/// Says when each picture was taken, and sends a note where the sensor's own time is missing or can't be right.
/// </summary>
internal sealed class PictureStamps(CameraModuleState state, Action<CameraNote> note)
{
    /// <summary>
    /// When the picture was taken: the sensor's own time when it is proven or falls within the call, else the reading
    /// before the still, the earliest the exposure could be, noting why.
    /// </summary>
    public DateTimeOffset StampOf(CameraStill still, DateTimeOffset before, DateTimeOffset after)
    {
        // The reading after is always late, by the encode, the write and the exit, so it is never the stamp; the one
        // before errs early, which makes movement after the picture a new event rather than one it covered.
        if (still.SensorTimeUtc is not { } exposed)
            return MissingSensorTime(before);

        // A proven time was worked out after any jump of the clock, which these two readings may stand around.
        if (!still.IsTimeProven && (exposed < before || exposed > after))
            return OutsideTheCall(exposed, before);

        state.MarkSensorTimeSeen();
        return exposed;
    }

    /// <summary>The reading before the still, noting the sensor time only when it has just gone missing.</summary>
    private DateTimeOffset MissingSensorTime(DateTimeOffset before)
    {
        if (state.TakeMissingSensorTime())
            note(new CameraNote(DevicePart.CameraModule, CameraFinding.SensorTimeMissing));
        return before;
    }

    /// <summary>The reading before the still, noting the sensor time that fell outside the call, every time.</summary>
    private DateTimeOffset OutsideTheCall(DateTimeOffset exposed, DateTimeOffset before)
    {
        note(new CameraNote(DevicePart.CameraModule, CameraFinding.SensorTimeOutsideCall, SensorTimeUtc: exposed));
        return before;
    }
}
