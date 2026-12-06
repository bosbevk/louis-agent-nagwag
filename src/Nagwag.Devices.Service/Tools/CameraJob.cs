namespace Nagwag.Devices.Service.Tools;

/// <summary>One thing the camera is asked to do: turn to an angle, or take a picture.</summary>
public sealed record CameraJob
{
    /// <summary>A job turning to this angle, or a picture when there is none.</summary>
    private CameraJob(int? turningTo) => TurningTo = turningTo;

    /// <summary>Taking one picture where the camera faces.</summary>
    public static CameraJob Capture { get; } = new(turningTo: null);

    /// <summary>The angle a turn is going to; a picture has none.</summary>
    public int? TurningTo { get; }

    /// <summary>Turning the camera to face this angle.</summary>
    public static CameraJob TurnTo(int degrees) => new(degrees);
}
