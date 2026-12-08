using Nagwag.Devices.Contract.Aim;

namespace Nagwag.Devices.Service.Messages.Camera.Holes;

/// <summary>A move done: the pan and the tilt the head now faces.</summary>
public sealed record CameraAimedHoles(int PanDegrees, int TiltDegrees)
{
    /// <summary>The holes of the aim the head reached.</summary>
    public static CameraAimedHoles Of(AimAngles aim) => new(aim.PanDegrees, aim.TiltDegrees);
}
