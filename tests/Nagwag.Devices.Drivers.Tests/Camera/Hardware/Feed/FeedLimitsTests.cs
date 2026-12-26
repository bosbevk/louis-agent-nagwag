using Nagwag.Devices.Drivers.Camera.Hardware.Feed;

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
        Assert.That(() => new FeedLimits(TimeSpan.FromMilliseconds(milliseconds)),
            Throws.TypeOf<ArgumentOutOfRangeException>()
                .With.Property(nameof(ArgumentException.ParamName)).EqualTo("longestExposure"));
}
