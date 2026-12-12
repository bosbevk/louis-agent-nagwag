using Nagwag.Devices.Contract.Aim;

namespace Nagwag.Devices.Service.Camera;

/// <summary>
/// One thing the camera is asked to do: the controller's aim of the whole head, a caller's move of one axis, a
/// picture, or a read of the scene's light. Each is a shape of its own, so no job can be two at once, or none.
/// </summary>
/// <remarks>
/// A closed set of records: the private constructor keeps the four kinds below the only ones, and code that reads a
/// job switches on its kind, so a fifth kind would have to be answered everywhere a job is read.
/// </remarks>
public abstract record CameraJob
{
    /// <summary>Only the four kinds below are jobs.</summary>
    private CameraJob()
    {
    }

    /// <summary>Taking one picture where the camera faces.</summary>
    public static CameraJob Capture { get; } = new Capturing();

    /// <summary>The controller reading how lit the scene is from one frame.</summary>
    public static CameraJob ReadScene { get; } = new ReadingScene();

    /// <summary>The controller turning the head to this whole aim.</summary>
    public static CameraJob AimAt(AimAngles aim) => new Aiming(aim);

    /// <summary>A caller moving one axis to this angle, the other kept.</summary>
    public static CameraJob Move(AimAxis axis, int degrees) => new Moving(axis, degrees);

    /// <summary>The controller's aim of the whole head.</summary>
    public sealed record Aiming(AimAngles Aim) : CameraJob;

    /// <summary>A caller's move of one axis to an angle.</summary>
    public sealed record Moving(AimAxis Axis, int Degrees) : CameraJob;

    /// <summary>A picture being taken.</summary>
    public sealed record Capturing : CameraJob;

    /// <summary>The scene's light being read from one frame.</summary>
    public sealed record ReadingScene : CameraJob;
}
