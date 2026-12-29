using Nagwag.Packs.Watch.Marks.Scales;
using Nagwag.Pictures.Cutting;
using Nagwag.Pictures.Opening;

namespace Nagwag.Packs.Watch.Tests.Marks.Scales;

/// <summary>
/// Places in thousandths of each side of the picture as it was sent, its strip with it. Whatever can't be right is no
/// place.
/// </summary>
public sealed class ThousandthsTests
{
    /// <summary>
    /// Measured on two pictures of the Eye's size: the place stands where the person is, in the picture's own pixels.
    /// </summary>
    [TestCase(658, 353, 831, 884, 1516, 479, 1915, 1200)]
    [TestCase(788, 407, 923, 865, 1816, 552, 2127, 1174)]
    public void APlace_IsOfTheWholePictureThatWasSent(int left, int top, int right, int bottom, int x, int y,
        int toX, int toY)
    {
        var place = ScaleFor(2304, 1357, 61).FindPlace(left, top, right, bottom);

        Assert.That(place is null ? null : PictureBox.Of(place, new PictureSize(2304, 1357), 61),
            Is.EqualTo(new PictureBox(x, y, toX, toY)));
    }

    /// <summary>
    /// A picture made smaller before it was sent, strip and all, has the same thousandths, so the place lands on the
    /// same part of the photo.
    /// </summary>
    [Test]
    public void ASmallerPicture_HasTheSameThousandths()
    {
        var whole = ScaleFor(2304, 1356, 60).FindPlace(788, 407, 923, 865);
        var small = ScaleFor(1152, 678, 30).FindPlace(788, 407, 923, 865);

        Assert.That(small, Is.Not.Null.And.EqualTo(whole));
    }

    /// <summary>A place that reaches a little into the strip ends at the photo. Further in there is none.</summary>
    [TestCase(950, true)]
    [TestCase(970, true)]
    [TestCase(971, false)]
    [TestCase(1000, false)]
    public void APlaceThatReachesIntoTheStrip_EndsAtThePhoto(int bottom, bool isKept)
    {
        var place = ScaleFor(1000, 1000, 50).FindPlace(100, 475, 300, bottom);

        Assert.That(place is { Top: 0.5, Height: 0.5 }, Is.EqualTo(isKept));
    }

    /// <summary>
    /// A number past the side was counted in something else, turned edges bound nothing, and a place a few thousandths
    /// wide is what a model says when it counts in no scale we know. None of them is a place.
    /// </summary>
    [TestCase(658, 353, 1001, 884)]
    [TestCase(658, 353, 831, 1001)]
    [TestCase(1516, 479, 1915, 1200)]
    [TestCase(-1, 353, 831, 884)]
    [TestCase(831, 353, 658, 884)]
    [TestCase(658, 884, 831, 353)]
    [TestCase(1, 5, 7, 29)]
    [TestCase(100, 100, 111, 200)]
    [TestCase(0, 0, 1000, 801)]
    [TestCase(null, 353, 831, 884)]
    public void APlaceThatCantBeRight_IsNone(int? left, int? top, int? right, int? bottom) =>
        Assert.That(ScaleFor(2304, 1296, 0).FindPlace(left, top, right, bottom), Is.Null);

    /// <summary>Just inside each bound a place is still one.</summary>
    [TestCase(0, 0, 12, 200)]
    [TestCase(100, 988, 200, 1000)]
    [TestCase(0, 0, 1000, 800)]
    public void APlaceJustInsideTheBounds_IsKept(int left, int top, int right, int bottom) =>
        Assert.That(ScaleFor(2304, 1296, 0).FindPlace(left, top, right, bottom), Is.Not.Null);

    /// <summary>How places are counted in a picture of this size, this many rows of it a strip.</summary>
    private static PlaceScale ScaleFor(int width, int height, int stripRows) =>
        new Thousandths().ScaleFor(width, height, height - stripRows);
}
