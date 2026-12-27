using Nagwag.Devices.Contract.Camera;

namespace Nagwag.Devices.Service.Messages.Camera.Holes.WithoutMotors;

/// <summary>A picture taken by a camera that can't turn: when, in UTC as ISO 8601.</summary>
public sealed record FrameTakenFixedHoles(string TakenAtUtc)
{
    /// <summary>The holes of this picture.</summary>
    public static FrameTakenFixedHoles HolesOf(CameraFrame frame) => new(FrameTakenHoles.WriteTime(frame));
}
