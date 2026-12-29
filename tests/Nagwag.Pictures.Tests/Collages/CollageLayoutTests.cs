using Nagwag.Pictures.Collages;
using SkiaSharp;
using Drawn = Nagwag.Pictures.Tests.Cutting.Pictures;
using static Nagwag.Pictures.Tests.Collages.Visit;

namespace Nagwag.Pictures.Tests.Collages;

/// <summary>Where the cells stand and what is in a bar, never on a photo.</summary>
public sealed class CollageLayoutTests
{
    private static readonly SKColor[] Six =
        [SKColors.Red, SKColors.Lime, SKColors.Blue, SKColors.Yellow, SKColors.Magenta, SKColors.Cyan];

    private static readonly SKColor Plain = new(128, 128, 128);

    /// <summary>Oldest first, row by row, whatever order they are given in.</summary>
    [Test]
    public void TheCells_StandRowByRow_OldestFirst()
    {
        var photos = Enumerable.Range(0, 6).Select(index => Photo(index + 1, Six[index], InTheMiddle));

        using var picture = Open(Make(photos.Reverse()));

        for (var index = 0; index < 6; index++)
            Assert.That(IsNear(Middle(picture, index, 3), Six[index]), Is.True, $"cell {index + 1}");
    }

    /// <summary>Two or four cells stand two across, five or six three across.</summary>
    [TestCase(2, 896, 480)]
    [TestCase(3, 896, 960)]
    [TestCase(4, 896, 960)]
    [TestCase(5, 1344, 960)]
    [TestCase(6, 1344, 960)]
    public void TheSize_FollowsTheNumberOfPhotos(int count, int width, int height)
    {
        var collage = Make(Enumerable.Range(1, count).Select(number => Photo(number, SKColors.Red, InTheMiddle)));

        Assert.That((collage.Size.Width, collage.Size.Height), Is.EqualTo((width, height)));
        using var picture = Open(collage);
        Assert.That((picture.Width, picture.Height), Is.EqualTo((width, height)));
    }

    /// <summary>A cell with no photo is plain grey.</summary>
    [Test]
    public void ACellWithNoPhoto_IsPlain()
    {
        using var picture = Open(Make(Enumerable.Range(1, 5).Select(number => Photo(number, SKColors.Red))));

        Assert.That(Count(picture, Cell(5, 3), colour => IsNear(colour, Plain)), Is.EqualTo(Side * Side));
    }

    /// <summary>
    /// Each bar stands above its photo: the photo's square keeps every pixel, the bar is white and a plain line parts
    /// the columns. A time far too long for its bar stays in it.
    /// </summary>
    [Test]
    public void NothingIsDrawnOnAPhoto()
    {
        var long1 = Photo(1, SKColors.Red, InTheMiddle) with { Time = new string('8', 200) };

        using var picture = Open(Make([long1, Photo(2, SKColors.Red, InTheMiddle)]));

        foreach (var cell in new[] { Cell(0, 2), Cell(1, 2) })
        {
            Assert.That(Count(picture, cell, IsStillRed), Is.EqualTo(Side * Side));
            Assert.That(IsNear(picture.GetPixel(cell.Right - 3, cell.Top - 20), SKColors.White), Is.True);
        }

        Assert.That(Count(picture, SKRectI.Create(446, 0, 4, 480), colour => IsNear(colour, Plain)),
            Is.EqualTo(4 * 480));
    }

    /// <summary>
    /// The number and the time are in the bar. A computer with no typeface writes nothing, and there this is not
    /// asked.
    /// </summary>
    [Test]
    public void TheBar_ShowsItsPhotosTime()
    {
        using var font = new SKFont(SKTypeface.Default, 38);
        Assume.That(font.MeasureText("8"), Is.GreaterThan(0));
        var first = Photo(1, SKColors.Red);

        using var picture = Open(Make([first, first with { Number = 2, Time = "" }]));

        var withTime = Count(picture, SKRectI.Create(4, 0, 300, 40), colour => colour.Red < 100);
        var without = Count(picture, SKRectI.Create(452, 0, 300, 40), colour => colour.Red < 100);
        Assert.That(withTime, Is.GreaterThan(without + 200));
        Assert.That(without, Is.GreaterThan(20));
    }

    /// <summary>A collage of these photos.</summary>
    private static Collage Make(IEnumerable<CollagePhoto> photos) => CollageMaker.Make([.. photos], Words);

    /// <summary>The picture of a collage.</summary>
    private static SKBitmap Open(Collage collage) => Drawn.Open(collage.Jpeg);
}
