using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Gate;
using static Nagwag.Devices.Contract.State.OperatingState;
using static Nagwag.Devices.Contract.Tools.DeviceTool;

namespace Nagwag.Devices.Service.Tests.Gate;

/// <summary>
/// What each state allows a caller, cell by cell, for the six tools: every cell the table marks allowed is let in,
/// and every other one, those Rev L forbids and those it is silent on, is refused. A tool always allowed is let in
/// in every state.
/// </summary>
public class CallPermissionsTests
{
    /// <summary>The cells the table allows, written out here as the plan lists them, not read from the code.</summary>
    private static readonly HashSet<(DeviceTool, OperatingState)> Allowed =
    [
        (CameraCaptureFrame, Detection), (CameraCaptureFrame, Verification), (CameraCaptureFrame, Tracking),
        (CameraCaptureFrame, Interaction), (CameraCaptureFrame, Alert), (CameraCaptureFrame, Recovery),
        (CameraCaptureFrame, Fault),
        (CameraSetPan, Detection), (CameraSetPan, Tracking), (CameraSetPan, Alert),
        (CameraSetTilt, Detection), (CameraSetTilt, Tracking), (CameraSetTilt, Alert),
        (MotionGetPresence, Watching), (MotionGetPresence, Detection), (MotionGetPresence, Verification),
        (MotionGetPresence, Interaction), (MotionGetPresence, Alert), (MotionGetPresence, Recovery),
        (MotionGetPresence, Fault),
        (ThermalGetHotspots, Watching), (ThermalGetHotspots, Verification), (ThermalGetHotspots, Tracking),
        (ThermalGetHotspots, Interaction), (ThermalGetHotspots, Alert), (ThermalGetHotspots, Fault),
        (AudioSpeak, Interaction), (AudioSpeak, Alert)
    ];

    /// <summary>Every tool in every state: each cell is allowed exactly when the table says so.</summary>
    [Test]
    public void EachCell_IsAllowed_ExactlyWhenTheTableSaysSo()
    {
        var permissions = CallPermissions.Camera;

        var wrong = Cells()
            .Where(cell => permissions.Allows(cell.State, cell.Tool) != Allowed.Contains((cell.Tool, cell.State)))
            .Select(cell => $"{cell.Tool} in {cell.State}")
            .ToList();

        Assert.That(wrong, Is.Empty);
    }

    /// <summary>The camera's own list of tools that are always allowed starts empty.</summary>
    [Test]
    public void TheCamerasAlwaysAllowedList_StartsEmpty()
    {
        Assert.That(CallPermissions.Camera.AlwaysAllowed, Is.Empty);
    }

    /// <summary>
    /// A tool always allowed is let in in every state, even where the table refuses it, and the others keep their
    /// rows.
    /// </summary>
    [Test]
    public void AToolAlwaysAllowed_IsLetIn_InEveryState()
    {
        var permissions = new CallPermissions(new HashSet<DeviceTool> { AudioSpeak });

        var refusedSpeech = Enum.GetValues<OperatingState>().Where(state => !permissions.Allows(state, AudioSpeak));

        Assert.Multiple(() =>
        {
            Assert.That(refusedSpeech, Is.Empty);
            Assert.That(permissions.Allows(Watching, CameraSetPan), Is.False);
        });
    }

    /// <summary>Every state with every tool, the fifty-four cells of the table.</summary>
    private static IEnumerable<(DeviceTool Tool, OperatingState State)> Cells() =>
        from tool in Enum.GetValues<DeviceTool>()
        from state in Enum.GetValues<OperatingState>()
        select (tool, state);
}
