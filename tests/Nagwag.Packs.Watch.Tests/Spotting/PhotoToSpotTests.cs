using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Spotting;

namespace Nagwag.Packs.Watch.Tests.Spotting;

/// <summary>Only a whole photo is looked at.</summary>
public class PhotoToSpotTests
{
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
