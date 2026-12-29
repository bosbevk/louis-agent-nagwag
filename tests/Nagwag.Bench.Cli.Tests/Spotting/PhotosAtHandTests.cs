using Nagwag.Bench.Cli.Spotting;
using Nagwag.Bench.Cli.Spotting.Failures;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Spotting;

namespace Nagwag.Bench.Cli.Tests.Spotting;

/// <summary>A photo of the Eye is at hand for one turn of the spotter and not a moment longer.</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class PhotosAtHandTests
{
    private readonly PhotosAtHand _photos = new();

    /// <summary>Once its turn has ended a photo is gone, also when nobody ever took it.</summary>
    [Test]
    public void OnceItsTurnEnded_APhotoIsGone()
    {
        _photos.Hold(Photo(17)).Dispose();

        Assert.That(_photos.Take(17), Is.Null);
    }

    /// <summary>There is room for one, and a second one is refused, also when the first was taken already.</summary>
    [Test]
    public void ASecondPhoto_IsRefused_WhileTheFirstsTurnRuns([Values] bool isTaken)
    {
        using var held = _photos.Hold(Photo(17));
        if (isTaken) _photos.Take(17);

        var refused = Assert.Throws<SpotterAskException>(() => _photos.Hold(Photo(18)));

        Assert.Multiple(() =>
        {
            Assert.That(refused!.Why, Is.EqualTo(SpotterAskFailure.HandFull));
            Assert.That(_photos.Take(18), Is.Null);
        });
    }

    /// <summary>A turn that ends twice takes nothing from the turn after it.</summary>
    [Test]
    public void ATurnThatEndedBefore_LeavesTheNextPhoto()
    {
        var first = _photos.Hold(Photo(17));
        first.Dispose();
        var next = Photo(18);
        using var second = _photos.Hold(next);

        first.Dispose();

        Assert.That(_photos.Take(18), Is.SameAs(next));
    }

    /// <summary>A whole photo of this number.</summary>
    private static PhotoToSpot Photo(long number) =>
        new(number, new PictureToRead(new byte[] { 1 }, Strip: null), takenAt: null);
}
