using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using static Nagwag.Devices.Contract.State.OperatingState;

namespace Nagwag.Devices.Service.Gate;

/// <summary>
/// What each of the camera's states lets a caller do, tool by tool, as Rev L's table says; a cell it is silent on is
/// refused. A tool always allowed, such as a stop, is let in whatever the state.
/// </summary>
public sealed class CallPermissions(IReadOnlySet<DeviceTool> alwaysAllowed)
{
    /// <summary>The camera's own permissions, with no tool always allowed yet.</summary>
    public static CallPermissions Camera { get; } = new(new HashSet<DeviceTool>());

    /// <summary>The tools let in whatever the state.</summary>
    public IReadOnlySet<DeviceTool> AlwaysAllowed => alwaysAllowed;

    /// <summary>Whether a caller may use this tool while the camera is in this state.</summary>
    public bool Allows(OperatingState state, DeviceTool tool) =>
        alwaysAllowed.Contains(tool) || TableAllows(state, tool);

    /// <summary>
    /// The table's row for the tool, the states it is allowed in; every other state, forbidden or silent, refuses.
    /// </summary>
    private static bool TableAllows(OperatingState state, DeviceTool tool) =>
        tool switch
        {
            DeviceTool.CameraCaptureFrame => state is Detection or Verification or Tracking or Interaction or Alert
                or Recovery or Fault,
            DeviceTool.CameraSetPan or DeviceTool.CameraSetTilt => state is Detection or Tracking or Alert,
            DeviceTool.MotionGetPresence => state is Watching or Detection or Verification or Interaction or Alert
                or Recovery or Fault,
            DeviceTool.ThermalGetHotspots => state is Watching or Verification or Tracking or Interaction or Alert
                or Fault,
            DeviceTool.AudioSpeak => state is Interaction or Alert,
            _ => false
        };
}
