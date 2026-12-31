using Nagwag.Pictures.Cutting;
using Nagwag.Pictures.Opening;
using SkiaSharp;

namespace Nagwag.Pictures.Tests.Cutting;

/// <summary>Where the cutter takes its pixels and which boxes it refuses.</summary>
public sealed class PictureCutterTests
{
    /// <summary>The four edges are allowed. A pixel beyond any one of them is outside.</summary>
    [Test]
    public void OnePixelOutside_IsRefusedAtEachEdge()
    {
        var jpeg = Pictures.Grey(80, 60, 75);
        Outside(jpeg, new PictureBox(-1, 0, 80, 60));
        Outside(jpeg, new PictureBox(0, -1, 80, 60));
        Outside(jpeg, new PictureBox(0, 0, 81, 60));
        Outside(jpeg, new PictureBox(0, 0, 80, 61));

        var cut = PictureCutter.Cut(jpeg, 0, new CutOrder(new PictureBox(0, 0, 80, 60), 80));
        Assert.That(cut.Size, Is.EqualTo(new PictureSize(80, 60)));
    }

    /// <summary>The box must have two positive sides, with its edges given in order.</summary>
    [Test]
    public void AnEmptyOrReversedBox_IsRefused()
    {
        var jpeg = Pictures.Grey(80, 60, 75);
        Outside(jpeg, new PictureBox(10, 10, 10, 40));
        Outside(jpeg, new PictureBox(10, 10, 40, 10));
        Outside(jpeg, new PictureBox(40, 10, 10, 40));
        Outside(jpeg, new PictureBox(10, 40, 40, 10));
    }

    /// <summary>Across and down lead to the red patch near the top of the wide photo.</summary>
    [Test]
    public void TheCut_ShowsThePatchAskedFor()
    {
        var jpeg = Pictures.Draw(192, 128, canvas =>
        {
            canvas.Clear(SKColors.Blue);
            Pictures.Patch(canvas, 96, 16, 32, 32, SKColors.Red);
        });
        var box = new PictureBox(96, 16, 128, 48);
        var cut = PictureCutter.Cut(jpeg, 0, new CutOrder(box, 64));

        Assert.That(cut.Box, Is.EqualTo(box));
        using var image = Pictures.Open(cut.Jpeg);
        Assert.That((image.Width, image.Height), Is.EqualTo((32, 32)));
        var centre = image.GetPixel(16, 16);
        Assert.That(centre.Red, Is.GreaterThan(220));
        Assert.That(centre.Blue, Is.LessThan(30));
    }

    /// <summary>Two-pixel stripes across the pairs a half-size copy would average stay sharp in the cut.</summary>
    [Test]
    public void TwoPixelStripes_StaySharpAtFullSize()
    {
        var jpeg = Pictures.Draw(2304, 1296, canvas =>
        {
            canvas.Clear(SKColors.Black);
            for (int x = 801; x < 1100; x += 4)
                Pictures.Patch(canvas, x, 400, 2, 200, SKColors.White);
        });
        var box = new PictureBox(800, 400, 1100, 600);
        var cut = PictureCutter.Cut(jpeg, 0, new CutOrder(box, 2576));

        Assert.That(cut.Size, Is.EqualTo(new PictureSize(300, 200)));
        using var image = Pictures.Open(cut.Jpeg);
        Assert.That((image.Width, image.Height), Is.EqualTo((300, 200)));
        for (int x = 40; x < 260; x++)
        {
            var expected = x % 4 is 1 or 2 ? 255 : 0;
            Assert.That(image.GetPixel(x, 100).Red, Is.EqualTo(expected).Within(12));
        }
    }

    /// <summary>Only a whole picture wider than the normal look is made smaller.</summary>
    [Test]
    public void TheNormalLook_ShrinksButNeverEnlarges()
    {
        var whole = new CutOrder(new PictureBox(0, 0, 2304, 1296), 1152);
        var small = new CutOrder(new PictureBox(0, 0, 900, 500), 1152);
        var normal = PictureCutter.Cut(Pictures.Grey(2304, 1296, 50), 0, whole);
        var kept = PictureCutter.Cut(Pictures.Grey(900, 500, 50), 0, small);

        Assert.That(normal.Size, Is.EqualTo(new PictureSize(1152, 648)));
        Assert.That(kept.Size, Is.EqualTo(new PictureSize(900, 500)));
        using var first = Pictures.Open(normal.Jpeg);
        using var second = Pictures.Open(kept.Jpeg);
        Assert.That((first.Width, first.Height), Is.EqualTo((1152, 648)));
        Assert.That((second.Width, second.Height), Is.EqualTo((900, 500)));
    }

    /// <summary>Only an order that asks for it draws a small box larger.</summary>
    [Test]
    public void AnOrderThatEnlarges_DrawsASmallBoxLarger()
    {
        var order = new CutOrder(new PictureBox(100, 100, 420, 420), 448) { Enlarges = true };

        Assert.That(PictureCutter.Cut(Pictures.Grey(900, 500, 50), 0, order).Size,
            Is.EqualTo(new PictureSize(448, 448)));
    }

    /// <summary>A box outside the photo gets its own refusal.</summary>
    private static void Outside(byte[] jpeg, PictureBox box)
    {
        var refusal = Assert.Throws<PictureRefusedException>(() => PictureCutter.Cut(jpeg, 0, new CutOrder(box, 80)));
        Assert.That(refusal!.Fault, Is.EqualTo(PictureFault.BoxOutside));
    }
}
