using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Pictures.Opening;
using Nagwag.Pictures.Pressing;
using SkiaSharp;
using Drawn = Nagwag.Pictures.Tests.Cutting.Pictures;

namespace Nagwag.Pictures.Tests.Pressing;

/// <summary>A photo's strip is left out, and each place asked for is pressed into its own square.</summary>
public sealed class PicturePresserTests
{
    /// <summary>The whole view.</summary>
    private static readonly ViewArea Whole = new(0, 0, 1, 1);

    /// <summary>Each place comes back as its own square, in the order asked.</summary>
    [Test]
    public void EachPlace_IsItsOwnSquare_InTheOrderAsked()
    {
        var jpeg = Drawn.Draw(160, 64, canvas =>
        {
            canvas.Clear(SKColors.Black);
            Drawn.Patch(canvas, 80, 0, 80, 64, SKColors.White);
        });

        var squares = PicturePresser.Press(
            jpeg, 0, 4, [new ViewArea(0.5, 0, 0.5, 1), new ViewArea(0, 0, 0.5, 1)]);

        Assert.That(squares, Has.Count.EqualTo(2));
        Assert.That(squares[0], Has.Length.EqualTo(4 * 4 * 3).And.All.GreaterThanOrEqualTo(250));
        Assert.That(squares[1], Has.Length.EqualTo(4 * 4 * 3).And.All.LessThanOrEqualTo(5));
    }

    /// <summary>The strip under the photo is no part of any place.</summary>
    [Test]
    public void TheStrip_IsNeverInIt()
    {
        var jpeg = Drawn.Draw(160, 96, canvas =>
        {
            canvas.Clear(SKColors.Black);
            Drawn.Patch(canvas, 0, 64, 160, 32, SKColors.White);
        });

        var squares = PicturePresser.Press(jpeg, 32, 8, [Whole]);

        Assert.That(squares, Has.Count.EqualTo(1));
        Assert.That(squares[0], Has.Length.EqualTo(8 * 8 * 3).And.All.LessThanOrEqualTo(5));
    }

    /// <summary>A photo with nothing on it goes the same way, and is grey all over.</summary>
    [Test]
    public void ABlankPicture_IsPressedAsAPhotoIs()
    {
        var squares = PicturePresser.Press(BlankPicture.Make(2304, 1296), 0, 8, [Whole]);

        Assert.That(squares.Single(), Has.Length.EqualTo(8 * 8 * 3).And.All.InRange(125, 131));
        Assert.That(() => BlankPicture.Make(0, 1296), Throws.TypeOf<PictureRefusedException>());
    }

    /// <summary>A photo that ends early, and bytes that are no photo, are refused.</summary>
    [Test]
    public void ADamagedPhoto_IsRefused()
    {
        var jpeg = Drawn.Grey(160, 96, 100);

        AssertRefused(jpeg[..(jpeg.Length / 2)], 0, 8, PictureFault.Unreadable);
        AssertRefused([1, 2, 3], 0, 8, PictureFault.Unreadable);
    }

    /// <summary>A square of no size, or of a huge one, is refused.</summary>
    [TestCase(0)]
    [TestCase(OpeningLimits.MaxLongSide + 1)]
    public void ASideOutsideItsRange_IsRefused(int side) =>
        AssertRefused(Drawn.Grey(160, 96, 100), 0, side, PictureFault.TooLarge);

    /// <summary>Pressing the whole of this photo is refused for this reason.</summary>
    private static void AssertRefused(byte[] jpeg, int stripHeight, int side, PictureFault fault) =>
        Assert.That(
            () => PicturePresser.Press(jpeg, stripHeight, side, [Whole]),
            Throws.TypeOf<PictureRefusedException>()
                .With.Property(nameof(PictureRefusedException.Fault)).EqualTo(fault));
}
