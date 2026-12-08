using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Devices.Service.Messages.Camera;
using Nagwag.Devices.Service.Messages.Camera.Holes;

namespace Nagwag.Devices.Service.Tools;

/// <summary>The job the camera is busy with, which says why the next one is refused.</summary>
public sealed record CameraBusy(CameraJob UnderWay)
{
    /// <summary>
    /// Why the next job is refused: the controller's aim with both its angles, a caller's move with its axis and
    /// angle, or the picture being taken.
    /// </summary>
    public string Refusal()
    {
        if (UnderWay.AimingAt is { } aim)
        {
            var aiming = new CameraAimingHoles(aim.PanDegrees, aim.TiltDegrees);
            return MessageText.Format(CameraToolMessage.CameraAiming, aiming);
        }

        if (UnderWay.MovingAxis is not { } axis)
            return MessageText.Template(CameraToolMessage.CameraCapturing);

        var turning = new CameraTurningHoles(axis.Wire(), UnderWay.MovingTo);
        return MessageText.Format(CameraToolMessage.CameraTurning, turning);
    }
}
