using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using NUnit.Framework.Constraints;

namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware.Feed;

/// <summary>The limits of the camera kept open hold together, or are refused by the one that doesn't.</summary>
public sealed class FeedLimitsTests
{
    /// <summary>
    /// An exposure of no time at all is refused, since every picture would then count as taken after a call.
    /// </summary>
    [TestCase(0)]
    [TestCase(-1)]
    public void AnExposureOfNoTime_IsRefused(int milliseconds) =>
        Assert.That(() => LimitsOf(exposure: milliseconds), Refused("longestExposure"));

    /// <summary>
    /// A quiet no longer than one exposure is refused, since a camera at work on a dark picture would be lost for it.
    /// </summary>
    [TestCase(120)]
    [TestCase(0)]
    public void AQuietNoLongerThanAnExposure_IsRefused(int milliseconds) =>
        Assert.That(() => LimitsOf(quiet: milliseconds), Refused("longestQuiet"));

    /// <summary>
    /// An opening's limit no longer than the quiet's is refused, since a camera that starts needs more time for its
    /// first picture than an open one for its next.
    /// </summary>
    [TestCase(2000)]
    [TestCase(0)]
    public void AnOpeningNoLongerThanTheQuiet_IsRefused(int milliseconds) =>
        Assert.That(() => LimitsOf(opening: milliseconds), Refused("longestOpening"));

    /// <summary>
    /// A wait no longer than the quiet is refused, since a silent camera would then be ended for its caller's wait and
    /// not for its silence.
    /// </summary>
    [TestCase(2000)]
    [TestCase(0)]
    public void AWaitNoLongerThanTheQuiet_IsRefused(int milliseconds) =>
        Assert.That(() => LimitsOf(wait: milliseconds), Refused("longestWait"));

    /// <summary>Each limit is the one it was given, so none stands in for another.</summary>
    [Test]
    public void TheProvisionalLimits_AreTheAgreedOnes()
    {
        var limits = FeedLimits.Provisional;

        Assert.That(limits, Is.EqualTo(LimitsOf()));
        Assert.That(new[] { limits.LongestExposure, limits.LongestQuiet, limits.LongestOpening, limits.LongestWait },
            Is.EqualTo(new[] { 120, 2000, 7000, 4000 }.Select(limit => TimeSpan.FromMilliseconds(limit))));
    }

    /// <summary>Limits of these many milliseconds, the agreed ones unless said.</summary>
    private static FeedLimits LimitsOf(int exposure = 120, int quiet = 2000, int opening = 7000, int wait = 4000) =>
        new(TimeSpan.FromMilliseconds(exposure), TimeSpan.FromMilliseconds(quiet),
            TimeSpan.FromMilliseconds(opening), TimeSpan.FromMilliseconds(wait));

    /// <summary>A refusal that names this limit.</summary>
    private static IResolveConstraint Refused(string limit) =>
        Throws.TypeOf<ArgumentOutOfRangeException>()
            .With.Property(nameof(ArgumentException.ParamName)).EqualTo(limit);
}
