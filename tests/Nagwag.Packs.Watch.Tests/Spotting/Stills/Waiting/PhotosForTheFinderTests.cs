using Microsoft.Extensions.Time.Testing;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Stills.Waiting;
using Nagwag.Packs.Watch.Spotting.Tracks;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging;

namespace Nagwag.Packs.Watch.Tests.Spotting.Stills.Waiting;

/// <summary>Every photo that comes in is looked at, however slow the finder is, and each miss is counted.</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class PhotosForTheFinderTests : ISpotter
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    private readonly FakeTimeProvider _clock = new();
    private readonly List<(long Number, int Bytes)> _looked = [];
    private readonly SemaphoreSlim _mayLook = new(0);
    private readonly PhotosForTheFinder _photos;
    private readonly StillBook _book;

    /// <summary>What the finder says, by the photo's number and how many looks came before.</summary>
    private Func<long, int, SpotterAnswer> _says = Found;

    public PhotosForTheFinderTests()
    {
        _book = new StillBook(this, new LocalTracker(new TrackLimits(), _clock));
        _photos = new PhotosForTheFinder(_book, _clock);
    }

    /// <summary>
    /// Six come while the finder is at the first, and the movement ends. All are looked at, the newest first, and only
    /// then is the count done.
    /// </summary>
    [Test]
    public async Task ASlowFinder_LooksAtAllOfThem_TheNewestFirst()
    {
        await AddWhileBusyAsync(6);
        var count = _photos.EndMovement();
        Assert.That((count.Came, count.Looked, count.NotLooked, count.Done.IsCompleted), Is.EqualTo((6, 0, 6, false)));

        await EndAsync(count);

        Assert.That(_looked.Select(one => one.Number), Is.EqualTo(new long[] { 1, 6, 5, 4, 3, 2 }));
        Assert.That((count.Looked, count.NotLooked, count.LongestRow), Is.EqualTo((6, 0, 5)));
    }

    /// <summary>A finder that is busy, late or not there yet costs no photo.</summary>
    [TestCase(SpotterFailure.Busy, 9)]
    [TestCase(SpotterFailure.Remaking, 9)]
    [TestCase(SpotterFailure.Stuck, 9)]
    [TestCase(SpotterFailure.TooSlow, 2)]
    [TestCase(SpotterFailure.Failed, 2)]
    public async Task AFinderThatCannotLookNow_IsAskedAgain(SpotterFailure why, int times)
    {
        _says = (number, before) => before < times ? new NotSpotted(number, null, why, null) : Found(number, before);
        _photos.Add(Photo(1), isNews: true);
        var count = _photos.EndMovement();

        await EndAsync(count);

        Assert.That((count.Looked, count.NotLooked, _looked.Count), Is.EqualTo((1, 0, times + 1)));
    }

    /// <summary>A photo the finder breaks on each time, or one it was let go for, is counted and never empty.</summary>
    [TestCase(false, 3)]
    [TestCase(true, 1)]
    public async Task ALookThatFails_CountsAsNotLookedAt(bool isLetGo, int tries)
    {
        _says = (_, _) => throw (isLetGo ? new ObjectDisposedException("") : new InvalidOperationException());
        var photo = Photo(1);
        _photos.Add(photo, isNews: true);
        var count = _photos.EndMovement();

        await EndAsync(count);

        Assert.That((count.Looked, count.NotLooked, count.Failures, _looked.Count), Is.EqualTo((0, 1, 1, tries)));
        Assert.That(_book.FindDone(photo)?.HasLooked, Is.False);
    }

    /// <summary>A fault in whoever hears of a look costs that photo at most, and the next ones are looked at.</summary>
    [Test]
    public async Task AFaultBesideTheLook_StopsNoOtherPhoto()
    {
        _book.Looked += () =>
        {
            if (CountLooks() == 1) throw new InvalidOperationException();
        };
        _photos.Add(Photo(1), isNews: true);
        var first = _photos.EndMovement();
        await EndAsync(first);

        _photos.Add(Photo(2), isNews: true);
        var second = _photos.EndMovement();
        await EndAsync(second);

        Assert.That((first.Looked, first.NotLooked, second.Looked), Is.EqualTo((0, 1, 1)));
    }

    /// <summary>
    /// Of a long row only the newest are in memory. The rest are read from their files, and one whose file is gone
    /// counts as not looked at.
    /// </summary>
    [Test]
    public async Task ALongRow_WaitsOnTheDisk()
    {
        var folder = Directory.CreateTempSubdirectory().FullName;
        try
        {
            string FileOf(EyePhoto photo) => Path.Combine(folder, $"{photo.CaptureSequence}.jpg");
            _photos.FindFile = FileOf;
            const int all = PhotosForTheFinder.MostInMemory + 4;
            for (var number = 1; number <= all; number++) await File.WriteAllBytesAsync(FileOf(Photo(number)), [1, 2]);
            File.Delete(FileOf(Photo(2)));
            await AddWhileBusyAsync(all);
            var count = _photos.EndMovement();

            await EndAsync(count);

            Assert.That((count.Came, count.Looked, count.NotLooked), Is.EqualTo((all, all - 1, 1)));
            Assert.That(_looked.Where(one => one.Bytes == 2).Select(one => one.Number), Is.EqualTo(new[] { 4L, 3L }));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>Where no file has them, the oldest goes beyond ten minutes of photos, and is counted.</summary>
    [Test]
    public async Task ALongRowWithNoDisk_LetsTheOldestGo_AndCountsIt()
    {
        await AddWhileBusyAsync(PhotosForTheFinder.MostWithNoFile + 2);
        var count = _photos.EndMovement();

        await EndAsync(count);

        Assert.That(count.NotLooked, Is.EqualTo(1));
        Assert.That(_looked.Any(one => one.Number == 2), Is.False);
    }

    /// <summary>A photo a person asked for is looked at, and says nothing of who is there in the visit.</summary>
    [Test]
    public async Task APhotoAskedFor_IsLookedAt_AndIsNoNews()
    {
        _photos.Add(Photo(1), isNews: false);
        var count = _photos.EndMovement();

        await EndAsync(count);

        Assert.That((count.Looked, _book.ListFound().Count), Is.EqualTo((1, 0)));
    }

    /// <summary>
    /// Two photos of nobody don't say that they went while one between them waits, and neither once it shows them.
    /// </summary>
    [Test]
    public async Task APhotoThatWaits_KeepsThemFromBeingGone()
    {
        _says = (number, _) => new Spotted(number, null, number is 1 or 3 ? [Somebody] : [], false,
            SpotterCare.AllPieces, []);
        _mayLook.Release(3);
        foreach (var number in new[] { 1, 2, 4 }) await _book.LookAsync(Photo(number), CancellationToken.None);
        Assert.That(_book.Somebody.FindEmptied(), Is.Not.Null);

        _photos.Add(Photo(3), isNews: true);
        var whileItWaits = _book.Somebody.FindEmptied();
        await EndAsync(_photos.EndMovement());

        Assert.That((whileItWaits, _book.Somebody.FindEmptied()), Is.EqualTo(((EyePhoto?)null, (EyePhoto?)null)));
    }

    /// <inheritdoc />
    async Task<SpotterAnswer> ISpotter.LookAsync(PhotoToSpot photo, CancellationToken cancellationToken)
    {
        var before = NoteLook(photo);
        await _mayLook.WaitAsync(cancellationToken);
        return _says(photo.Number, before);
    }

    /// <summary>Notes the look, and says how many came before it.</summary>
    private int NoteLook(PhotoToSpot photo)
    {
        lock (_looked)
        {
            _looked.Add((photo.Number, photo.Picture.Jpeg.Length));
            return _looked.Count - 1;
        }
    }

    private static SpottedBox Somebody => JudgeRig.Person;

    private static SpotterAnswer Found(long number, int before) =>
        new Spotted(number, null, [], CallsForALook: false, SpotterCare.AllPieces, []);

    /// <summary>So many come, all but the first while the finder is at that one.</summary>
    private async Task AddWhileBusyAsync(int photos)
    {
        _photos.Add(Photo(1), isNews: true);
        while (CountLooks() == 0) await Task.Delay(1).WaitAsync(Patience);
        for (var number = 2; number <= photos; number++) _photos.Add(Photo(number), isNews: true);
    }

    /// <summary>The finder may go on, and time passes, until the count is done.</summary>
    private async Task EndAsync(FinderCount count)
    {
        _mayLook.Release(10_000);
        var began = TimeProvider.System.GetTimestamp();
        while (!count.Done.IsCompleted && TimeProvider.System.GetElapsedTime(began) < Patience)
        {
            _clock.Advance(TimeSpan.FromSeconds(0.1));
            await Task.Delay(1);
        }

        Assert.That(count.Done.IsCompleted, Is.True, "photos still wait");
    }

    private int CountLooks()
    {
        lock (_looked) return _looked.Count;
    }

    private static EyePhoto Photo(long number) => new(new byte[] { 1 }, "")
    {
        CaptureSequence = number,
        AskedAt = number,
        TakenAt = DateTimeOffset.UnixEpoch.AddSeconds(number)
    };
}
