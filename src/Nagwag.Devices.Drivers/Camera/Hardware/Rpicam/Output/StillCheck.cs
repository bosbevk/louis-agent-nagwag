using Nagwag.Devices.Contract.Camera.Pictures;

namespace Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Output;

/// <summary>Whether a child of the still utility that ended on its own gave a still, within the limits.</summary>
internal sealed class StillCheck(RpicamLimits limits)
{
    /// <summary>The utility's words when another process holds the camera.</summary>
    private const string HeldWords = "failed to acquire camera";

    /// <summary>
    /// The still a child that ended on its own gave, or why it isn't one: a failing exit, named as a held camera
    /// when the utility said so, comes first, since an exit of 0 proves nothing until the still is checked.
    /// </summary>
    public CameraStill Judge(byte[] written, PictureFocus asked, int exitCode, string said)
    {
        if (exitCode != 0 && said.Contains(HeldWords, StringComparison.Ordinal))
            throw new CaptureFailedException(CameraCause.HeldElsewhere, said);
        if (exitCode != 0) throw new CaptureFailedException(CameraCause.ExitFailed, said);

        // Only the JPEG is judged: the metadata after it may be missing or junk and never fails the still.
        var still = StillOutput.Split(written, asked);
        if (still is null || !limits.IsWholeJpeg(still.Jpeg))
            throw new CaptureFailedException(CameraCause.JpegInvalid, said);
        return still;
    }
}
