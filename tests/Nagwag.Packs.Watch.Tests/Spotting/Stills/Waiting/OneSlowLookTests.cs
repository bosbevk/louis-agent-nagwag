using System.Collections.Concurrent;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Stills.Waiting;
using Nagwag.Packs.Watch.Spotting.Tracks;

namespace Nagwag.Packs.Watch.Tests.Spotting.Stills.Waiting;

/// <summary>
/// A look that takes far longer than a photo takes to come costs no photo. The finder is bounded as in the chat.
/// </summary>
public sealed class OneSlowLookTests
{
    private const int Photos = 12;
    private static readonly TimeSpan Step = TimeSpan.FromSeconds(0.05);

    /// <summary>
    /// Photos come every half second, and the fifth keeps the finder for 1.2 seconds. The next ones wait for it, and
    /// all twelve are looked at.
    /// </summary>
    [Test]
    public async Task OfTwelvePhotos_WithASlowOneInTheMiddle_AllAreLookedAt()
    {
        var clock = new FakeTimeProvider();
        var finder = new SlowAtTheFifth(clock);
        await using var bounded = new BoundedSpotter(finder, TimeSpan.FromSeconds(1.5), clock);
        var photos = new PhotosForTheFinder(
            new StillBook(bounded, new LocalTracker(new TrackLimits(), clock)), clock);

        for (var number = 1; number <= Photos; number++)
        {
            photos.Add(new EyePhoto(new byte[] { 1 }, "")
            {
                CaptureSequence = number,
                AskedAt = number,
                TakenAt = clock.GetUtcNow()
            }, isNews: true);
            for (var step = 0; step < 10; step++) await PassAsync(clock);
        }

        var count = photos.EndMovement();
        for (var step = 0; step < 2000 && !count.Done.IsCompleted; step++) await PassAsync(clock);

        Assert.That((count.Came, count.Looked, count.NotLooked), Is.EqualTo((Photos, Photos, 0)));
        Assert.That(count.LongestRow, Is.GreaterThan(1), "nothing had to wait, so this shows nothing");
        Assert.That(finder.Seen.Distinct().Count(), Is.EqualTo(Photos));
    }

    private static async Task PassAsync(FakeTimeProvider clock)
    {
        clock.Advance(Step);
        await Task.Delay(2);
    }

    /// <summary>A finder as quick as the real one, but for the fifth photo.</summary>
    private sealed class SlowAtTheFifth(TimeProvider clock) : ISpotter
    {
        /// <summary>The photos it looked at to the end.</summary>
        public ConcurrentQueue<long> Seen { get; } = [];

        /// <inheritdoc />
        public async Task<SpotterAnswer> LookAsync(PhotoToSpot photo, CancellationToken cancellationToken)
        {
            await Task.Delay(TimeSpan.FromSeconds(photo.Number == 5 ? 1.2 : 0.35), clock, cancellationToken);
            Seen.Enqueue(photo.Number);
            return new Spotted(photo.Number, photo.TakenAt, [], CallsForALook: false, photo.Care, []);
        }
    }
}
