using Nagwag.Pictures.Cutting;
using Nagwag.Pictures.Pressing;

namespace Nagwag.Pictures.Tests.Pressing;

/// <summary>
/// The pressing reads two pixels each way, at the middle of each new pixel, and never smooths the ones it passes over.
/// The numbers here are worked out by hand, on raw pixels, since a JPEG changes them.
/// </summary>
public sealed class BilinearTests
{
    /// <summary>The tones across the worked picture.</summary>
    private static readonly byte[] Row = [0, 100, 200, 0, 0, 40, 80, 0];

    /// <summary>
    /// Eight by eight to two by two reads at 1.5 and 5.5 both ways. One that smooths would give 78, 33 over 86, 41.
    /// </summary>
    [Test]
    public void ShrinkingReadsTwoPixels_AndNeverSmooths()
    {
        var square = Pixels(8, 8, (x, y) => Grey(Row[x] + (2 * y)));
        var line = Pixels(8, 1, (x, _) => Grey(Row[x]));

        var small = Bilinear.Press(square, 8 * 4, new PictureBox(0, 0, 8, 8), 2);
        var three = Bilinear.Press(line, 8 * 4, new PictureBox(0, 0, 8, 1), 3);

        Assert.That(Reds(small), Is.EqualTo(new float[] { 153, 63, 161, 71 }));
        Assert.That(Reds(three)[..3], Is.EqualTo(new[] { 83.3333f, 0, 66.6667f }).Within(0.001f));
    }

    /// <summary>A picture made larger takes its edge pixels as they are, and reads nothing past them.</summary>
    [Test]
    public void GrowingClampsAtTheEdge()
    {
        var line = Pixels(2, 1, (x, _) => Grey(10 + (10 * x)));

        var four = Bilinear.Press(line, 2 * 4, new PictureBox(0, 0, 2, 1), 4);

        Assert.That(Reds(four)[..4], Is.EqualTo(new[] { 10f, 12.5f, 17.5f, 20f }));
    }

    /// <summary>Each pixel keeps red, green and blue in that order.</summary>
    [Test]
    public void TheThreeColours_StayApart()
    {
        var pixel = Pixels(1, 1, (_, _) => (200, 100, 50));

        var square = Bilinear.Press(pixel, 4, new PictureBox(0, 0, 1, 1), 1);

        Assert.That(square, Is.EqualTo(new float[] { 200, 100, 50 }));
    }

    /// <summary>A piece of a picture is pressed as if nothing lay beside it.</summary>
    [Test]
    public void APiece_ReadsNothingBesideItself()
    {
        var pixels = Pixels(4, 4, (x, y) => Grey(x is 1 or 2 && y is 1 or 2 ? 100 : 255));

        var square = Bilinear.Press(pixels, 4 * 4, new PictureBox(1, 1, 3, 3), 5);

        Assert.That(square, Has.Length.EqualTo(5 * 5 * 3).And.All.EqualTo(100));
    }

    /// <summary>The red number of each pixel of a square, row by row.</summary>
    private static float[] Reds(float[] square) => [.. square.Where((_, at) => at % 3 == 0)];

    /// <summary>One tone in all three colours.</summary>
    private static (byte Red, byte Green, byte Blue) Grey(int tone) => ((byte)tone, (byte)tone, (byte)tone);

    /// <summary>A picture's raw pixels, four bytes each: red, green, blue and one unused.</summary>
    private static byte[] Pixels(int width, int height, Func<int, int, (byte Red, byte Green, byte Blue)> colour)
    {
        var pixels = new byte[width * height * 4];
        for (var at = 0; at < width * height; at++)
        {
            var (red, green, blue) = colour(at % width, at / width);
            (pixels[at * 4], pixels[(at * 4) + 1], pixels[(at * 4) + 2], pixels[(at * 4) + 3]) =
                (red, green, blue, 255);
        }

        return pixels;
    }
}
