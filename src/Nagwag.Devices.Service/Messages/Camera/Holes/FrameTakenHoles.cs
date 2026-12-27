using System.Globalization;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;

namespace Nagwag.Devices.Service.Messages.Camera.Holes;

/// <summary>A picture taken: when, in UTC as ISO 8601, and the pan and the tilt the camera faced.</summary>
public sealed record FrameTakenHoles(string TakenAtUtc, int PanDegrees, int TiltDegrees)
{
    /// <summary>ISO 8601 in UTC to the second, as every time is sent.</summary>
    private const string Iso8601Utc = "yyyy-MM-dd'T'HH:mm:ss'Z'";

    /// <summary>The holes of this picture, taken facing this aim.</summary>
    public static FrameTakenHoles Of(CameraFrame frame, AimAngles aim) =>
        new(WriteTime(frame), aim.PanDegrees, aim.TiltDegrees);

    /// <summary>When this picture was taken, as every answer about a picture writes it.</summary>
    internal static string WriteTime(CameraFrame frame) =>
        frame.TakenAtUtc.UtcDateTime.ToString(Iso8601Utc, CultureInfo.InvariantCulture);
}
