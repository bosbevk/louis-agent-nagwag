using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Strip;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Cutting;
using Nagwag.Pictures.Cutting;
using Nagwag.Pictures.Opening;
using Nagwag.Testing;

namespace Nagwag.Packs.Watch.Tests.Photos.Cutting;

/// <summary>A close-up is a square with room round its place, never outside the photo.</summary>
public sealed class SpotCloseUpTests
{
    /// <summary>The square is 1.6 times the longer side, at least 320, and moves in at an edge or a corner.</summary>
    [TestCase(900, 400, 1000, 800, 630, 280, 1270, 920)]
    [TestCase(900, 500, 940, 560, 760, 370, 1080, 690)]
    [TestCase(0, 0, 40, 60, 0, 0, 320, 320)]
    [TestCase(1880, 1000, 1920, 1080, 1600, 760, 1920, 1080)]
    [TestCase(500, 0, 900, 1080, 0, 0, 1728, 1080)]
    public void TheSquare_LiesRoundThePlace_InsideThePhoto(int left, int top, int right, int bottom, int fromLeft,
        int fromTop, int toRight, int toBottom)
    {
        var square = SpotCloseUp.FindSquare(new PictureBox(left, top, right, bottom), 1920, 1080);

        Assert.That(square, Is.EqualTo(new PictureBox(fromLeft, fromTop, toRight, toBottom)));
    }

    /// <summary>A small place is drawn as large as any other, and carries no strip of ours.</summary>
    [Test]
    public void ASmallPlace_IsDrawnLarger()
    {
        var jpeg = File.ReadAllBytes(
            RepositoryFolder.PathOf("src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg"));

        var cut = SpotCloseUp.Cut(new EyePhoto(jpeg, ""), new ViewArea(0.5, 0.5, 0.02, 0.05));

        Assert.That(PictureSize.TryRead(cut.Jpeg.Span), Is.EqualTo(new PictureSize(448, 448)));
        Assert.That(cut.StripRows, Is.Zero);
    }

    /// <summary>The strip at the bottom of a photo is in no close-up, not even in one of the lowest place.</summary>
    [Test]
    public void TheStrip_IsLeftOut()
    {
        const int Rows = 40;
        var jpeg = File.ReadAllBytes(
            RepositoryFolder.PathOf("src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg"));
        var size = PictureSize.TryRead(jpeg)!;
        var photo = new EyePhoto(jpeg, "")
        {
            Strip = new StripReply(StripOutcome.PutOn, Rows, size.Height - Rows)
        };

        var cut = SpotCloseUp.Cut(photo, new ViewArea(0, 0.9, 0.05, 0.1));

        var above = size.Height - Rows;
        var order = new CutOrder(new PictureBox(0, above - 320, 320, above), SpotCloseUp.Side) { Enlarges = true };
        Assert.That(cut.Jpeg.ToArray(), Is.EqualTo(PictureCutter.Cut(jpeg, Rows, order).Jpeg));
    }
}
