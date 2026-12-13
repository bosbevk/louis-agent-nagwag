using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Devices.Service.Messages.Camera;
using Nagwag.Devices.Service.Messages.Camera.Holes;

namespace Nagwag.Devices.Service.Camera;

/// <summary>The job the camera is busy with, which says why the next one is refused.</summary>
public sealed record CameraBusy(CameraJob UnderWay)
{
    /// <summary>
    /// Why the next job is refused: the controller's aim with both its angles, a caller's move with its axis and
    /// angle, the picture being taken, or the scene being read.
    /// </summary>
    public string Refusal() => UnderWay switch
    {
        CameraJob.Aiming aiming => AimingRefusal(aiming),
        CameraJob.Moving moving => MovingRefusal(moving),
        CameraJob.Capturing => MessageText.Template(CameraToolMessage.CameraCapturing),
        CameraJob.ReadingScene => MessageText.Template(CameraToolMessage.CameraReadingScene),
        _ => throw new ArgumentOutOfRangeException(nameof(UnderWay), UnderWay, null)
    };

    /// <summary>The refusal behind the controller's aim, naming both angles it is turning to.</summary>
    private static string AimingRefusal(CameraJob.Aiming job)
    {
        var aiming = new CameraAimingHoles(job.Aim.PanDegrees, job.Aim.TiltDegrees);
        return MessageText.Format(CameraToolMessage.CameraAiming, aiming);
    }

    /// <summary>The refusal behind a caller's move, naming its axis and angle.</summary>
    private static string MovingRefusal(CameraJob.Moving job)
    {
        var turning = new CameraTurningHoles(job.Axis.Wire(), job.Degrees);
        return MessageText.Format(CameraToolMessage.CameraTurning, turning);
    }
}
