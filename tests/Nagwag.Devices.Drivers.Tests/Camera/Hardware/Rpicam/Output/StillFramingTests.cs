using System.Text;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Output;
using Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam.Output.Measured;

namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam.Output;

/// <summary>
/// What a picture says of its own framing and light: the part shown and its real pixels from the text after it, its
/// size from the JPEG itself, and its exposure and gain. What can't be read is not known, and the picture still comes.
/// </summary>
public sealed class StillFramingTests
{
    /// <summary>
    /// A JPEG 1536 by 864, whose size stands in its frame part after a header and a table. The header holds bytes that
    /// look like another picture's size.
    /// </summary>
    private static readonly byte[] CloseUp =
    [
        0xFF, 0xD8,
        0xFF, 0xE1, 0x00, 0x0B, 0xFF, 0xC0, 0x00, 0x11, 0x08, 0x00, 0x78, 0x00, 0xA0,
        0xFF, 0xDB, 0x00, 0x04, 0x01, 0x02,
        0xFF, 0xC0, 0x00, 0x0B, 0x08, 0x03, 0x60, 0x06, 0x00, 0x01, 0x01, 0x11, 0x00,
        0xFF, 0xDA, 0x00, 0x02, .. new byte[32], 0xFF, 0xD9
    ];

    /// <summary>The real text of an ordinary picture gives exactly the whole view, its exposure and gain.</summary>
    [Test]
    [SetCulture("de-DE")]
    public void TheRealText_GivesExactlyTheWholeView_ItsExposureAndItsGain()
    {
        var reading = ReadingIn([.. CloseUp, .. MeasuredMetadata.Ordinary]);

        Assert.Multiple(() =>
        {
            Assert.That(reading.Framing.Shown, Is.EqualTo(new ViewArea(0, 0, 1, 1)));
            Assert.That(reading.Framing.RealPixels, Is.EqualTo(new PixelSize(4608, 2592)));
            Assert.That(reading.Light, Is.EqualTo(new LightReading(TimeSpan.FromMicroseconds(44945), 2)));
        });
    }

    /// <summary>
    /// A close-up's crop gives its real pixels and its place, less the border the sensor leaves off, and its size is
    /// the JPEG's own.
    /// </summary>
    [Test]
    public void ACloseUp_GivesItsRealPixels_ItsPlace_AndItsOwnSize()
    {
        var shown = new ViewArea(3018 / 4608d, 1671 / 2592d, 460 / 4608d, 259 / 2592d);

        Assert.That(ReadingIn(WithCrop("(3034, 1695)/460x259")).Framing,
            Is.EqualTo(new FramingReading(shown, new PixelSize(460, 259), new PixelSize(1536, 864))));
    }

    /// <summary>Every part that ends at the view's right edge is known, whatever the shares round to.</summary>
    [Test]
    public void APartAtTheEdge_IsKnown_WhateverItsSharesRoundTo() => Assert.Multiple(() =>
    {
        for (int left = 0; left <= 4608 - 369; left++)
        {
            int width = 4608 - left;
            Assert.That(ReadingIn(WithCrop($"({left + 16}, 24)/{width}x2592")).Framing.RealPixels,
                Is.EqualTo(new PixelSize(width, 2592)), $"from {left}");
        }
    });

    /// <summary>
    /// A crop that can't be read, lies outside the sensor or holds next to nothing isn't known, and never worked out
    /// from anything else. The picture and all else it says stay.
    /// </summary>
    [TestCase("")]
    [TestCase("junk")]
    [TestCase("(16, 24)/4608x2592 ")]
    [TestCase("(16, 24)/4608")]
    [TestCase("(16,24)/4608x2592")]
    [TestCase("(-16, 24)/4608x2592")]
    [TestCase("(16, 24)/4609x2592")]
    [TestCase("(15, 24)/4608x2592")]
    [TestCase("(16, 23)/4608x2592")]
    [TestCase("(17, 24)/4608x2592")]
    [TestCase("(16, 24)/0x0")]
    [TestCase("(16, 24)/99999999999x2592")]
    [TestCase("(4294967312, 24)/4608x2592")]
    public void ACropThatCantBeRead_IsNotKnown_AndThePictureStillComes(string crop)
    {
        var reading = ReadingIn(WithCrop(crop));

        Assert.Multiple(() =>
        {
            Assert.That(reading.Framing, Is.EqualTo(new FramingReading(null, null, new PixelSize(1536, 864))));
            Assert.That(reading.Light.Gain, Is.EqualTo(2));
        });
    }

    /// <summary>An exposure or a gain that can't be read isn't known, and the other one stays.</summary>
    [TestCase("ExposureTime=-5\nAnalogueGain=2.0", null, 2d)]
    [TestCase("ExposureTime=99999999999999999999\nAnalogueGain=2.0", null, 2d)]
    [TestCase("ExposureTime=20\nAnalogueGain=nan", 20, null)]
    [TestCase("ExposureTime=20\nAnalogueGain=-1", 20, null)]
    public void ALightThatCantBeRead_IsNotKnown(string text, int? microseconds, double? gain)
    {
        TimeSpan? exposed = microseconds is { } time ? TimeSpan.FromMicroseconds(time) : null;

        Assert.That(ReadingIn([.. CloseUp, .. Encoding.ASCII.GetBytes($"{text}\n\n")]).Light,
            Is.EqualTo(new LightReading(exposed, gain)));
    }

    /// <summary>The close-up, whose text names this crop beside its light.</summary>
    private static byte[] WithCrop(string crop) =>
        [.. CloseUp, .. Encoding.ASCII.GetBytes($"ScalerCrop={crop}\nExposureTime=20000\nAnalogueGain=2.0\n\n")];

    /// <summary>What the still in this output says of itself.</summary>
    private static PictureReading ReadingIn(byte[] written)
    {
        var still = StillOutput.Split(written, PictureRequest.Usual.Focus);
        Assert.That(still?.Jpeg, Is.EqualTo(CloseUp), "the picture didn't come");
        return still!.Reading;
    }
}
