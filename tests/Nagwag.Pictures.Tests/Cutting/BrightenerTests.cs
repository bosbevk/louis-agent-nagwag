using Nagwag.Pictures.Cutting;
using Nagwag.Pictures.Opening;
using SkiaSharp;

namespace Nagwag.Pictures.Tests.Cutting;

/// <summary>How the light in the place itself guides the lift across the cut.</summary>
public sealed class BrightenerTests
{
    /// <summary>Three dark tones remain distinct beside a lamp, a white edge, a bright wall or a window.</summary>
    [Test]
    public void AWhitePatch_DoesNotHideTheDarkPlace()
    {
        var place = new PictureBox(0, 0, 160, 96);
        CheckTones(160, place, canvas => Pictures.Patch(canvas, 112, 16, 32, 32, SKColors.White));
        CheckTones(160, place, canvas => Pictures.Patch(canvas, 144, 0, 16, 96, SKColors.White));
        CheckTones(160, place, canvas => Pictures.Patch(canvas, 64, 0, 96, 96, SKColors.White));
        CheckTones(800, place, canvas => Pictures.Patch(canvas, 160, 0, 640, 96, SKColors.White));
    }

    /// <summary>The first 48 columns hold the darkest patch, even when 96 of the 160 columns are white.</summary>
    private static void CheckTones(int width, PictureBox place, Action<SKCanvas> light)
    {
        var jpeg = Pictures.Draw(width, 96, canvas =>
        {
            canvas.Clear(new SKColor(40, 40, 40));
            Pictures.Patch(canvas, 0, 0, 48, 96, new SKColor(10, 10, 10));
            Pictures.Patch(canvas, 48, 0, 8, 96, new SKColor(20, 20, 20));
            light(canvas);
        });
        var cut = PictureCutter.Cut(jpeg, 0, new CutOrder(new PictureBox(0, 0, width, 96), width, place));

        Assert.That(cut.Brighter, Is.True);
        using var image = Pictures.Open(cut.Jpeg);
        int dark = image.GetPixel(24, 48).Red;
        int middle = image.GetPixel(52, 48).Red;
        int last = image.GetPixel(60, 48).Red;
        Assert.That(dark, Is.GreaterThanOrEqualTo(20));
        Assert.That(middle - dark, Is.GreaterThanOrEqualTo(5));
        Assert.That(last - middle, Is.GreaterThanOrEqualTo(5));
    }

    /// <summary>A dark place left alone and a place already bright both keep their light and say so.</summary>
    [Test]
    public void WithoutARequestOrWithoutDarkness_TheLightStaysAsItWas()
    {
        var box = new PictureBox(0, 0, 80, 64);
        var dark = PictureCutter.Cut(Pictures.Grey(80, 64, 20), 0, new CutOrder(box, 80));
        var light = PictureCutter.Cut(Pictures.Grey(80, 64, 175), 0, new CutOrder(box, 80, box));

        Assert.That(dark.Brighter, Is.False);
        Assert.That(light.Brighter, Is.False);
        using var first = Pictures.Open(dark.Jpeg);
        using var second = Pictures.Open(light.Jpeg);
        Assert.That(first.GetPixel(40, 32).Red, Is.EqualTo(20).Within(3));
        Assert.That(second.GetPixel(40, 32).Red, Is.EqualTo(175).Within(3));
    }

    /// <summary>A dark red patch stays red when made brighter.</summary>
    [Test]
    public void ARedPatch_KeepsItsColour()
    {
        var jpeg = Pictures.Draw(80, 64, canvas => canvas.Clear(new SKColor(64, 8, 8)));
        var box = new PictureBox(0, 0, 80, 64);
        var cut = PictureCutter.Cut(jpeg, 0, new CutOrder(box, 80, box));

        Assert.That(cut.Brighter, Is.True);
        using var image = Pictures.Open(cut.Jpeg);
        var colour = image.GetPixel(40, 32);
        Assert.That(colour.Red * 2, Is.GreaterThanOrEqualTo(colour.Green * 3));
        Assert.That(colour.Red * 2, Is.GreaterThanOrEqualTo(colour.Blue * 3));
    }

    /// <summary>The box for measuring light may reach the edge of the cut but never beyond it.</summary>
    [Test]
    public void LightOutsideTheCut_IsRefused()
    {
        var jpeg = Pictures.Grey(80, 64, 20);
        var box = new PictureBox(8, 8, 72, 56);
        var order = new CutOrder(box, 80, new PictureBox(7, 8, 72, 56));

        var refusal = Assert.Throws<PictureRefusedException>(() => PictureCutter.Cut(jpeg, 0, order));
        Assert.That(refusal!.Fault, Is.EqualTo(PictureFault.BoxOutside));
    }

    /// <summary>The cap on the lift keeps near-black grain dark even with a one-pixel measure.</summary>
    [Test]
    public void NearBlack_IsLiftedOnlySoFar()
    {
        var box = new PictureBox(0, 0, 80, 64);
        var order = new CutOrder(box, 80, new PictureBox(40, 32, 41, 33));
        var cut = PictureCutter.Cut(Pictures.Grey(80, 64, 3), 0, order);

        Assert.That(cut.Brighter, Is.True);
        using var image = Pictures.Open(cut.Jpeg);
        Assert.That(image.GetPixel(40, 32).Red, Is.EqualTo(43).Within(3));
    }
}
