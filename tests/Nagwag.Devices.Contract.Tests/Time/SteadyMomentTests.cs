using Nagwag.Devices.Contract.Time;

namespace Nagwag.Devices.Contract.Tests.Time;

/// <summary>A moment on the steady count: how far off it is, which of two is earlier, and one nobody made.</summary>
public sealed class SteadyMomentTests
{
    /// <summary>It comes nearer as the clock goes on, and is under nothing once it is over.</summary>
    [Test]
    public void AsTheClockGoesOn_ThereIsLessTimeLeft()
    {
        var clock = new CountingClock(frequency: 1000) { Count = 500 };
        var moment = SteadyMoment.After(TimeSpan.FromSeconds(10), clock);

        var atOnce = moment.FindTimeLeft(clock);
        clock.Count += 9_999;
        var almost = moment.FindTimeLeft(clock);
        clock.Count += 2;

        Assert.That(atOnce, Is.EqualTo(TimeSpan.FromSeconds(10)));
        Assert.That(almost, Is.EqualTo(TimeSpan.FromMilliseconds(1)));
        Assert.That(moment.FindTimeLeft(clock), Is.EqualTo(TimeSpan.FromMilliseconds(-1)));
    }

    /// <summary>One counted from an earlier moment has only what is left of its time.</summary>
    [Test]
    public void CountedFromEarlier_ItHasOnlyTheRestOfItsTime()
    {
        var clock = new CountingClock(frequency: 1000) { Count = 7_000 };

        var moment = SteadyMoment.After(TimeSpan.FromSeconds(10), timestamp: 1_000, clock);

        Assert.That(moment.FindTimeLeft(clock), Is.EqualTo(TimeSpan.FromSeconds(4)));
    }

    /// <summary>A clock that counts too coarsely for the time asked makes it come sooner, never later.</summary>
    [Test]
    public void OnACoarseClock_ItNeverComesLater()
    {
        var clock = new CountingClock(frequency: 3) { Count = 0 };

        var moment = SteadyMoment.After(TimeSpan.FromSeconds(0.9), clock);

        Assert.That(moment.FindTimeLeft(clock), Is.LessThanOrEqualTo(TimeSpan.FromSeconds(0.9)));
    }

    /// <summary>Of two moments the earlier and the later one are found, whichever is asked first.</summary>
    [Test]
    public void OfTwo_TheEarlierAndTheLaterAreFound()
    {
        var clock = new CountingClock(frequency: 1000) { Count = 1 };
        var soon = SteadyMoment.After(TimeSpan.FromSeconds(1), clock);
        var late = SteadyMoment.After(TimeSpan.FromSeconds(2), clock);

        Assert.That(SteadyMoment.FindEarlier(soon, late), Is.EqualTo(soon));
        Assert.That(SteadyMoment.FindEarlier(late, soon), Is.EqualTo(soon));
        Assert.That(SteadyMoment.FindLater(soon, late), Is.EqualTo(late));
        Assert.That(SteadyMoment.FindLater(late, soon), Is.EqualTo(late));
    }

    /// <summary>One that nobody made is over, so whatever forgets to say until when gets no time at all.</summary>
    [Test]
    public void OneThatNobodyMade_IsOver()
    {
        var clock = new CountingClock(frequency: 1000) { Count = 1 };

        Assert.That(default(SteadyMoment).FindTimeLeft(clock), Is.LessThan(TimeSpan.Zero));
    }

    /// <summary>A clock whose steady count a test sets, at a pace of its own.</summary>
    private sealed class CountingClock(long frequency) : TimeProvider
    {
        /// <summary>The steady count now.</summary>
        public long Count { get; set; }

        /// <inheritdoc />
        public override long TimestampFrequency => frequency;

        /// <inheritdoc />
        public override long GetTimestamp() => Count;
    }
}
