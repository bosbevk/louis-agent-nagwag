using System.Text;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Output;
using Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam.Output.Measured;

namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam.Output;

/// <summary>
/// What the still utility writes is split at the JPEG's last end marker: the JPEG before it, and the metadata's text
/// after it. A time missing or unreadable there is none, and never costs the picture.
/// </summary>
public sealed class StillOutputTests
{
    /// <summary>The metadata line that holds the sensor's time, as the utility writes it.</summary>
    private const string WallClockLine = "FrameWallClock=1797973200123456700";

    /// <summary>The moment that line names, to the tick.</summary>
    private static readonly DateTimeOffset WallClock =
        new DateTimeOffset(2026, 12, 22, 21, 0, 0, TimeSpan.Zero).AddTicks(1_234_567);

    /// <summary>A small JPEG, starting FF D8 and ending FF D9, with no marker in between.</summary>
    private static readonly byte[] Jpeg = [0xFF, 0xD8, .. new byte[64], 0xFF, 0xD9];

    /// <summary>A JPEG then its metadata gives the JPEG alone, and the sensor's time to the tick.</summary>
    [Test]
    public void AJpegThenItsMetadata_GivesTheJpegAlone_AndTheSensorsTime()
    {
        var still = StillIn(Written(Jpeg, $"ExposureTime=33251\n{WallClockLine}\nAnalogueGain=1.5\n\n"));

        Assert.Multiple(() =>
        {
            Assert.That(still.Jpeg, Is.EqualTo(Jpeg));
            Assert.That(still.SensorTimeUtc, Is.EqualTo(WallClock));
            Assert.That(still.SensorTimeUtc?.Offset, Is.EqualTo(TimeSpan.Zero));
        });
    }

    /// <summary>A JPEG alone, as an older utility writes, gives the JPEG and no time.</summary>
    [Test]
    public void AJpegAlone_GivesTheJpeg_AndNoTime()
    {
        var still = StillIn(Jpeg);

        Assert.Multiple(() =>
        {
            Assert.That(still.Jpeg, Is.EqualTo(Jpeg));
            Assert.That(still.SensorTimeUtc, Is.Null);
        });
    }

    /// <summary>A thumbnail's own end marker inside the JPEG never splits it: only the last one does.</summary>
    [Test]
    public void AThumbnailsEndMarker_InsideTheJpeg_NeverSplitsIt()
    {
        byte[] withThumbnail = [0xFF, 0xD8, 0x01, 0xFF, 0xD8, 0x02, 0xFF, 0xD9, .. new byte[32], 0xFF, 0xD9];

        var still = StillIn(Written(withThumbnail, $"{WallClockLine}\n\n"));

        Assert.Multiple(() =>
        {
            Assert.That(still.Jpeg, Is.EqualTo(withThumbnail));
            Assert.That(still.SensorTimeUtc, Is.EqualTo(WallClock));
        });
    }

    /// <summary>Output with no end marker is no still, even with a good time line after it.</summary>
    [Test]
    public void OutputWithNoEndMarker_IsNoStill()
    {
        byte[] written = Written([0xFF, 0xD8, 0x00], $"{WallClockLine}\n");

        Assert.That(StillOutput.Split(written, PictureRequest.Usual.Focus), Is.Null);
    }

    /// <summary>
    /// A time line that is missing, empty, junk, signed, spaced, fractional, past a long or misnamed gives no time.
    /// </summary>
    [TestCase("ExposureTime=33251\n\n")]
    [TestCase("FrameWallClock=\n")]
    [TestCase("FrameWallClock=17979732OO123456700\n")]
    [TestCase("FrameWallClock=-1797973200123456700\n")]
    [TestCase("FrameWallClock=+1797973200123456700\n")]
    [TestCase("FrameWallClock= 1797973200123456700\n")]
    [TestCase("FrameWallClock=1797973200123456700.5\n")]
    [TestCase("FrameWallClock=99999999999999999999\n")]
    [TestCase("frameWallClock=1797973200123456700\n")]
    [TestCase("XFrameWallClock=1797973200123456700\n")]
    public void ATimeLineThatIsMissingOrBad_GivesNoTime_AndTheJpeg(string metadata)
    {
        var still = StillIn(Written(Jpeg, metadata));

        Assert.Multiple(() =>
        {
            Assert.That(still.Jpeg, Is.EqualTo(Jpeg));
            Assert.That(still.SensorTimeUtc, Is.Null);
        });
    }

    /// <summary>
    /// Text after the JPEG that isn't ASCII isn't metadata, so even a good time line in it counts for none.
    /// </summary>
    [Test]
    public void TextThatIsNotAscii_GivesNoTime_AndTheJpeg()
    {
        byte[] written = [.. Written(Jpeg, $"{WallClockLine}\n"), 0xC3, 0xA9, 0x0A];

        var still = StillIn(written);

        Assert.Multiple(() =>
        {
            Assert.That(still.Jpeg, Is.EqualTo(Jpeg));
            Assert.That(still.SensorTimeUtc, Is.Null);
        });
    }

    /// <summary>
    /// A time line with no line end, the last of the output, gives no time, since it may have been cut off.
    /// </summary>
    [Test]
    public void ATimeLineWithNoLineEnd_GivesNoTime_AndTheJpeg()
    {
        var still = StillIn(Written(Jpeg, WallClockLine));

        Assert.Multiple(() =>
        {
            Assert.That(still.Jpeg, Is.EqualTo(Jpeg));
            Assert.That(still.SensorTimeUtc, Is.Null);
        });
    }

    /// <summary>However the metadata was cut off, or whatever it says, the picture before it is whole.</summary>
    [Test]
    public void MetadataCutOffAnywhere_NeverCostsThePicture()
    {
        byte[] metadata = MeasuredMetadata.Found;

        Assert.Multiple(() =>
        {
            for (int length = 0; length <= metadata.Length; length++)
                Assert.That(StillIn([.. Jpeg, .. metadata[..length]]).Jpeg, Is.EqualTo(Jpeg), $"cut at {length}");
        });
    }

    /// <summary>The still in this output of a usual picture, which must hold one.</summary>
    private static CameraStill StillIn(byte[] written)
    {
        var still = StillOutput.Split(written, PictureRequest.Usual.Focus);
        Assert.That(still, Is.Not.Null, "the output holds no still");
        return still!;
    }

    /// <summary>The JPEG's bytes and then the metadata's text, as the utility writes them on one pipe.</summary>
    private static byte[] Written(byte[] jpeg, string metadata) => [.. jpeg, .. Encoding.ASCII.GetBytes(metadata)];
}
