using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Pictures.Collages.Drawing;
using Nagwag.Pictures.Cutting;
using Nagwag.Pictures.Opening;

namespace Nagwag.Pictures.Tests.Collages;

/// <summary>The one square every cell shows: round everybody, never squashed and never outside the photo.</summary>
public sealed class CollageWindowTests
{
    private static readonly PictureSize Eye = new(2304, 1296);

    /// <summary>
    /// A quarter of the box's size on every side, then as wide as it is high: a door handle or a cup beside the person
    /// is in it.
    /// </summary>
    [Test]
    public void ABox_GetsASquare_WithRoomOnEverySide()
    {
        var tall = Window(Box(1000, 400, 1200, 800));
        var wide = Window(Box(1000, 500, 1400, 700));

        Assert.That(tall, Is.EqualTo(new PictureBox(800, 300, 1400, 900)));
        Assert.That(wide, Is.EqualTo(new PictureBox(900, 300, 1500, 900)));
    }

    /// <summary>By an edge of the photo the square slides back inside it and stays a square.</summary>
    [TestCase(0, 0, 0, 0)]
    [TestCase(2104, 896, 1704, 696)]
    public void AtAnEdge_TheSquareSlidesBackIn(int left, int top, int squareLeft, int squareTop)
    {
        var window = Window(Box(left, top, left + 200, top + 400));

        Assert.That(window, Is.EqualTo(new PictureBox(squareLeft, squareTop, squareLeft + 600, squareTop + 600)));
    }

    /// <summary>Somebody small and far off still gets 220 pixels, so a cell is enlarged at most twice.</summary>
    [Test]
    public void ASmallBox_StillGetsASquareOf220()
    {
        var window = Window(Box(1000, 600, 1040, 680));

        Assert.That(window, Is.EqualTo(new PictureBox(910, 530, 1130, 750)));
    }

    /// <summary>Two people near each other are both in it, with room round them.</summary>
    [Test]
    public void TwoBoxes_GetOneSquareRoundBoth()
    {
        var window = Window(Box(900, 400, 1000, 800), Box(1300, 400, 1400, 800));

        Assert.That(window, Is.EqualTo(new PictureBox(775, 225, 1525, 975)));
    }

    /// <summary>No square fits round somebody who crossed the room, so there is none.</summary>
    [Test]
    public void BoxesFarApart_GetNoSquare() =>
        Assert.That(Window(Box(100, 500, 300, 900), Box(1900, 500, 2100, 900)), Is.Null);

    /// <summary>
    /// Somebody near the camera leaves no room round them, so the room is what goes: the square is the photo's full
    /// height, round their middle.
    /// </summary>
    [Test]
    public void APersonNearlyAsHighAsThePhoto_GetsASquareOfItsFullHeight() =>
        Assert.That(Window(Box(1000, 65, 1400, 1231)), Is.EqualTo(new PictureBox(552, 0, 1848, 1296)));

    /// <summary>A hand at the edge of the photo stays in the square, which slides to the edge with it.</summary>
    [TestCase(0, 900, 0)]
    [TestCase(2244, 1300, 1008)]
    public void AHandAtTheEdge_NeverFallsOut(int hand, int person, int squareLeft)
    {
        var window = Window(Box(hand, 600, hand + 60, 660), Box(person, 200, person + 200, 1000));

        Assert.That(window, Is.EqualTo(new PictureBox(squareLeft, 0, squareLeft + 1296, 1296)));
    }

    /// <summary>A pair wider than the photo is high fits no square, however little room is left round them.</summary>
    [Test]
    public void APairWiderThanThePhotoIsHigh_GetsNoSquare() =>
        Assert.That(Window(Box(400, 100, 700, 1200), Box(1500, 100, 1800, 1200)), Is.Null);

    /// <summary>Nothing to look at, no square.</summary>
    [Test]
    public void NoBox_GetsNoSquare() => Assert.That(Window(), Is.Null);

    /// <summary>A photo lower than the smallest square has none.</summary>
    [Test]
    public void APhotoLowerThanTheSmallestSquare_GetsNone() =>
        Assert.That(
            CollageWindow.Of(new PictureSize(320, 200), [new ViewArea(0.4, 0.4, 0.1, 0.1)]),
            Is.Null);

    /// <summary>The square of these boxes on a photo of the Eye's.</summary>
    private static PictureBox? Window(params ViewArea[] boxes) => CollageWindow.Of(Eye, boxes);

    /// <summary>A box given in the Eye's pixels.</summary>
    private static ViewArea Box(int left, int top, int right, int bottom) => new(
        (double)left / Eye.Width, (double)top / Eye.Height,
        (double)(right - left) / Eye.Width, (double)(bottom - top) / Eye.Height);
}
