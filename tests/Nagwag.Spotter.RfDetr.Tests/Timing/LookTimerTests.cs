using Nagwag.Bench.Checks.Timing;
using Nagwag.Packs.Watch.Testing.Spotting;

namespace Nagwag.Spotter.RfDetr.Tests.Timing;

/// <summary>How whole looks are timed, in a row and at the pace of the Eye's photos.</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class LookTimerTests
{
    private readonly SkippingClock _clock = new();

    /// <summary>In a row the next look begins as the last one ends, until the time is up.</summary>
    [Test]
    public async Task InARow_EachLookFollowsTheLast()
    {
        var times = await TimerOf(_ => 100).TimeInARowAsync(TimeSpan.FromSeconds(1), CancellationToken.None);

        Assert.That((times.Looks.Count, times.Within(0.5), times.HadToWait),
            Is.EqualTo((10, TimeSpan.FromMilliseconds(100), 0)));
    }

    /// <summary>At the pace a quick finder waits for each photo, which isn't counted as part of a look.</summary>
    [Test]
    public async Task AtThePace_AQuickFinderWaitsForThePhoto()
    {
        var began = _clock.GetTimestamp();
        var times = await TimerOf(_ => 100).TimeAtThePaceAsync(TimeSpan.FromSeconds(5), CancellationToken.None);

        Assert.That((times.Looks.Count, times.HadToWait, times.Within(1), _clock.GetElapsedTime(began)),
            Is.EqualTo((10, 0, TimeSpan.FromMilliseconds(100), TimeSpan.FromSeconds(4.6))));
    }

    /// <summary>One slow look makes the photos after it wait, until the finder has caught up.</summary>
    [Test]
    public async Task AtThePace_ASlowLookMakesPhotosWait()
    {
        var times = await TimerOf(number => number == 3 ? 1200 : 200)
            .TimeAtThePaceAsync(TimeSpan.FromSeconds(5), CancellationToken.None);

        // The third is done 0.7 s late, so the next begins that late, the one after 0.4 s and the last 0.1 s.
        Assert.That((times.HadToWait, times.Within(1)), Is.EqualTo((3, TimeSpan.FromMilliseconds(1200))));
    }

    /// <summary>The middle, the time within which 95% were done, and the slowest of twenty looks.</summary>
    [Test]
    public void TheShares_AreOfTheSortedTimes()
    {
        var times = new LookTimes([.. Enumerable.Range(1, 20).Reverse().Select(one => TimeSpan.FromSeconds(one))], 0);

        Assert.That(new[] { 0.5, 0.95, 1 }.Select(share => times.Within(share).TotalSeconds),
            Is.EqualTo(new[] { 10.0, 19.0, 20.0 }));
    }

    /// <summary>A timer over two photos and a finder whose looks take so many milliseconds.</summary>
    private LookTimer TimerOf(Func<long, int> takes) => new(
        new TimedFinder(_clock, number => TimeSpan.FromMilliseconds(takes(number))),
        [SpotterPhotos.Unread, SpotterPhotos.Unread], _clock);
}
