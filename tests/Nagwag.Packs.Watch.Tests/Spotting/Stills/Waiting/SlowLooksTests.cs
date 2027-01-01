using System.Collections.Concurrent;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Sharing;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Stills.Waiting;
using Nagwag.Packs.Watch.Spotting.Tracks;

namespace Nagwag.Packs.Watch.Tests.Spotting.Stills.Waiting;

/// <summary>
/// A busy computer makes a photo later and never missed, and a look nobody waits for holds up no other for long. The
/// finder is bounded and shared as in the chat.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class SlowLooksTests : ISpotter
{
    private const int Photos = 12;
    private static readonly TimeSpan Step = TimeSpan.FromSeconds(0.05);

    private readonly FakeTimeProvider _clock = new();
    private readonly SharedSpotter _shared;
    private readonly StillBook _book;
    private readonly PhotosForTheFinder _photos;

    /// <summary>The photos it looked at to the end, each with when that was.</summary>
    private readonly ConcurrentQueue<(long Number, TimeSpan At)> _seen = [];

    private readonly DateTimeOffset _began;
    private int _looks;

    /// <summary>How many seconds a look takes, by the photo's number and how many looks began before.</summary>
    private Func<long, int, double> _takes = (_, _) => 0.35;

    public SlowLooksTests()
    {
        _began = _clock.GetUtcNow();
        _shared = new SharedSpotter(new BoundedSpotter(this, TimeSpan.FromSeconds(1.5), _clock));
        _book = new StillBook(_shared, new LocalTracker(new TrackLimits(), _clock));
        _photos = new PhotosForTheFinder(_book, _clock);
    }

    /// <summary>
    /// Photos come every half second. Whether one look takes 1.2 seconds, the first ten 1.7 or every single one, which
    /// is more than a look may take that somebody waits for, all twelve are looked at.
    /// </summary>
    [TestCase(1.2, 4, 5)]
    [TestCase(1.7, 0, 10)]
    [TestCase(1.7, 0, int.MaxValue)]
    public async Task SlowLooks_LoseNoPhoto(double seconds, int from, int until)
    {
        _takes = (_, before) => before >= from && before < until ? seconds : 0.35;

        var count = await TakeAllAsync();

        Assert.That((count.Came, count.Looked, count.NotLooked), Is.EqualTo((Photos, Photos, 0)));
        Assert.That(count.LongestRow, Is.GreaterThan(1), "nothing had to wait, so this shows nothing");
        Assert.That(_seen.Select(one => one.Number).Distinct().Count(), Is.EqualTo(Photos));
    }

    /// <summary>
    /// The first look at the second photo hangs until it is stopped. The others have their turn once its time is up,
    /// and it comes after them.
    /// </summary>
    [Test]
    public async Task ALookThatHangs_LetsTheOthersGoOn_AndComesAfterThem()
    {
        _takes = (number, before) => number == 2 && before == 1 ? 1000 : 0.35;

        var count = await TakeAllAsync();

        Assert.That((count.Looked, count.NotLooked), Is.EqualTo((Photos, 0)));
        Assert.That(_seen.ElementAt(1).At, Is.LessThan(TimeSpan.FromSeconds(8)), "no later than its limit of six");
        Assert.That(_seen.Last().Number, Is.EqualTo(2));
    }

    /// <summary>
    /// While a look of the row hangs, the watch or a person's question wants one of its own. It waits no longer than
    /// for any other look.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task ALookSomebodyWaitsFor_IsNotHeldUpByTheRow(bool isAQuestion)
    {
        _takes = (number, _) => number == 1 ? 1000 : 0.35;
        _photos.Add(Photo(1), isNews: true);
        while (Volatile.Read(ref _looks) == 0) await Task.Delay(1);

        var mine = Photo(2);
        var look = isAQuestion
            ? _shared.LookAsync(new PhotoToSpot(2, mine.ToPictureToRead(), null), CancellationToken.None)
            : AnswerAsync(mine);
        for (var step = 0; step < 40 && !look.IsCompleted; step++) await PassAsync();

        Assert.That(look.IsCompleted, Is.True, "two seconds are over");
        Assert.That(await look, Is.InstanceOf<Spotted>());
    }

    /// <inheritdoc />
    async Task<SpotterAnswer> ISpotter.LookAsync(PhotoToSpot photo, CancellationToken cancellationToken)
    {
        var before = Interlocked.Increment(ref _looks) - 1;
        await Task.Delay(TimeSpan.FromSeconds(_takes(photo.Number, before)), _clock, cancellationToken);
        _seen.Enqueue((photo.Number, _clock.GetUtcNow() - _began));
        return new Spotted(photo.Number, photo.TakenAt, [], CallsForALook: false, photo.Care, []);
    }

    private async Task<SpotterAnswer> AnswerAsync(EyePhoto photo) =>
        (await _book.LookAsync(photo, CancellationToken.None)).Answer;

    /// <summary>Takes all of them, and lets time pass until none waits or two and a half minutes are over.</summary>
    private async Task<FinderCount> TakeAllAsync()
    {
        for (var number = 1; number <= Photos; number++)
        {
            _photos.Add(Photo(number), isNews: true);
            for (var step = 0; step < 10; step++) await PassAsync();
        }

        var count = _photos.EndMovement();
        for (var step = 0; step < 3000 && !count.Done.IsCompleted; step++) await PassAsync();
        return count;
    }

    private async Task PassAsync()
    {
        _clock.Advance(Step);
        await Task.Delay(2);
    }

    private EyePhoto Photo(long number) => new(new byte[] { 1 }, "")
    {
        CaptureSequence = number,
        AskedAt = number,
        TakenAt = _clock.GetUtcNow()
    };
}
