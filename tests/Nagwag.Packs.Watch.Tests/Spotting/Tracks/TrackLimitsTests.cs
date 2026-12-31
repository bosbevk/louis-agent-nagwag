using System.Globalization;
using Nagwag.Packs.Watch.Spotting.Tracks;

namespace Nagwag.Packs.Watch.Tests.Spotting.Tracks;

/// <summary>The tracker's numbers: the first guesses, and how far each may go.</summary>
public class TrackLimitsTests
{
    /// <summary>One number just outside its range, and the name the refusal gives.</summary>
    private static IEnumerable<TestCaseData> OutsideItsRange() =>
    [
        Refused("reachAtOnce", 0.26, value => new TrackLimits(reachAtOnce: value)),
        Refused("reachAtOnce", -0.01, value => new TrackLimits(reachAtOnce: value)),
        Refused("reachAtOnce", double.NaN, value => new TrackLimits(reachAtOnce: value)),
        Refused("reachPerSecond", 1.1, value => new TrackLimits(reachPerSecond: value)),
        Refused("longestReach", 2.6, value => new TrackLimits(longestReach: value)),
        Refused("longestReach", 0.2, value => new TrackLimits(longestReach: value)),
        Refused("heightChange", 1.31, value => new TrackLimits(heightChange: value)),
        Refused("heightChange", 0.9, value => new TrackLimits(heightChange: value)),
        Refused("endsAfter", 2.4, value => new TrackLimits(endsAfter: TimeSpan.FromSeconds(value))),
        Refused("endsAfter", 4.1, value => new TrackLimits(endsAfter: TimeSpan.FromSeconds(value))),
        Refused("mostTracks", 17, value => new TrackLimits(mostTracks: (int)value)),
        Refused("mostTracks", 0, value => new TrackLimits(mostTracks: (int)value)),
        Refused("clearlyMoreShared", 0.19, value => new TrackLimits(clearlyMoreShared: value)),
        Refused("clearlyNearer", 0.24, value => new TrackLimits(clearlyNearer: value)),
        Refused("viewShape", 0.9, value => new TrackLimits(viewShape: value)),
        Refused("viewShape", 3.1, value => new TrackLimits(viewShape: value)),
        Refused("longestUnseen", 3.9, value => new TrackLimits(longestUnseen: TimeSpan.FromSeconds(value))),
        Refused("longestUnseen", 10.1, value => new TrackLimits(longestUnseen: TimeSpan.FromSeconds(value))),
        Refused("widthChange", 1.51, value => new TrackLimits(widthChange: value)),
        Refused("widthChange", 0.9, value => new TrackLimits(widthChange: value)),
        Refused("closeWidth", 0.021, value => new TrackLimits(closeWidth: value)),
        Refused("closeWidth", -0.001, value => new TrackLimits(closeWidth: value))
    ];

    /// <summary>With none given, each number is its first guess.</summary>
    [Test]
    public void EachNumber_HasItsFirstGuess()
    {
        var limits = new TrackLimits();

        Assert.That(
            (limits.ReachAtOnce, limits.ReachPerSecond, limits.LongestReach, limits.HeightChange),
            Is.EqualTo((0.25, 1.0, 2.5, 1.3)));
        Assert.That(
            (limits.EndsAfter, limits.MostTracks, limits.ClearlyMoreShared, limits.ClearlyNearer, limits.ViewShape),
            Is.EqualTo((TimeSpan.FromSeconds(4), 16, 0.2, 0.25, 16.0 / 9)));
        Assert.That(limits.LongestUnseen, Is.EqualTo(TimeSpan.FromSeconds(10)));
        Assert.That((limits.WidthChange, limits.CloseWidth), Is.EqualTo((1.5, 0.02)));
    }

    /// <summary>A number outside its range is refused by its name.</summary>
    [TestCaseSource(nameof(OutsideItsRange))]
    public void ANumberOutsideItsRange_IsRefused(string name, double value, Func<double, TrackLimits> make) =>
        Assert.That(
            () => make(value),
            Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo(name));

    /// <summary>Both ends of every range are allowed.</summary>
    [Test]
    public void TheEndsOfEachRange_AreAllowed()
    {
        Assert.That(
            () => new TrackLimits(
                0, 0, 0.25, 1, TimeSpan.FromSeconds(2.5), 1, 1, 2.5, 1, TimeSpan.FromSeconds(4), 1, 0),
            Throws.Nothing);
        Assert.That(
            () => new TrackLimits(
                0.25, 1, 2.5, 1.3, TimeSpan.FromSeconds(4), 16, 0.2, 0.25, 3, TimeSpan.FromSeconds(10), 1.5, 0.02),
            Throws.Nothing);
    }

    /// <summary>One case of a refused number, shown in the test list by its name and value.</summary>
    private static TestCaseData Refused(string name, double value, Func<double, TrackLimits> make) =>
        new TestCaseData(name, value, make)
            .SetArgDisplayNames(name, value.ToString(CultureInfo.InvariantCulture));
}
