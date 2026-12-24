using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Drivers.Presence.Radar.Loop;

namespace Nagwag.Devices.Drivers.Tests.Presence.Radar.Loop;

/// <summary>
/// The waits before the radar's lost link is opened again: the first delay, then each twice the last up to the
/// longest, and back to the first once the link has carried a frame.
/// </summary>
public sealed class ReopenBackoffTests
{
    /// <summary>The first wait is the first delay, and each after it twice the last, until the longest.</summary>
    [Test]
    public void TheWaits_DoubleFromTheFirst_UpToTheLongest()
    {
        var backoff = new ReopenBackoff(Limits(S(1), S(5)));

        Assert.That(Waits(backoff, 5), Is.EqualTo(new[] { S(1), S(2), S(4), S(5), S(5) }));
    }

    /// <summary>After a reset the waits start again from the first.</summary>
    [Test]
    public void AfterAReset_TheWaitsStartFromTheFirst()
    {
        var backoff = new ReopenBackoff(Limits(S(1), S(5)));
        Waits(backoff, 3);

        backoff.Reset();

        Assert.That(Waits(backoff, 2), Is.EqualTo(new[] { S(1), S(2) }));
    }

    /// <summary>The first delay and the longest are the ones given, even when they are one and the same.</summary>
    [Test]
    public void TheDelays_ComeFromTheLimitsGiven()
    {
        var even = new ReopenBackoff(Limits(S(0.5), S(0.5)));
        var growing = new ReopenBackoff(Limits(S(3), S(7)));

        Assert.That((Waits(even, 3), Waits(growing, 3)),
            Is.EqualTo((new[] { S(0.5), S(0.5), S(0.5) }, new[] { S(3), S(6), S(7) })));
    }

    /// <summary>The next waits the backoff gives, that many of them.</summary>
    private static TimeSpan[] Waits(ReopenBackoff backoff, int count) =>
        [.. Enumerable.Range(0, count).Select(_ => backoff.TakeDelay())];

    /// <summary>Limits that hold together, with the first and the longest wait given.</summary>
    private static PresenceLimits Limits(TimeSpan first, TimeSpan longest) =>
        new(TimeSpan.FromMilliseconds(500), S(10), S(30), 3, TimeSpan.FromHours(24), S(2), 5, 3, S(8), S(5), first,
            longest, S(2), S(6), S(2));

    /// <summary>A span of seconds.</summary>
    private static TimeSpan S(double seconds) => TimeSpan.FromSeconds(seconds);
}
