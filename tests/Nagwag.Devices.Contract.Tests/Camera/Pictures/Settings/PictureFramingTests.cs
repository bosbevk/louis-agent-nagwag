using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;
using Nagwag.Devices.Contract.Camera.Pictures.Settings;

namespace Nagwag.Devices.Contract.Tests.Camera.Pictures.Settings;

/// <summary>
/// Whatever part and width the limits allow, the picture comes in a size the Eye can make, shows what was asked for and
/// stretches nothing.
/// </summary>
public sealed class PictureFramingTests
{
    /// <summary>The Eye's sensor in its own pixels.</summary>
    private static readonly PixelSize Sensor = new(4608, 2592);

    /// <summary>Parts of every size and shape, in the middle and against each edge of the view.</summary>
    private static readonly ViewArea[] Parts = [.. ManyParts()];

    /// <summary>A side that isn't in whole blocks is one the still utility may refuse, or that gets no strip.</summary>
    [Test]
    public void EverySizeThatIsAllowed_IsInWholeBlocks_AndInsideTheLimits() =>
        AssertEveryAllowed(
            (_, reading) => reading.Size is { } size
                            && size.Width % 16 == 0 && size.Height % 16 == 0
                            && size is { Width: <= 2304, Height: >= 64 and <= 1296 });

    /// <summary>
    /// The part shown has the picture's own shape, to half of one of the sensor's pixels on each side, so a person is
    /// never made thinner or broader than they are.
    /// </summary>
    [Test]
    public void ThePartShown_HasThePicturesShape_SoNothingIsStretched() =>
        AssertEveryAllowed(
            (_, reading) => Math.Abs(reading.RealPixels!.Width * reading.Size!.Height
                                     - reading.RealPixels.Height * reading.Size.Width)
                            <= (reading.Size.Width + reading.Size.Height) / 2);

    /// <summary>With no width named the whole part is shown, and every pixel of the picture is a real one.</summary>
    [Test]
    public void WithNoWidthNamed_AllOfThePartIsShown_AndNothingIsEnlarged() =>
        AssertEveryAllowed(
            (framing, reading) => framing.Width is not null
                                  || Holds(reading.Shown!, framing.Area!)
                                  && reading.RealPixels!.Width >= reading.Size!.Width
                                  && reading.RealPixels.Height >= reading.Size.Height);

    /// <summary>
    /// At a width that was named the whole part is shown too, unless it fills the view and has no room to grow. Then no
    /// more than 4 in 100 of one side is left out.
    /// </summary>
    [Test]
    public void AtANamedWidth_AllOfThePartIsShown_OrNearlyAllWhenItFillsTheView() =>
        AssertEveryAllowed(
            (framing, reading) => Holds(reading.Shown!, framing.Area!)
                                  || reading.Shown!.Width >= framing.Area!.Width * 0.96
                                  && reading.Shown.Height >= framing.Area.Height * 0.96
                                  && (reading.Shown.Width >= 0.999 || reading.Shown.Height >= 0.999));

    /// <summary>The part said to be shown has exactly the real pixels said.</summary>
    [Test]
    public void ThePartShown_IsTheRealPixelsSaid() =>
        AssertEveryAllowed(
            (_, reading) => IsNear(reading.Shown!.Width * Sensor.Width, reading.RealPixels!.Width, 0.001)
                            && IsNear(reading.Shown.Height * Sensor.Height, reading.RealPixels.Height, 0.001));

    /// <summary>
    /// How large a part comes with no width named: its own pixels in whole blocks, and a large one as large as is
    /// allowed. The tall narrow one is the narrowest there is, and the flat one the lowest.
    /// </summary>
    [TestCase(0.08, 0.08, 384, 208)]
    [TestCase(0.12, 0.12, 560, 320)]
    [TestCase(0.5, 0.5, 2304, 1296)]
    [TestCase(1, 1, 2304, 1296)]
    [TestCase(0.08, 1, 192, 1296)]
    [TestCase(1, 0.08, 2304, 112)]
    public void WithNoWidthNamed_APartComesInTheBlocksThatHoldIt(double width, double height, int across, int down)
    {
        var framing = new PictureFraming { Area = new ViewArea(0, 0, width, height) };

        Assert.That(framing.WorkOutReading().Size, Is.EqualTo(new PixelSize(across, down)));
    }

    /// <summary>The whole view, at a width its own shape doesn't fit, loses a little of one side and says so.</summary>
    [Test]
    public void TheWholeView_AtAWidthItsShapeDoesntFit_SaysWhatItLeavesOut()
    {
        var reading = new PictureFraming { Width = 800 }.WorkOutReading();

        var lessHigh = new PixelSize(4608, 2580);
        var shown = new ViewArea(0, 6 / 2592d, 1, 2580 / 2592d);
        Assert.That(reading, Is.EqualTo(new FramingReading(shown, lessHigh, new PixelSize(800, 448))));
    }

    /// <summary>Only a width in whole blocks may be asked for.</summary>
    [Test]
    public void AWidthThatIsntInWholeBlocks_IsNotAllowed()
    {
        var allowed = Enumerable.Range(1, 4608)
            .Where(width => IsAllowed(new PictureFraming { Width = width }));

        Assert.That(allowed, Is.EqualTo(Enumerable.Range(23, 122).Select(blocks => blocks * 16)));
    }

    /// <summary>Checks this of every part, at no width and at every width, that the limits allow.</summary>
    private static void AssertEveryAllowed(Func<PictureFraming, FramingReading, bool> holds)
    {
        int?[] widths = [null, .. Enumerable.Range(300, 2100).Select(width => (int?)width)];
        var allowed = Parts
            .SelectMany(part => widths.Select(width => new PictureFraming { Area = part, Width = width }))
            .Where(IsAllowed)
            .ToArray();

        var broken = allowed.Where(framing => !holds(framing, framing.WorkOutReading())).ToArray();

        Assert.That(allowed.Count(framing => framing.Width is null), Is.EqualTo(Parts.Length));
        Assert.That(broken, Is.Empty, $"{broken.Length} of {allowed.Length}");
    }

    /// <summary>Whether the Eye's own limits allow a picture framed like this.</summary>
    private static bool IsAllowed(PictureFraming framing) =>
        PictureLimits.Provisional.Allows(new PictureRequest { Framing = framing });

    /// <summary>Whether all of one part lies in another, to less than one of the sensor's pixels.</summary>
    private static bool Holds(ViewArea shown, ViewArea asked) =>
        shown.Left <= asked.Left + 1d / Sensor.Width
        && shown.Top <= asked.Top + 1d / Sensor.Height
        && shown.Left + shown.Width >= asked.Left + asked.Width - 1d / Sensor.Width
        && shown.Top + shown.Height >= asked.Top + asked.Height - 1d / Sensor.Height;

    /// <summary>Whether two numbers are this near each other.</summary>
    private static bool IsNear(double one, double other, double apart) => Math.Abs(one - other) <= apart;

    /// <summary>Every pairing of these sides, each at the view's start, its middle and its end.</summary>
    private static IEnumerable<ViewArea> ManyParts()
    {
        double[] sides = [0.08, 0.0801, 0.0937, 0.12, 0.2, 0.25, 0.333, 0.47, 0.5, 0.501, 0.75, 0.9, 0.9983, 1];
        double[] places = [0, 0.5, 1];

        return
            from width in sides
            from height in sides
            from place in places
            select new ViewArea((1 - width) * place, (1 - height) * place, width, height);
    }
}
