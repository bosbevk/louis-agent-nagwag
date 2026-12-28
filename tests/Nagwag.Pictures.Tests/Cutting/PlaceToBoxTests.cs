using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Pictures.Cutting;
using Nagwag.Pictures.Opening;

namespace Nagwag.Pictures.Tests.Cutting;

/// <summary>A place in shares of a photo is turned into the pixels the cutter takes.</summary>
public sealed class PlaceToBoxTests
{
    /// <summary>Shares made from pixels come back as those pixels.</summary>
    [Test]
    public void APlace_IsTheSamePixelsAgain()
    {
        var place = new ViewArea(99.0 / 2304, 57.0 / 1296, 301.0 / 2304, 203.0 / 1296);

        Assert.That(PictureBox.Of(place, new PictureSize(2304, 1296), 0),
            Is.EqualTo(new PictureBox(99, 57, 400, 260)));
    }

    /// <summary>
    /// The shares are of the photo above its strip, so a place to the photo's foot stops there and the cutter takes it.
    /// </summary>
    [Test]
    public void APlaceOnAPhotoWithAStrip_LiesAboveTheStrip()
    {
        var box = PictureBox.Of(new ViewArea(0.5, 0.5, 0.5, 0.5), new PictureSize(400, 240), 40);

        Assert.That(box, Is.EqualTo(new PictureBox(200, 100, 400, 200)));
        var cut = PictureCutter.Cut(Pictures.Grey(400, 240, 90), 40, new CutOrder(box, 400));
        Assert.That(cut.Size, Is.EqualTo(new PictureSize(200, 100)));
    }
}
