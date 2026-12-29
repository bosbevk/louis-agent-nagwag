using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Pictures.Collages;
using SkiaSharp;
using Drawn = Nagwag.Pictures.Tests.Cutting.Pictures;
using static Nagwag.Pictures.Tests.Collages.Visit;

namespace Nagwag.Pictures.Tests.Collages;

/// <summary>What a cell shows: the one square of its photo, or the whole photo when no square would do.</summary>
public sealed class CollageCellTests
{
    private static readonly SKColor Plain = new(128, 128, 128);

    /// <summary>The room stands still and the person moves: one square for every photo.</summary>
    [Test]
    public void TheSquare_IsTheSameForEveryPhoto()
    {
        var room = Drawn.Draw(2304, 1296, canvas =>
        {
            canvas.Clear(SKColors.Red);
            Drawn.Patch(canvas, 1152, 0, 1152, 1296, SKColors.Blue);
        });

        var collage = CollageMaker.Make(
            [Photo(1, room, new ViewArea(0.40, 0.4, 0.05, 0.2)), Photo(2, room, new ViewArea(0.55, 0.4, 0.05, 0.2))],
            Words);

        using var picture = Drawn.Open(collage.Jpeg);
        var first = Count(picture, Row(0), colour => IsNear(colour, SKColors.Red));
        Assert.That(first, Is.InRange(20, Side - 20));
        Assert.That(Count(picture, Row(1), colour => IsNear(colour, SKColors.Red)), Is.EqualTo(first).Within(2));
        Assert.That(collage.Whole, Is.Empty);
    }

    /// <summary>A handle a little to the side of the person is in the cell.</summary>
    [Test]
    public void AThingBesideThePerson_IsInTheCell()
    {
        // The box is 1000 to 1200 across and 400 to 800 down; the handle is 40 pixels past its right side.
        var room = Drawn.Draw(2304, 1296, canvas =>
        {
            canvas.Clear(SKColors.Red);
            Drawn.Patch(canvas, 1240, 580, 30, 30, SKColors.Lime);
        });
        var box = new ViewArea(1000.0 / 2304, 400.0 / 1296, 200.0 / 2304, 400.0 / 1296);

        var collage = CollageMaker.Make([Photo(1, room, box), Photo(2, room, box)], Words);

        using var picture = Drawn.Open(collage.Jpeg);
        Assert.That(Count(picture, Cell(0, 2), colour => IsNear(colour, SKColors.Lime)), Is.GreaterThan(200));
    }

    /// <summary>Somebody near the camera fills their cell from top to bottom, instead of going in whole.</summary>
    [Test]
    public void SomebodyNear_FillsTheirCell()
    {
        var room = Drawn.Draw(2304, 1296, canvas =>
        {
            canvas.Clear(SKColors.Blue);
            Drawn.Patch(canvas, 1000, 65, 400, 1166, SKColors.Red);
        });
        var box = new ViewArea(1000.0 / 2304, 65.0 / 1296, 400.0 / 2304, 1166.0 / 1296);

        var collage = CollageMaker.Make([Photo(1, room, box), Photo(2, room, box)], Words);

        Assert.That(collage.Whole, Is.Empty);
        using var picture = Drawn.Open(collage.Jpeg);
        var column = SKRectI.Create(Cell(0, 2).MidX, Cell(0, 2).Top, 1, Side);
        Assert.That(Count(picture, column, IsStillRed), Is.EqualTo(Side * 9 / 10).Within(4));
    }

    /// <summary>One photo with no box goes in whole, plain grey above and below it, and the others stay cut.</summary>
    [Test]
    public void APhotoWithNoBox_GoesInWhole()
    {
        var collage = CollageMaker.Make(
            [Photo(1, SKColors.Red, InTheMiddle), Photo(2, SKColors.Blue), Photo(3, SKColors.Lime, InTheMiddle)],
            Words);

        Assert.That(collage.Whole, Is.EqualTo(new[] { 2 }));
        using var picture = Drawn.Open(collage.Jpeg);
        AssertWhole(picture, Cell(1, 2), SKColors.Blue);
        Assert.That(Count(picture, Cell(0, 2), IsStillRed), Is.EqualTo(Side * Side));
    }

    /// <summary>When most have no box, or somebody crossed the room, every photo goes whole.</summary>
    [Test]
    public void WithNoSquareThatWouldDo_EveryPhotoGoesWhole()
    {
        var left = new ViewArea(0.05, 0.4, 0.05, 0.3);
        var right = new ViewArea(0.9, 0.4, 0.05, 0.3);

        var mostlyUnknown = CollageMaker.Make(
            [Photo(1, SKColors.Red, InTheMiddle), Photo(2, SKColors.Blue), Photo(3, SKColors.Lime)], Words);
        var crossed = CollageMaker.Make([Photo(1, SKColors.Red, left), Photo(2, SKColors.Blue, right)], Words);

        Assert.That(mostlyUnknown.Whole, Is.EqualTo(new[] { 1, 2, 3 }));
        Assert.That(crossed.Whole, Is.EqualTo(new[] { 1, 2 }));
        using var picture = Drawn.Open(crossed.Jpeg);
        AssertWhole(picture, Cell(0, 2), SKColors.Red);
    }

    /// <summary>Photos of two sizes have no square in common, so each goes whole.</summary>
    [Test]
    public void PhotosOfTwoSizes_GoWhole()
    {
        var small = Drawn.Draw(1152, 648, canvas => canvas.Clear(SKColors.Blue));

        var collage = CollageMaker.Make(
            [Photo(1, SKColors.Red, InTheMiddle), Photo(2, small, InTheMiddle)], Words);

        Assert.That(collage.Whole, Is.EqualTo(new[] { 1, 2 }));
    }

    /// <summary>A photo smaller than a cell is shown twice its size at most, in the middle.</summary>
    [Test]
    public void ASmallPhoto_IsEnlargedAtMostTwice()
    {
        var tiny = Drawn.Draw(100, 80, canvas => canvas.Clear(SKColors.Blue));

        var collage = CollageMaker.Make([Photo(1, tiny), Photo(2, tiny)], Words);

        using var picture = Drawn.Open(collage.Jpeg);
        var blue = Count(picture, Cell(0, 2), colour => IsNear(colour, SKColors.Blue));
        Assert.That(blue, Is.EqualTo(200 * 160).Within(800));
        Assert.That(IsNear(Middle(picture, 0, 2), SKColors.Blue), Is.True);
    }

    /// <summary>The Eye's strip is taken off before anything else.</summary>
    [Test]
    public void TheStrip_IsNotInTheCollage()
    {
        var marked = Drawn.Draw(2304, 1360, canvas =>
        {
            canvas.Clear(SKColors.Blue);
            Drawn.Patch(canvas, 0, 1296, 2304, 64, SKColors.Yellow);
        });
        var photo = Photo(1, marked) with { StripHeight = 64 };

        var collage = CollageMaker.Make([photo, photo with { Number = 2 }], Words);

        using var picture = Drawn.Open(collage.Jpeg);
        AssertWhole(picture, Cell(0, 2), SKColors.Blue);
        Assert.That(Count(picture, Cell(0, 2), colour => IsNear(colour, SKColors.Yellow)), Is.Zero);
    }

    /// <summary>The middle line of a cell's square.</summary>
    private static SKRectI Row(int index) => SKRectI.Create(Cell(index, 2).Left, Cell(index, 2).MidY, Side, 1);

    /// <summary>A whole photo of the Eye's shape: across the whole square, plain grey above and below it.</summary>
    private static void AssertWhole(SKBitmap picture, SKRectI cell, SKColor colour)
    {
        Assert.That(IsNear(picture.GetPixel(cell.MidX, cell.Top + 40), Plain), Is.True, "above");
        Assert.That(IsNear(picture.GetPixel(cell.MidX, cell.Bottom - 40), Plain), Is.True, "below");
        Assert.That(IsNear(picture.GetPixel(cell.Left + 4, cell.MidY), colour), Is.True, "left");
        Assert.That(IsNear(picture.GetPixel(cell.Right - 5, cell.MidY), colour), Is.True, "right");
    }
}
