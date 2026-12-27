using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;

namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam.Endings;

/// <summary>
/// A photo that failed after the camera had said how warm it was hands that number over with its failure, so whoever
/// watches the camera's heat still hears it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class FailedPhotosWarmthTests
{
    /// <summary>The line the utility writes after a picture of a camera at 50 °C.</summary>
    private const string Said50 = "SensorTemperature=50.000000";

    private FakeTimeProvider _clock = null!;

    /// <summary>A fresh clock for the camera's programs.</summary>
    [SetUp]
    public void MakeTheClock() => _clock = new FakeTimeProvider();

    /// <summary>The program ends well, but its picture, with the number after it, is far too small.</summary>
    [Test]
    public async Task APictureThatIsntWhole_FailsWithItsNumber()
    {
        byte[] tooSmall = [0xFF, 0xD8, .. new byte[8], 0xFF, 0xD9];
        using var camera = CameraWhoseProgram(program =>
            program.Exit(0, FakeStillChild.WithMetadata(tooSmall, Said50)));

        var failure = await FailureOfAsync(camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None));

        Assert.That((failure?.Cause, failure?.SensorCelsius), Is.EqualTo((CameraCause.JpegInvalid, 50)));
    }

    /// <summary>
    /// The program writes its picture and its number, and then hangs with its output open until its 7 seconds are over.
    /// </summary>
    [Test]
    public async Task APhotoThatRunsOutOfTime_FailsWithTheNumberItHadWritten()
    {
        // Written before the adapter reads, so all of it has been read once the still is under way.
        using var camera = CameraWhoseProgram(program =>
            program.WriteOutput(FakeStillChild.WithMetadata(Said50)));
        var photo = camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);

        _clock.Advance(TimeSpan.FromSeconds(7));
        var failure = await FailureOfAsync(photo);

        Assert.That((failure?.Cause, failure?.SensorCelsius), Is.EqualTo((CameraCause.TimedOut, 50)));
    }

    /// <summary>The camera with its shipped numbers, over a program that does this as it starts.</summary>
    private RpicamCameraHardware CameraWhoseProgram(Action<FakeStillChild> begins)
    {
        List<FakeStillChild> started = [];
        var start = FakeStillChild.StartingInto(started);
        return new RpicamCameraHardware(new StillSettings(), RpicamLimits.Provisional, _clock, arguments =>
        {
            var program = start(arguments);
            begins(started[^1]);
            return program;
        }, () => null);
    }

    /// <summary>How this photo failed, or none when it didn't fail as one.</summary>
    private static async Task<CaptureFailedException?> FailureOfAsync(Task photo) =>
        await FakeStillChild.OutcomeOfAsync(photo) as CaptureFailedException;
}
