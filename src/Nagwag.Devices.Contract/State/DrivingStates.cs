namespace Nagwag.Devices.Contract.State;

/// <summary>
/// The states in which an event drives the camera. In every other one no event does, whatever woke it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
public static class DrivingStates
{
    /// <summary>Whether an event can drive the camera in this state.</summary>
    public static bool Includes(OperatingState state) => state
        is OperatingState.Detection
        or OperatingState.Verification
        or OperatingState.Tracking
        or OperatingState.Interaction;
}
