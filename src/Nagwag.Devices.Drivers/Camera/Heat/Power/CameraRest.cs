using Nagwag.Devices.Drivers.Camera.Heat.Hardware;

namespace Nagwag.Devices.Drivers.Camera.Heat.Power;

/// <summary>
/// How long the camera has rested, by the looks somebody takes at its power. Only a camera that was seen to be off
/// rests, so one that nobody can tell of never does.
/// </summary>
internal sealed class CameraRest
{
    // The first look that saw it off with none since that didn't, or none while it isn't resting.
    private TimeSpan? _since;

    /// <summary>
    /// Takes one look. The camera is off only when its power is and its program is gone too, and any other look begins
    /// the rest anew.
    /// </summary>
    public void TakeLook(TimeSpan at, CameraPowerStatus power, bool isProgramGone) =>
        _since = isProgramGone && power is CameraPowerStatus.Off ? _since ?? at : null;

    /// <summary>How long it has rested by now, or none while it doesn't.</summary>
    public TimeSpan? LengthAt(TimeSpan now) => now - _since;

    /// <summary>Hears that the camera is used, which no look may have seen.</summary>
    public void End() => _since = null;
}
