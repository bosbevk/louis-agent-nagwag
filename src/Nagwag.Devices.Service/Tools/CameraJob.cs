using Nagwag.Devices.Contract.Aim;

namespace Nagwag.Devices.Service.Tools;

/// <summary>
/// One thing the camera is asked to do: the controller's aim of the whole head, a caller's move of one axis, or a
/// picture.
/// </summary>
public sealed record CameraJob
{
    /// <summary>A job that only takes a picture, until one of the two moves says otherwise.</summary>
    private CameraJob()
    {
    }

    /// <summary>Taking one picture where the camera faces.</summary>
    public static CameraJob Capture { get; } = new();

    /// <summary>The whole aim the controller is turning the head to, when this is its aim.</summary>
    public AimAngles? AimingAt { get; private init; }

    /// <summary>The one axis a caller is moving, when this is a caller's move.</summary>
    public AimAxis? MovingAxis { get; private init; }

    /// <summary>The angle a caller's move is taking its axis to.</summary>
    public int MovingTo { get; private init; }

    /// <summary>The controller turning the head to this whole aim.</summary>
    public static CameraJob AimAt(AimAngles aim) => new() { AimingAt = aim };

    /// <summary>A caller moving one axis to this angle, the other kept.</summary>
    public static CameraJob Move(AimAxis axis, int degrees) => new()
    {
        MovingAxis = axis,
        MovingTo = degrees
    };
}
