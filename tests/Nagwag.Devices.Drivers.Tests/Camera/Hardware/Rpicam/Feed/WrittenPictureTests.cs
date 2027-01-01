using System.Text;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Feed;
using Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam.Output.Measured;

namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam.Feed;

/// <summary>
/// A picture of the open camera says when it was taken on the device's own count, how warm the camera was and what it
/// made of the light. Without its time it is no picture, but how warm the camera was is still told.
/// </summary>
public sealed class WrittenPictureTests
{
    /// <summary>The real text after a picture of the Eye gives its time, its warmth and its light.</summary>
    [Test]
    public void TheRealText_GivesItsTimeItsWarmthAndItsLight()
    {
        var clock = new FakeTimeProvider();

        var picture = Read(Encoding.ASCII.GetString(MeasuredMetadata.Ordinary), clock);

        Assert.Multiple(() =>
        {
            Assert.That(clock.GetElapsedTime(0, picture.SensorTimestamp),
                Is.EqualTo(TimeSpan.FromSeconds(1883.798268)));
            Assert.That(picture.SensorCelsius, Is.EqualTo(33));
            Assert.That(picture.HasLightSettled, Is.False, "the camera said that it was still looking");
            Assert.That(picture.Brightness, Is.EqualTo(0.089).Within(0.001), "an ordinary room is a dark grey");
        });
    }

    /// <summary>A board that has run for ten years still tells a picture's time to the tick.</summary>
    [Test]
    public void ABoardThatHasRunForYears_StillTellsTheTime()
    {
        var clock = new FakeTimeProvider();
        var running = TimeSpan.FromDays(3650) + TimeSpan.FromTicks(1);

        var picture = Read($"SensorTimestamp={running.Ticks * TimeSpan.NanosecondsPerTick}\n\n", clock);

        Assert.That(clock.GetElapsedTime(0, picture.SensorTimestamp), Is.EqualTo(running));
    }

    /// <summary>Only the camera's own word says that the light has settled.</summary>
    [TestCase("AeState=2\n", true)]
    [TestCase("AeState=1\n", false)]
    [TestCase("AeState=0\n", false)]
    [TestCase("AeState=22\n", false)]
    [TestCase("", false)]
    public void TheLightHasSettled_OnlyWhenTheCameraSaysSo(string line, bool expected) =>
        Assert.That(Read($"SensorTimestamp=1\n{line}\n", new FakeTimeProvider()).HasLightSettled, Is.EqualTo(expected));

    /// <summary>
    /// A real opening's black first pictures had the first numbers. The second are of the camera's own reference
    /// picture.
    /// </summary>
    [TestCase(125, "881", "1.12", 0.0014)]
    [TestCase(10672, "977", "1.12", 0.1316)]
    public void ItsBrightness_IsWorkedOutFromItsLight(int exposure, string lux, string gain, double expected)
    {
        var picture = Read($"SensorTimestamp=1\nExposureTime={exposure}\nLux={lux}\nAnalogueGain={gain}\n\n",
            new FakeTimeProvider());

        Assert.That(picture.Brightness, Is.EqualTo(expected).Within(0.0001));
    }

    /// <summary>
    /// A brightness with one of its three numbers missing isn't known, and that never fails the picture.
    /// </summary>
    [TestCase("ExposureTime")]
    [TestCase("AnalogueGain")]
    [TestCase("Lux")]
    public void ABrightnessWithANumberMissing_IsNotKnown(string missing)
    {
        string text = Encoding.ASCII.GetString(MeasuredMetadata.Ordinary).Replace(missing, "Other");

        Assert.That(Read(text, new FakeTimeProvider()).Brightness, Is.Null);
    }

    /// <summary>A picture without a time that can be read fails, and still says how warm the camera was.</summary>
    [TestCase("")]
    [TestCase("SensorTimestamp=\n")]
    [TestCase("SensorTimestamp=-5\n")]
    [TestCase("SensorTimestamp=12O\n")]
    [TestCase("SensorTimestamp=99999999999999999999\n")]
    [TestCase("SensorTimestamp=1\nSensorTimestamp=2\n")]
    public void APictureWithoutItsTime_Fails_AndStillSaysHowWarmItWas(string line) =>
        Assert.That(() => Read($"SensorTemperature=47.000000\n{line}\n", new FakeTimeProvider()),
            Throws.TypeOf<CaptureFailedException>()
                .With.Property(nameof(CaptureFailedException.Cause)).EqualTo(CameraCause.TimeInvalid)
                .And.Property(nameof(CaptureFailedException.SensorCelsius)).EqualTo(47));

    /// <summary>A picture lighter than any whole one can be is broken.</summary>
    [Test]
    public void APictureTooSmallToBeOne_IsBroken()
    {
        var tiny = new WrittenPicture(WrittenByTheCamera.Jpeg(plainBytes: 3), WrittenByTheCamera.Text(1));

        Assert.That(() => tiny.Read(RpicamLimits.Provisional, new FakeTimeProvider()),
            Throws.TypeOf<CaptureFailedException>()
                .With.Property(nameof(CaptureFailedException.Cause)).EqualTo(CameraCause.JpegInvalid));
    }

    /// <summary>A whole picture with this text, as the port gives it.</summary>
    private static Nagwag.Devices.Drivers.Camera.Hardware.Feed.FeedPicture Read(string text, TimeProvider clock) =>
        new WrittenPicture(WrittenByTheCamera.Jpeg(), Encoding.ASCII.GetBytes(text))
            .Read(RpicamLimits.Provisional, clock);
}
