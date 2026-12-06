using System.Globalization;
using Nagwag.Devices.Contract.Camera;

namespace Nagwag.Devices.Service.Messages.Camera.Holes;

/// <summary>A picture taken: when, in UTC as ISO 8601, and the angle the camera faced.</summary>
public sealed record FrameTakenHoles(string TakenAtUtc, int Degrees)
{
    /// <summary>ISO 8601 in UTC to the second, as every time is sent.</summary>
    private const string Iso8601Utc = "yyyy-MM-dd'T'HH:mm:ss'Z'";

    /// <summary>The holes of this picture, taken facing this angle.</summary>
    public static FrameTakenHoles Of(CameraFrame frame, int degrees)
    {
        var takenAtUtc = frame.TakenAtUtc.UtcDateTime.ToString(Iso8601Utc, CultureInfo.InvariantCulture);
        return new FrameTakenHoles(takenAtUtc, degrees);
    }
}
