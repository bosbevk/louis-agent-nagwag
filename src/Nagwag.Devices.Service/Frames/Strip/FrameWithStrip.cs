using Nagwag.Devices.Contract.Camera;

namespace Nagwag.Devices.Service.Frames.Strip;

/// <summary>
/// The photo to give out, with how many of its rows are the strip's and how many the photo's. A photo that got no
/// strip is just as the camera gave it, with no rows told.
/// </summary>
public sealed record FrameWithStrip(CameraFrame Frame, int StripRows, int PhotoRows)
{
    /// <summary>Whether the photo has a strip.</summary>
    public bool HasStrip => StripRows > 0;
}
