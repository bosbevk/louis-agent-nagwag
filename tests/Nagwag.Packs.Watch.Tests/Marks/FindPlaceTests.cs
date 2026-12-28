using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Marks.Checking;

namespace Nagwag.Packs.Watch.Tests.Marks;

/// <summary>A place a model says is checked and turned into shares of the photo, or there is none.</summary>
public sealed class FindPlaceTests
{
    private static readonly SeenSize Photo = new(1000, 1000, 1000);

    /// <summary>The Eye's photo of 1296 rows with a strip of 61 below it.</summary>
    private static readonly SeenSize Stripped = new(2304, 1357, 1296);

    /// <summary>Down to the photo's last row a place is kept, and its shares are of the photo alone.</summary>
    [Test]
    public void APlaceDownToTheStrip_IsGivenInSharesOfThePhoto() =>
        Assert.That(Stripped.FindPlace(new SaidPlace(0, 648, 1152, 1296)),
            Is.EqualTo(new ViewArea(0, 0.5, 0.5, 0.5)));

    /// <summary>
    /// Somebody the photo's lower edge cuts off, whose box runs a little into the strip, is boxed down to that edge.
    /// Further into it there is no place.
    /// </summary>
    [TestCase(1297, true)]
    [TestCase(1324, true)]
    [TestCase(1325, false)]
    public void APlaceThatReachesIntoTheStrip_EndsAtThePhoto(int bottom, bool isKept) =>
        Assert.That(Stripped.FindPlace(new SaidPlace(0, 648, 1152, bottom)),
            Is.EqualTo(isKept ? new ViewArea(0, 0.5, 0.5, 0.5) : null));

    /// <summary>Up to 28 pixels past any edge of the photo, that edge is taken.</summary>
    [TestCase(-28, 200, 100, 700, 0, 0.2, 0.1, 0.5)]
    [TestCase(200, -28, 700, 100, 0.2, 0, 0.5, 0.1)]
    [TestCase(500, 500, 1028, 1028, 0.5, 0.5, 0.5, 0.5)]
    public void APlaceJustPastAnEdge_EndsThere(int left, int top, int right, int bottom, double x, double y,
        double wide, double high) =>
        Assert.That(Photo.FindPlace(new SaidPlace(left, top, right, bottom)),
            Is.EqualTo(new ViewArea(x, y, wide, high)));

    /// <summary>A good place is the same place, in shares.</summary>
    [Test]
    public void AGoodPlace_IsGivenInShares() =>
        Assert.That(Photo.FindPlace(new SaidPlace(100, 200, 350, 700)),
            Is.EqualTo(new ViewArea(0.1, 0.2, 0.25, 0.5)));

    /// <summary>A place right against the photo's far edges is inside it, wherever it starts.</summary>
    [Test]
    public void APlaceToTheFarEdges_IsKept()
    {
        var photo = new SeenSize(2304, 1296, 1296);

        var lost = Enumerable.Range(250, 1000)
            .Where(start => photo.FindPlace(new SaidPlace(start, start, 2304, 1296)) is null);

        Assert.That(lost, Is.Empty);
    }

    /// <summary>A missing number, wrong or outside edges, and a place too small or too large give none.</summary>
    [TestCase(null, 100, 200, 200)]
    [TestCase(100, null, 200, 200)]
    [TestCase(100, 100, null, 200)]
    [TestCase(100, 100, 200, null)]
    [TestCase(200, 100, 100, 200)]
    [TestCase(100, 200, 200, 100)]
    [TestCase(100, 100, int.MinValue, 200)]
    [TestCase(-29, 100, 200, 200)]
    [TestCase(100, -29, 200, 200)]
    [TestCase(900, 100, 1029, 200)]
    [TestCase(100, 900, 200, 1029)]
    [TestCase(-28, 100, 27, 200)]
    [TestCase(973, 100, 1028, 200)]
    [TestCase(1001, 100, 1028, 200)]
    [TestCase(-28, -28, 1028, 1028)]
    [TestCase(int.MinValue, int.MinValue, int.MaxValue, int.MaxValue)]
    [TestCase(100, 100, 127, 200)]
    [TestCase(100, 100, 200, 127)]
    [TestCase(0, 0, 1000, 801)]
    public void ABadPlace_IsNone(int? left, int? top, int? right, int? bottom) =>
        Assert.That(Photo.FindPlace(new SaidPlace(left, top, right, bottom)), Is.Null);

    /// <summary>Just inside each bound a place is still one.</summary>
    [TestCase(100, 100, 128, 200)]
    [TestCase(100, 100, 200, 128)]
    [TestCase(0, 0, 1000, 800)]
    [TestCase(900, 900, 1000, 1000)]
    public void APlaceJustInsideTheBounds_IsKept(int left, int top, int right, int bottom) =>
        Assert.That(Photo.FindPlace(new SaidPlace(left, top, right, bottom)), Is.Not.Null);

    /// <summary>In a very large picture 28 pixels can be a sliver of the view, which is none.</summary>
    [TestCase(39, false)]
    [TestCase(40, true)]
    public void ASliverOfTheView_IsNone(int across, bool isKept)
    {
        var place = new SeenSize(4000, 3000, 3000).FindPlace(new SaidPlace(100, 100, 100 + across, 200));

        Assert.That(place is not null, Is.EqualTo(isKept));
    }
}
