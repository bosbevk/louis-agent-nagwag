using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Spotting;

namespace Nagwag.Packs.Watch.Tests.Spotting;

/// <summary>Only a whole photo is looked at.</summary>
public class PhotoToSpotTests
{
    /// <summary>A look goes through all of a photo, unless the caller says that the next piece is enough.</summary>
    [Test]
    public void APhotoAsksForAllPieces_UnlessToldOtherwise()
    {
        var whole = new PictureToRead(new byte[] { 1 }, Strip: null);

        Assert.That(new PhotoToSpot(1, whole, takenAt: null).Care, Is.EqualTo(SpotterCare.AllPieces));
        Assert.That(
            new PhotoToSpot(2, whole, takenAt: null, SpotterCare.NextPiece).Care,
            Is.EqualTo(SpotterCare.NextPiece));
    }

    /// <summary>A part of a photo is refused, since its boxes would be shares of the part.</summary>
    [Test]
    public void APartOfAPhoto_IsRefused()
    {
        var whole = new PictureToRead(new byte[] { 1 }, Strip: null);

        Assert.That(() => new PhotoToSpot(1, whole, takenAt: null), Throws.Nothing);
        Assert.That(
            () => new PhotoToSpot(1, whole with { IsPart = true }, takenAt: null),
            Throws.ArgumentException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("picture"));
    }
}
