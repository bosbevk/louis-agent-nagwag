using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Pretend;
using Nagwag.Packs.Watch.Spotting.Recovery;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Tracks;
using Nagwag.Packs.Watch.Testing.Spotting;
using Nagwag.Packs.Watch.Tests.Spotting.Recovery;

namespace Nagwag.Packs.Watch.Tests.Spotting.Stills;

/// <summary>Each photo is looked at once, whoever asks, and nobody waits longer than they said.</summary>
public sealed class StillBookTests
{
    private static readonly SpottedBox Person = new(SpottedKind.Person, new ViewArea(0.1, 0.1, 0.2, 0.5), 0.8);

    private readonly FakeTimeProvider _clock = new();
    private readonly Dictionary<long, EyePhoto> _photos = [];

    /// <summary>Two who ask for one photo share one look.</summary>
    [Test]
    public async Task OnePhoto_IsLookedAtOnce()
    {
        var spotter = new PretendSpotter(_clock) { Boxes = [Person] };
        var book = Keep(spotter);

        var first = await LookAsync(book, 1);
        var second = await LookAsync(book, 1);

        Assert.That(second, Is.SameAs(first));
        Assert.That(first.FindTrack(Person), Is.Not.Null, "nobody follows the person");
        Assert.That(spotter.Asked, Is.EqualTo(new[] { 1L }));
    }

    /// <summary>
    /// What was found is kept with its time for as long as the visit goes on, and whoever wants to know hears of it.
    /// </summary>
    [Test]
    public async Task WhatWasFound_IsKeptForTheVisit()
    {
        var book = Keep(new PretendSpotter(_clock) { Boxes = [Person] });
        var heard = 0;
        book.Looked = () => heard++;
        for (var photo = 1; photo <= 185; photo++) await LookAsync(book, photo);
        var (kept, last) = (book.ListFound().Count, book.ListFound()[^1]);
        book.BeginVisit();

        Assert.That((heard, kept, last.Finds.Boxes.Count), Is.EqualTo((185, 180, 1)));
        Assert.That(book.ListFound(), Is.Empty);
    }

    /// <summary>
    /// The last sixty photos with somebody in them are kept to be shown, no empty one is, and none outlives the visit.
    /// </summary>
    [Test]
    public async Task PhotosToShow_AreTheLastWithSomebody()
    {
        var spotter = new PretendSpotter(_clock) { Boxes = [Person] };
        var book = Keep(spotter);
        for (var photo = 1; photo <= 62; photo++)
        {
            if (photo == 62) spotter.Boxes = [];
            await LookAsync(book, photo);
            _clock.Advance(TimeSpan.FromSeconds(0.5));
        }

        Assert.That(new[] { 1, 2, 61, 62 }.Select(IsKept), Is.EqualTo(new[] { false, true, true, false }));
        book.BeginVisit();
        Assert.That(IsKept(61), Is.False);

        bool IsKept(int photo) => book.Shown.Find(Photo(photo).TakenAt!.Value) is not null;
    }

    /// <summary>The look of a caller who was called off is begun anew for the next.</summary>
    [Test]
    public async Task ALookThatWasCalledOff_IsBegunAnew()
    {
        var spotter = new PretendSpotter(_clock) { TakesToLook = TimeSpan.FromSeconds(1) };
        var book = Keep(spotter);
        using var stop = new CancellationTokenSource();
        var first = book.LookAsync(Photo(1), stop.Token);
        await stop.CancelAsync();
        Assert.That(async () => await first, Throws.InstanceOf<OperationCanceledException>());

        spotter.TakesToLook = TimeSpan.Zero;
        var second = await LookAsync(book, 1);

        Assert.That(second.HasLooked, Is.True);
    }

    /// <summary>A spotter that breaks says so in the answer, and throws at nobody.</summary>
    [Test]
    public async Task ABrokenSpotter_IsOneThatDidNotLook()
    {
        var finds = await LookAsync(Keep(new PretendSpotter(_clock) { Failure = new InvalidOperationException() }), 1);

        Assert.That((finds.HasLooked, finds.Boxes.Count), Is.EqualTo((false, 0)));
    }

    /// <summary>One that hangs is waited for as long as was said, and its find is there once it comes.</summary>
    [Test]
    public async Task AHangingLook_IsWaitedForSoLong_AndGoesOn()
    {
        await using var spotter = new HangingSpotter();
        var book = Keep(spotter);
        var waited = book.LookWithinAsync(Photo(1), TimeSpan.FromSeconds(1), _clock, CancellationToken.None);

        _clock.Advance(TimeSpan.FromSeconds(1));
        var inTime = await waited.WaitAsync(SpotterPhotos.Patience);
        spotter.End();
        var late = await LookAsync(book, 1);

        Assert.That((inTime, late.HasLooked), Is.EqualTo(((StillFinds?)null, true)));
        Assert.That(book.FindDone(Photo(1)), Is.SameAs(late));
    }

    /// <summary>A photo of a visit that is over is looked at all the same, and is no news of the next one.</summary>
    [Test]
    public async Task APhotoOfTheVisitBefore_IsNoNews()
    {
        var book = Keep(new PretendSpotter(_clock) { Boxes = [Person] });
        var visit = book.Expect(Photo(1));
        book.BeginVisit();

        var finds = await book.LookForTheRowAsync(Photo(1), visit);

        Assert.That((finds.HasLooked, finds.Tracks), Is.EqualTo((true, (TrackedStill?)null)));
        Assert.That(book.ListFound(), Is.Empty);
        Assert.That(book.Somebody.FindAfter(Photo(1) with { CaptureSequence = 0 }, _ => true), Is.Null);
    }

    /// <summary>
    /// Photos asked for right behind each other are looked at in that order, so each has its own answer and the person
    /// on it is followed. A later one that overtook would leave those before it with nobody followed.
    /// </summary>
    [Test]
    public async Task PhotosAskedForAtOnce_AreLookedAtInThatOrder()
    {
        const int rounds = 50;
        long[] numbers = [1, 2, 3, 4, 5, 6];
        for (var round = 0; round < rounds; round++)
        {
            var spotter = new PretendSpotter(_clock) { Boxes = [Person] };
            var book = Keep(spotter);
            _photos.Clear();
            foreach (var number in numbers)
            {
                _clock.Advance(TimeSpan.FromSeconds(0.5));
                Photo(number);
            }

            // Asked from a pool thread, as the watch does. The pool takes up what such a thread starts last one first.
            var all = await Task.Run(() => Task.WhenAll(numbers.Select(number => LookAsync(book, number)).ToList()));

            Assert.That(spotter.Asked, Is.EqualTo(numbers), $"round {round}");
            Assert.That(all.Select(finds => finds.Answer.Number), Is.EqualTo(numbers), "another photo's answer");
            Assert.That(all.Select(finds => finds.FindTrack(Person)), Is.All.EqualTo(1), "somebody isn't followed");
        }
    }

    /// <summary>
    /// An answer stays with its photo, and with a marked copy of it, however many come after it, since a packet may
    /// wait long to be read. In a new visit the spotter begins anew.
    /// </summary>
    [Test]
    public async Task AnAnswer_StaysWithItsPhoto()
    {
        var spotter = new PretendSpotter(_clock) { Boxes = [Person] };
        var book = Keep(spotter);
        var first = await LookAsync(book, 1);
        for (var number = 2; number <= 40; number++) await LookAsync(book, number);

        book.BeginVisit();

        Assert.That(book.FindDone(Photo(1) with { Said = "a copy" }), Is.SameAs(first));
        Assert.That(spotter.Forgotten, Is.EqualTo(1));
    }

    private StillBook Keep(ISpotter spotter) => new(spotter, new LocalTracker(new TrackLimits(), _clock));

    private Task<StillFinds> LookAsync(StillBook book, long number) =>
        book.LookAsync(Photo(number), CancellationToken.None).WaitAsync(SpotterPhotos.Patience);

    /// <summary>The photo with this number, the same one each time.</summary>
    private EyePhoto Photo(long number)
    {
        if (_photos.TryGetValue(number, out var known)) return known;

        return _photos[number] = new EyePhoto(new byte[] { 1 }, "")
        {
            CaptureSequence = number,
            AskedAt = _clock.GetTimestamp(),
            TakenAt = _clock.GetUtcNow()
        };
    }
}
