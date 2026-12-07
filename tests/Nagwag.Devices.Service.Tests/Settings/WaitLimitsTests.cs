using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Service.Settings;

namespace Nagwag.Devices.Service.Tests.Settings;

/// <summary>
/// The waits allowed are exactly the ones the platform's delay and timer take on the device's clock, both ends
/// included, so a setting that passes can always be waited on.
/// </summary>
public class WaitLimitsTests
{
    /// <summary>The smallest step a duration can take.</summary>
    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);

    private readonly FakeTimeProvider _clock = new();

    /// <summary>Both ends are allowed.</summary>
    [Test]
    public void BothEnds_AreAllowed() =>
        Assert.Multiple(() =>
        {
            Assert.That(WaitLimits.Allows(WaitLimits.Shortest), Is.True);
            Assert.That(WaitLimits.Allows(WaitLimits.Longest), Is.True);
        });

    /// <summary>Anything shorter than the shortest or longer than the longest is not.</summary>
    [TestCaseSource(nameof(Outside))]
    public void AWaitOutside_IsNotAllowed(TimeSpan duration) =>
        Assert.That(WaitLimits.Allows(duration), Is.False);

    /// <summary>
    /// The platform's delay takes the longest wait, and refuses one a millisecond longer. The test's clock never moves,
    /// so the delay taken simply waits.
    /// </summary>
    [Test]
    public void TheDelay_TakesTheLongest_AndNoMore()
    {
        var longest = Task.Delay(WaitLimits.Longest, _clock, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(longest.IsFaulted, Is.False);
            Assert.That(
                () => Task.Delay(WaitLimits.Longest + TimeSpan.FromMilliseconds(1), _clock, CancellationToken.None),
                Throws.InstanceOf<ArgumentOutOfRangeException>());
        });
    }

    /// <summary>The platform's timer takes both ends, and refuses a tick shorter or a millisecond longer.</summary>
    [Test]
    public void TheTimer_TakesBothEnds_AndNothingOutside()
    {
        Assert.Multiple(() =>
        {
            Assert.That(() => new PeriodicTimer(WaitLimits.Shortest, _clock).Dispose(), Throws.Nothing);
            Assert.That(() => new PeriodicTimer(WaitLimits.Longest, _clock).Dispose(), Throws.Nothing);
            Assert.That(() => new PeriodicTimer(WaitLimits.Shortest - Tick, _clock),
                Throws.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(() => new PeriodicTimer(WaitLimits.Longest + TimeSpan.FromMilliseconds(1), _clock),
                Throws.InstanceOf<ArgumentOutOfRangeException>());
        });
    }

    /// <summary>Waits just outside, at nothing, below nothing, and the infinite wait.</summary>
    private static IEnumerable<TimeSpan> Outside() =>
    [
        WaitLimits.Shortest - Tick,
        WaitLimits.Longest + Tick,
        TimeSpan.Zero,
        TimeSpan.FromSeconds(-1),
        Timeout.InfiniteTimeSpan
    ];
}
