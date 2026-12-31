using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Strip;

namespace Nagwag.Devices.Service.Frames.Strip;

/// <summary>
/// The photo to give out, with how many of its rows are the strip's and how many the photo's. A photo that got no
/// strip is just as the camera gave it, with no rows told.
/// </summary>
public sealed record FrameWithStrip(CameraFrame Frame, int StripRows, int PhotoRows)
{
    /// <summary>Whether the photo has a strip.</summary>
    public bool HasStrip => StripRows > 0;

    /// <summary>
    /// Whether it has no strip only because another photo was being drawn, so whoever can wait may try it again.
    /// </summary>
    public bool WasTurnTaken { get; init; }

    /// <summary>What a program is told of the strip: put on, with both heights, or not.</summary>
    public StripReply WriteReply() => HasStrip
        ? new StripReply(StripOutcome.PutOn, StripRows, PhotoRows)
        : StripReply.WithoutStrip(StripOutcome.NotPutOn);
}
