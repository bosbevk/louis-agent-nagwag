using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Output;

namespace Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Feed;

/// <summary>One picture as the open camera's program wrote it: its JPEG, then the text about it.</summary>
internal sealed record WrittenPicture(byte[] Jpeg, byte[] Text)
{
    /// <summary>How many nanoseconds, which the sensor counts in, a second has.</summary>
    private const long NanosecondsPerSecond = 1_000_000_000;

    /// <summary>
    /// The picture as the camera's port gives it, its time on this clock's own count, or a failure when it is too small
    /// for a picture or doesn't say when it was taken. How warm the camera was goes with the failure.
    /// </summary>
    public FeedPicture Read(RpicamLimits limits, TimeProvider clock)
    {
        var said = new StillMetadata(Text);
        if (!limits.IsWholeJpeg(Jpeg)) throw FailureFor(CameraCause.JpegInvalid);
        if (said.SensorNanoseconds is not { } taken) throw FailureFor(CameraCause.TimeInvalid);

        return new FeedPicture(Jpeg, CountOf(taken, clock))
        {
            SensorCelsius = said.SensorCelsius,
            HasLightSettled = said.HasLightSettled,
            Brightness = said.Brightness
        };

        CaptureFailedException FailureFor(CameraCause cause) => new(cause) { SensorCelsius = said.SensorCelsius };
    }

    /// <summary>This many nanoseconds since the board started, as a timestamp of this clock.</summary>
    // Both count from the board's start. Worked out in a wider number, since the product outgrows a long in minutes.
    private static long CountOf(long nanoseconds, TimeProvider clock) =>
        (long)((Int128)nanoseconds * clock.TimestampFrequency / NanosecondsPerSecond);
}
