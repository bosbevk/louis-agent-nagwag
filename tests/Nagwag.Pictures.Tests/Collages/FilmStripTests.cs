using System.Diagnostics;
using Nagwag.Pictures.Collages;
using Nagwag.Pictures.Opening;
using SkiaSharp;
using Drawn = Nagwag.Pictures.Tests.Cutting.Pictures;
using static Nagwag.Pictures.Tests.Collages.Visit;

namespace Nagwag.Pictures.Tests.Collages;

/// <summary>A film strip of whole photos: its size, where each photo stands and what is round them.</summary>
public sealed class FilmStripTests
{
    private static readonly SKColor Night = new(0x11, 0x0a, 0x3d);
    private static readonly SKColor Purple = new(0x6c, 0x4c, 0xff);

    private static readonly SKColor[] Six =
        [SKColors.Red, SKColors.Lime, SKColors.Blue, SKColors.Yellow, SKColors.Magenta, SKColors.Cyan];

    /// <summary>Six photos are two rows of three, the oldest first, whatever order they come in.</summary>
    [Test]
    public void SixPhotos_AreTwoRowsOfThree_OldestFirst()
    {
        using var picture = Open([.. Enumerable.Range(1, 6).Reverse().Select(number => Wide(number, Six[number - 1]))]);

        Assert.That((picture.Width, picture.Height), Is.EqualTo((2014, 846)));
        for (var index = 0; index < 6; index++)
        {
            var middle = picture.GetPixel(64 + (index % 3 * 650) + 320, (index / 3 * 426) + 42 + 180);
            Assert.That(IsNear(middle, Six[index]), Is.True, $"photo {index + 1}");
        }
    }

    /// <summary>A strip of fewer photos is shorter, and its film ends with its last photo.</summary>
    [TestCase(1, 714, 420)]
    [TestCase(3, 2014, 420)]
    [TestCase(4, 1364, 846)]
    [TestCase(5, 2014, 846)]
    public void FewerPhotos_AreAShorterStrip(int count, int width, int height)
    {
        using var picture = Open([.. Enumerable.Range(1, count).Select(number => Wide(number, SKColors.Red))]);

        Assert.That((picture.Width, picture.Height), Is.EqualTo((width, height)));
        Assert.That(IsNear(picture.GetPixel(width - 5, height - 200), count == 5 ? SKColors.White : Night), Is.True);
    }

    /// <summary>A photo that can't be read is named and leaves no hole.</summary>
    [Test]
    public void ABrokenPhoto_LeavesNoHole()
    {
        var strip = FilmStripMaker.Make(
            [Wide(1, SKColors.Red), Photo(2, [0xFF, 0xD8, 0xFF, 0xD9]), Wide(3, SKColors.Blue)]);

        using var picture = Drawn.Open(strip.Jpeg);
        Assert.That(strip.LeftOut, Is.EqualTo(new long[] { 2 }));
        Assert.That(strip.Whole, Is.EqualTo(new long[] { 1, 3 }));
        Assert.That((picture.Width, strip.Size.Width), Is.EqualTo((1364, 1364)));
        Assert.That(IsNear(picture.GetPixel(64 + 650 + 320, 200), SKColors.Blue), Is.True);
    }

    /// <summary>Every edge of a photo is there, in its own shape, with the film round it.</summary>
    [TestCase(1536, 864, 640, 360)]
    [TestCase(1200, 900, 640, 480)]
    [TestCase(900, 1200, 480, 640)]
    public void APhoto_IsWhole_AndKeepsItsShape(int width, int height, int across, int down)
    {
        var jpeg = Drawn.Draw(width, height, canvas =>
        {
            canvas.Clear(SKColors.Lime);
            using var inner = new SKPaint { Color = SKColors.Red };
            canvas.DrawRect(40, 40, width - 80, height - 80, inner);
        });

        using var picture = Open([Photo(1, jpeg)]);

        var photo = SKRectI.Create(64 + ((640 - across) / 2), 42, across, down);
        Assert.That(picture.Height, Is.EqualTo(down + 60));
        foreach (var (x, y) in new[]
                 {
                     (photo.Left + 5, photo.MidY), (photo.Right - 6, photo.MidY),
                     (photo.MidX, photo.Top + 5), (photo.MidX, photo.Bottom - 6)
                 })
            Assert.That(IsNear(picture.GetPixel(x, y), SKColors.Lime), Is.True, $"{x}, {y}");
        Assert.That(IsNear(picture.GetPixel(photo.Right + 4, photo.MidY), Night), Is.True);
    }

    /// <summary>The holes are above and below each row, and the round mark stands before the first row only.</summary>
    [Test]
    public void TheFilm_HasItsHoles_AndTheMarkBeforeTheFirstRow()
    {
        using var picture = Open([.. Enumerable.Range(1, 6).Select(number => Wide(number, SKColors.Black))]);

        foreach (var y in new[] { 9, 411, 435, 837 })
            Assert.That(IsNear(picture.GetPixel(15, y), Purple), Is.True, $"a hole at {y}");
        Assert.That(IsNear(picture.GetPixel(18, 210), Purple), Is.True, "the mark");
        Assert.That(IsNear(picture.GetPixel(30, 210), SKColors.White), Is.True, "its letter");
        Assert.That(IsNear(picture.GetPixel(10, 189), Night), Is.True, "it is round");
        Assert.That(IsNear(picture.GetPixel(18, 636), Night), Is.True, "none before the second row");
    }

    /// <summary>
    /// A green number and a white time stand over the photo and never on it. A computer with no typeface writes
    /// nothing, and there this is not asked.
    /// </summary>
    [Test]
    public void TheNumberAndTheTime_StandOverTheirPhoto()
    {
        using var font = new SKFont(SKTypeface.Default, 17);
        Assume.That(font.MeasureText("8"), Is.GreaterThan(0));
        var photo = Wide(48, SKColors.Black) with { Time = $"Friday 1 January 2027   14:00:00.5{new string('8', 99)}" };

        using var picture = Open([photo]);

        Assert.That(Count(picture, SKRectI.Create(64, 18, 22, 24), colour => colour.Green > 150), Is.GreaterThan(20));
        Assert.That(Count(picture, SKRectI.Create(96, 18, 300, 24), colour => colour.Red > 200), Is.GreaterThan(200));
        Assert.That(Count(picture, SKRectI.Create(706, 18, 8, 24), colour => colour.Red > 100), Is.Zero);
        Assert.That(Count(picture, SKRectI.Create(66, 46, 636, 352), colour => colour.Green > 60), Is.Zero);
    }

    /// <summary>With no photo that can be read there is no strip, and more than six are the caller's mistake.</summary>
    [Test]
    public void NoPhotoOrTooMany_AreRefused()
    {
        Assert.That(() => FilmStripMaker.Make([Photo(1, [0xFF])]), Throws.TypeOf<PictureRefusedException>()
            .With.Property(nameof(PictureRefusedException.Fault)).EqualTo(PictureFault.TooFewPhotos));
        Assert.That(() => FilmStripMaker.Make([.. Enumerable.Repeat(Wide(1, SKColors.Red), 7)]),
            Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    /// <summary>Six photos of the Eye's fast size are a strip in far less time than a model takes to read it.</summary>
    [Test]
    [NonParallelizable]
    public void SixPhotos_AreDrawnQuickly()
    {
        CollagePhoto[] photos = [.. Enumerable.Range(1, 6).Select(number => Wide(number, Six[number - 1]))];
        FilmStripMaker.Make(photos);

        // The quickest of a few, so a busy computer fails nothing.
        var quickest = Enumerable.Range(0, 5).Min(_ =>
        {
            var began = Stopwatch.GetTimestamp();
            FilmStripMaker.Make(photos);
            return Stopwatch.GetElapsedTime(began).TotalMilliseconds;
        });

        Assert.That(quickest, Is.LessThan(200));
    }

    /// <summary>A photo of one colour, of the size the fast photos have.</summary>
    private static CollagePhoto Wide(long number, SKColor colour) =>
        Photo(number, Drawn.Draw(1536, 864, canvas => canvas.Clear(colour)));

    /// <summary>The picture of a strip of these photos.</summary>
    private static SKBitmap Open(CollagePhoto[] photos) => Drawn.Open(FilmStripMaker.Make(photos).Jpeg);
}
