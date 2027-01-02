using System.Collections.Concurrent;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Packs.Watch.Movements.Waking.Following.Packets.Streamed;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Sharing;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Stills.Waiting;
using Nagwag.Packs.Watch.Spotting.Tracks;
using Nagwag.Packs.Watch.Tests.Speaking.Voices;

namespace Nagwag.Packs.Watch.Tests.Spotting.Stills.Waiting;

/// <summary>
/// Each photo of the row has one line: how long it waited, how long its look took, and what was stopped.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class RowLookTests : ISpotter
{
    private static readonly TimeSpan Step = TimeSpan.FromSeconds(0.05);

    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero));
    private readonly ConcurrentQueue<RowLook> _ended = [];
    private readonly SharedSpotter _shared;
    private readonly PhotosForTheFinder _photos;
    private int _looks;

    /// <summary>How many seconds a look takes, by how many began before.</summary>
    private Func<int, double> _takes = _ => 0.4;

    public RowLookTests()
    {
        _shared = new SharedSpotter(new BoundedSpotter(this, TimeSpan.FromSeconds(1.5), _clock));
        var book = new StillBook(_shared, new LocalTracker(new TrackLimits(), _clock), _clock);
        _photos = new PhotosForTheFinder(book, _clock) { Ended = _ended.Enqueue };
    }

    /// <summary>The second photo waits for the first one's look, and its own takes no longer for that.</summary>
    [Test]
    public async Task APhotoBehindAnother_Waited_AndTookItsOwnTime()
    {
        _photos.Add(Photo(1), isNews: true);
        await UntilLookingAsync(1);
        _photos.Add(Photo(2), isNews: true);

        await EndAsync();

        Assert.That(_ended.Select(one => one.Photo.CaptureSequence), Is.EqualTo(new[] { 1, 2 }));
        Assert.That(_ended.Select(one => one.Waited.TotalSeconds), Is.EqualTo(new[] { 0, 0.4 }).Within(0.11));
        Assert.That(_ended.Select(one => one.Took.TotalSeconds), Is.All.EqualTo(0.4).Within(0.11));
        Assert.That(_ended.Select(one => (one.Stopped, one.WasLookedAt)), Is.All.EqualTo((0, true)));
    }

    /// <summary>A question's look goes before, and the row's photo has that as its wait and not as its look.</summary>
    [Test]
    public async Task WaitingBehindAQuestion_IsNoPartOfTheLook()
    {
        _takes = before => before == 0 ? 1.2 : 0.4;
        var question = _shared.LookAsync(new PhotoToSpot(9, Photo(9).ToPictureToRead(), null), CancellationToken.None);
        await UntilLookingAsync(1);
        _photos.Add(Photo(1), isNews: true);

        await EndAsync();

        Assert.That(await question, Is.InstanceOf<Spotted>());
        Assert.That(_ended.Single().Waited.TotalSeconds, Is.EqualTo(1.2).Within(0.16));
        Assert.That(_ended.Single().Took.TotalSeconds, Is.EqualTo(0.4).Within(0.11));
    }

    /// <summary>A look that gave way to a question is done again. The line counts it, and times the last one.</summary>
    [Test]
    public async Task AStoppedLook_IsCounted_AndTheLastOneIsTimed()
    {
        _takes = before => before == 0 ? 1000 : 0.4;
        _photos.Add(Photo(1), isNews: true);
        await UntilLookingAsync(1);
        for (var step = 0; step < 32; step++) await PassAsync();
        _ = _shared.LookAsync(new PhotoToSpot(9, Photo(9).ToPictureToRead(), null), CancellationToken.None);

        await EndAsync();

        var look = _ended.Single();
        Assert.That((look.Stopped, look.WasLookedAt), Is.EqualTo((1, true)));
        Assert.That(look.Waited, Is.GreaterThan(TimeSpan.FromSeconds(1.6)));
        Assert.That(look.Took.TotalSeconds, Is.EqualTo(0.4).Within(0.11));
    }

    /// <summary>The line in the log has the photo's time and the four numbers, and says when it was in vain.</summary>
    [TestCase(1, true, "looked at")]
    [TestCase(0, false, "not looked at")]
    public void TheLine_SaysItAll(int stopped, bool wasLookedAt, string outcome)
    {
        var log = new KeptLog<BurstLog>();

        new BurstLog(log).WriteLook(new RowLook(Photo(1), TimeSpan.FromSeconds(12.346), TimeSpan.FromSeconds(0.58),
            stopped, wasLookedAt, PartOfView: 2));

        var line = log.Lines.Single().Text;
        Assert.That(line, Does.StartWith("The person finder and the photo of ").And.Contain("12:00:00"));
        Assert.That(line, Does.EndWith(
            $": waited 12.35 s, took 0.58 s, {outcome}. Stopped and done again: {stopped}. " +
            "Animals that are part of the view: 2."));
    }

    /// <inheritdoc />
    async Task<SpotterAnswer> ISpotter.LookAsync(PhotoToSpot photo, CancellationToken cancellationToken)
    {
        var before = Interlocked.Increment(ref _looks) - 1;
        await Task.Delay(TimeSpan.FromSeconds(_takes(before)), _clock, cancellationToken);
        return new Spotted(photo.Number, photo.TakenAt, [], CallsForALook: false, photo.Care, []);
    }

    private async Task UntilLookingAsync(int looks)
    {
        while (Volatile.Read(ref _looks) < looks) await Task.Delay(1);
    }

    private async Task EndAsync()
    {
        var count = _photos.EndMovement();
        for (var step = 0; step < 400 && !count.Done.IsCompleted; step++) await PassAsync();
        Assert.That(count.Done.IsCompleted, Is.True, "twenty seconds are over");
    }

    private async Task PassAsync()
    {
        _clock.Advance(Step);
        await Task.Delay(3);
    }

    private EyePhoto Photo(long number) => new(new byte[] { 1 }, "")
    {
        CaptureSequence = number,
        AskedAt = number,
        TakenAt = _clock.GetUtcNow()
    };
}
