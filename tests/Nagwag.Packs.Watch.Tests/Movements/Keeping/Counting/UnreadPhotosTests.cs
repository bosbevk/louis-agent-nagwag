using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Keeping.Counting;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Losing;

namespace Nagwag.Packs.Watch.Tests.Movements.Keeping.Counting;

/// <summary>Which photos count as kept and not looked at: each once, and never one a look was given.</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class UnreadPhotosTests
{
    private readonly UnreadPhotos _unread = new();

    /// <summary>The photo that closes one packet begins the next, and counts once.</summary>
    [Test]
    public void APhotoInTwoPackets_CountsOnce()
    {
        var (first, shared, last) = (Take(), Take(), Take());
        _unread.Add([first, shared]);
        _unread.Add([shared, last]);

        Assert.That(_unread.Count, Is.EqualTo(3));
    }

    /// <summary>A look may have a photo before its packet is let go, or after. It doesn't count either way.</summary>
    [TestCase(true)]
    [TestCase(false)]
    public void APhotoALookWasGiven_DoesNotCount(bool isBefore)
    {
        var (looked, other) = (Take(), Take());
        if (isBefore) _unread.LeaveOut(looked);
        _unread.Add([looked, other]);
        if (!isBefore) _unread.LeaveOut(looked);
        _unread.LeaveOut(looked);
        _unread.Add([looked]);

        Assert.That(_unread.Count, Is.EqualTo(1));
    }

    /// <summary>A photo the disk never took is lost, and isn't counted as kept beside that.</summary>
    [TestCase(null, 0, 2)]
    [TestCase(LossCause.DiskFull, 2, 0)]
    public async Task APhotoThatIsLost_IsNotCountedAsKept(LossCause? cause, int lost, int notLooked)
    {
        var photos = new PassedPhotos { Keeper = new NotedPhotos { Write = () => Task.FromResult(cause) } };
        EyePhoto[] taken = [Take(), Take()];
        foreach (var photo in taken) await photos.StoreAsync(photo, 0, CancellationToken.None);
        photos.Unread.Add(taken);

        Assert.That((photos.Count.Taken, photos.Count.Lost, photos.Count.NotLooked),
            Is.EqualTo((2L, (long)lost, (long)notLooked)));
    }

    private static EyePhoto Take() => new(new byte[] { 1 }, "");
}
