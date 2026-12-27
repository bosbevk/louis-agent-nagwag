using Nagwag.Devices.Contract.Camera.HeldBack;

namespace Nagwag.Devices.Contract.Tests.Camera.HeldBack;

/// <summary>What a camera that is held back tells whoever asked: why, and how long is left if it knows.</summary>
public sealed class CameraHeldBackExceptionTests
{
    /// <summary>
    /// A photo asked for too soon carries the time left, and its whole seconds are rounded up, so nobody who waits that
    /// long comes too early, and nobody is ever told none.
    /// </summary>
    [TestCase(1, 1)]
    [TestCase(8_000_000, 1)]
    [TestCase(10_000_000, 1)]
    [TestCase(10_000_001, 2)]
    [TestCase(100_000_000, 10)]
    public void TooSoon_CarriesTheTimeLeft_InSecondsRoundedUp(long ticks, int seconds)
    {
        var refusal = CameraHeldBackException.CreateTooSoon(TimeSpan.FromTicks(ticks));

        Assert.That((refusal.Why, refusal.Left, refusal.SecondsLeft),
            Is.EqualTo((HeldBackWhy.TooSoon, (TimeSpan?)TimeSpan.FromTicks(ticks), (int?)seconds)));
    }

    /// <summary>A camera that may not be open can't say for how long.</summary>
    [Test]
    public void KeptClosed_CarriesNoTime()
    {
        var refusal = CameraHeldBackException.CreateKeptClosed();

        Assert.That((refusal.Why, refusal.Left, refusal.SecondsLeft),
            Is.EqualTo((HeldBackWhy.KeptClosed, (TimeSpan?)null, (int?)null)));
    }

    /// <summary>With no time left there is nothing to refuse, so such a refusal can't be made.</summary>
    [TestCase(0)]
    [TestCase(-1)]
    public void TooSoon_WithNoTimeLeft_CantBeMade(long ticks) =>
        Assert.That(() => CameraHeldBackException.CreateTooSoon(TimeSpan.FromTicks(ticks)),
            Throws.InstanceOf<ArgumentOutOfRangeException>());
}
