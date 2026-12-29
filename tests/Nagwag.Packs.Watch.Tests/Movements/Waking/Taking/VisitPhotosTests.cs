using Microsoft.Extensions.Time.Testing;
using Nagwag.Packs.Watch.Movements.Waking.Taking;
using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Taking;

/// <summary>Which photos of a visit are kept, which one is read next, and what a collage gets of them.</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class VisitPhotosTests
{
    private static readonly DateTimeOffset Began = new(2027, 1, 10, 18, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Fresh = TimeSpan.FromSeconds(3);

    private readonly FakeTimeProvider _clock = new(Began);
    private readonly HashSet<EyePhoto> _told = new(ReferenceEqualityComparer.Instance);

    /// <summary>The newest is read, once, and those before it stay for the collage in their order.</summary>
    [Test]
    public void TheNewestIsRead_AndTheSkippedOnesStayInOrder()
    {
        var photos = Keep(most: 10);
        var taken = Add(photos, 3);

        var newest = photos.TakeNewest(Fresh, movedAt: null);
        var skipped = photos.NoteReading(newest!);

        Assert.Multiple(() =>
        {
            Assert.That(newest, Is.SameAs(taken[2]));
            Assert.That(skipped, Is.EqualTo(2));
            Assert.That(photos.TakeNewest(Fresh, movedAt: null), Is.Null);
            Assert.That(photos.ListLast(2).Select(photo => (photo.Number, photo.At)), Is.EqualTo(new[]
            {
                (2, Began.AddSeconds(1)), (3, Began.AddSeconds(2))
            }));
        });
    }

    /// <summary>One that came too long ago isn't read as if it were now, nor is one from before a movement.</summary>
    [Test]
    public void AnOldOne_AndOneFromBeforeAMovement_AreNeverTheNewest()
    {
        var photos = Keep(most: 10);
        Add(photos, 1);
        var beforeItMoved = photos.TakeNewest(Fresh, movedAt: Began.AddSeconds(1));
        var newest = photos.TakeNewest(Fresh, movedAt: Began);
        _clock.Advance(Fresh + TimeSpan.FromSeconds(1));
        var tooOld = photos.TakeNewest(Fresh, movedAt: null);

        Assert.Multiple(() =>
        {
            Assert.That(beforeItMoved, Is.Null);
            Assert.That(newest, Is.Not.Null);
            Assert.That(tooOld, Is.Null);
        });
    }

    /// <summary>
    /// With too many, the oldest unread goes first and then the oldest that was read, but never one the person was told
    /// of, the last with somebody in it or the newest.
    /// </summary>
    [Test]
    public void WithTooMany_TheOldestSkippedGoesFirst_AndNeverOneThatWasTold()
    {
        var photos = Keep(most: 2);
        var first = Add(photos, 1)[0];
        photos.NoteReading(first);
        _told.Add(first);
        var second = Add(photos, 1)[0];
        photos.NoteReading(second);
        photos.NoteRead(second, marks: null, hasSomebody: true);
        var third = Add(photos, 1)[0];
        photos.NoteReading(third);
        Add(photos, 3);

        Assert.Multiple(() =>
        {
            Assert.That(photos.ListLast(10).Select(photo => photo.Number), Is.EqualTo((int[])[1, 2, 3, 6]));
            Assert.That(photos.LastWithSomebody!.Photo, Is.SameAs(second));
            Assert.That(photos.LetGoUnread, Is.EqualTo(2));
            Assert.That(photos.BeginVisit(), Is.EqualTo(3), "those never read, with the one that was still kept");
            Assert.That(photos.ListLast(10), Is.Empty);
        });
    }

    /// <summary>Large ones are fewer, and the newest is kept however large it is.</summary>
    [Test]
    public void TheirBytesTogetherAreBounded()
    {
        var photos = Keep(most: 10, bytes: 25);
        Add(photos, 4);

        Assert.That(photos.ListLast(10).Select(photo => photo.Number), Is.EqualTo((int[])[3, 4]));
    }

    private VisitPhotos Keep(int most, long bytes = 1000) => new(most, bytes, _told.Contains, _clock);

    /// <summary>So many photos of ten bytes, a second apart.</summary>
    private List<EyePhoto> Add(VisitPhotos photos, int count)
    {
        var added = new List<EyePhoto>();
        for (var at = 0; at < count; at++)
        {
            if (photos.ListLast(1).Count > 0) _clock.Advance(TimeSpan.FromSeconds(1));
            var photo = new EyePhoto(new byte[10], "Taken just now.");
            photos.Add(photo, _clock.GetUtcNow());
            added.Add(photo);
        }

        return added;
    }
}
