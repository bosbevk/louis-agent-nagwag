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

    /// <summary>One row further is the strip, and then there is no place.</summary>
    [Test]
    public void APlaceThatReachesIntoTheStrip_IsNone() =>
        Assert.That(Stripped.FindPlace(new SaidPlace(0, 648, 1152, 1297)), Is.Null);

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
    [TestCase(-1, 100, 200, 200)]
    [TestCase(100, -1, 200, 200)]
    [TestCase(900, 100, 1001, 200)]
    [TestCase(100, 900, 200, 1001)]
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
