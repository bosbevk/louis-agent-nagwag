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
        Assert.That(() => LimitsOf(milliseconds, 2000, 7000), Refused("longestExposure"));

    /// <summary>
    /// A quiet no longer than one exposure is refused, since a camera at work on a dark picture would be lost for it.
    /// </summary>
    [TestCase(120)]
    [TestCase(0)]
    public void AQuietNoLongerThanAnExposure_IsRefused(int milliseconds) =>
        Assert.That(() => LimitsOf(120, milliseconds, 7000), Refused("longestQuiet"));

    /// <summary>
    /// An opening's limit no longer than the quiet's is refused, since a camera that starts needs more time for its
    /// first picture than an open one for its next.
    /// </summary>
    [TestCase(2000)]
    [TestCase(0)]
    public void AnOpeningNoLongerThanTheQuiet_IsRefused(int milliseconds) =>
        Assert.That(() => LimitsOf(120, 2000, milliseconds), Refused("longestOpening"));

    /// <summary>Each limit is the one it was given, so none stands in for another.</summary>
    [Test]
    public void TheProvisionalLimits_AreTheAgreedOnes() =>
        Assert.That(FeedLimits.Provisional, Is.EqualTo(LimitsOf(120, 2000, 7000)));

    /// <summary>Limits of these many milliseconds.</summary>
    private static FeedLimits LimitsOf(int exposure, int quiet, int opening) =>
        new(TimeSpan.FromMilliseconds(exposure), TimeSpan.FromMilliseconds(quiet), TimeSpan.FromMilliseconds(opening));

    /// <summary>A refusal that names this limit.</summary>
    private static IResolveConstraint Refused(string limit) =>
        Throws.TypeOf<ArgumentOutOfRangeException>()
            .With.Property(nameof(ArgumentException.ParamName)).EqualTo(limit);
}
