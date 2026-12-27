using System.Text;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Output;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam.Output.Measured;

namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam.Output;

/// <summary>
/// How warm the camera's chip was, from the text after a picture. A line that is missing, cut off or says what no such
/// chip can is not known, never cool, and never costs the picture.
/// </summary>
public sealed class StillTemperatureTests
{
    /// <summary>The start of the line that names it.</summary>
    private const string Key = "SensorTemperature=";

    /// <summary>The two texts the real camera printed say 46 and 33.</summary>
    [Test]
    public void TheKeptText_GivesItsNumber()
    {
        Assert.That(CelsiusAfter(MeasuredMetadata.Found), Is.EqualTo(46), "after a search for focus");
        Assert.That(CelsiusAfter(MeasuredMetadata.Ordinary), Is.EqualTo(33), "after an ordinary picture");
    }

    /// <summary>Without that line nobody knows, and the picture and the rest of its text are as before.</summary>
    [Test]
    public void TheKeptText_WithoutItsLine_IsNotKnown_AndThePhotoIsStillGood()
    {
        var whole = StillWith(MeasuredMetadata.Found);

        var still = StillWith(TextOf(OtherLines()));

        Assert.That(still.SensorCelsius, Is.Null);
        Assert.That(still.Jpeg, Is.EqualTo(FakeStillChild.Jpeg));
        Assert.That(still with { SensorCelsius = whole.SensorCelsius, Jpeg = whole.Jpeg }, Is.EqualTo(whole));
    }

    /// <summary>
    /// A number the chip can give is taken as it stands, and any other is not known, as the camera prints -20 of a chip
    /// that is far too hot.
    /// </summary>
    [TestCase("80.000000", 80)]
    [TestCase("127.000000", 127)]
    [TestCase("1.000000", 1)]
    [TestCase("128.000000", null)]
    [TestCase("0.000000", null)]
    [TestCase("-20.000000", null)]
    [TestCase("nan", null)]
    [TestCase("inf", null)]
    [TestCase("46,0", null)]
    [TestCase("46 ", null)]
    [TestCase("4\0\0\0", null)]
    [TestCase("", null)]
    public void OnlyANumberTheChipCanGive_IsTaken(string printed, double? expected) =>
        Assert.That(CelsiusAfter(TextOf([$"{Key}{printed}", .. OtherLines()])), Is.EqualTo(expected));

    /// <summary>80 is the most the camera prints, however hot it is, so it has to stop the camera.</summary>
    [Test]
    public void TheMostItPrints_IsTooHot() =>
        Assert.That(CelsiusAfter(TextOf([$"{Key}80.000000", .. OtherLines()])),
            Is.GreaterThanOrEqualTo(HeatLimits.Highest.Camera.Stop));

    /// <summary>The line is found by its name, first, last or in between.</summary>
    [Test]
    public void TheLine_IsFoundWhereverItStands()
    {
        string[] others = OtherLines();

        Assert.Multiple(() =>
        {
            // The last two are the empty line and what follows its end, so they stay last.
            for (int at = 0; at <= others.Length - 2; at++)
            {
                string[] lines = [.. others[..at], $"{Key}41.000000", .. others[at..]];
                Assert.That(CelsiusAfter(TextOf(lines)), Is.EqualTo(41), $"as line {at}");
            }
        });
    }

    /// <summary>Two of them leave a guess which is right, so nobody knows.</summary>
    [Test]
    public void TheLineTwice_IsNotKnown() =>
        Assert.That(CelsiusAfter(TextOf([$"{Key}41.000000", .. OtherLines()[..^2], $"{Key}41.000000", "", ""])),
            Is.Null);

    /// <summary>A text that ends inside 46 says 4, which is not known, and the picture is still good.</summary>
    [Test]
    public void ALineThatIsCutOff_IsNotKnown_AndThePhotoIsStillGood()
    {
        var still = StillWith(TextOf([.. OtherLines()[..^2], $"{Key}4"]));

        Assert.That(still.SensorCelsius, Is.Null);
        Assert.That(still.Jpeg, Is.EqualTo(FakeStillChild.Jpeg));
        Assert.That(still.SensorTimeUtc, Is.Not.Null, "the lines before it are whole");
    }

    /// <summary>A computer that writes a comma in its numbers still reads the camera's dot as one.</summary>
    [Test]
    [SetCulture("de-DE")]
    public void AComputerThatWritesAComma_ReadsTheSameNumber() =>
        Assert.That(CelsiusAfter(MeasuredMetadata.Found), Is.EqualTo(46));

    /// <summary>How warm the chip was in this text.</summary>
    private static double? CelsiusAfter(byte[] text) => StillWith(text).SensorCelsius;

    /// <summary>A good picture with this text after it, as it is read from the utility.</summary>
    private static CameraStill StillWith(byte[] text)
    {
        var still = StillOutput.Split([.. FakeStillChild.Jpeg, .. text], new PictureFocus.Held());
        Assert.That(still, Is.Not.Null, "the picture is good whatever its text says");
        return still!;
    }

    /// <summary>The kept text's lines but for the temperature's.</summary>
    private static string[] OtherLines() =>
    [
        .. Encoding.ASCII.GetString(MeasuredMetadata.Found).Split('\n')
            .Where(line => !line.StartsWith(Key, StringComparison.Ordinal))
    ];

    /// <summary>These lines as the text the utility writes.</summary>
    private static byte[] TextOf(string[] lines) => Encoding.ASCII.GetBytes(string.Join('\n', lines));
}
