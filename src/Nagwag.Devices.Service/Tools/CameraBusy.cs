using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages;
using Nagwag.Devices.Service.Messages.Camera;
using Nagwag.Devices.Service.Messages.Camera.Holes;

namespace Nagwag.Devices.Service.Tools;

/// <summary>The job the camera is busy with, which says why the next one is refused.</summary>
public sealed record CameraBusy(CameraJob UnderWay)
{
    /// <summary>Why the next job is refused: the turn and where it is going, or the picture being taken.</summary>
    public string Refusal()
    {
        if (UnderWay.TurningTo is not { } degrees)
            return MessageText.Template(CameraToolMessage.CameraCapturing);

        var turning = new CameraTurningHoles(degrees);
        return MessageText.Format(CameraToolMessage.CameraTurning, turning);
    }
}
