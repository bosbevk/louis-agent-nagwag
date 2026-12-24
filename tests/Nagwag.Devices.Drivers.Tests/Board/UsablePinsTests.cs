using Nagwag.Devices.Drivers.Board;

namespace Nagwag.Devices.Drivers.Tests.Board;

/// <summary>Which of the board's pins a part of ours may be wired to.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class UsablePinsTests
{
    /// <summary>
    /// GPIO2 and 27 are the first and the last. No part gets 0 or 1, which are kept for a HAT's memory chip, nor a
    /// number that isn't on the header.
    /// </summary>
    [TestCase(-1, false)]
    [TestCase(0, false)]
    [TestCase(1, false)]
    [TestCase(2, true)]
    [TestCase(27, true)]
    [TestCase(28, false)]
    [TestCase(40, false)]
    public void TheUsablePins_AreTwoToTwentySeven(int pin, bool isUsable) =>
        Assert.That(UsablePins.Has(pin), Is.EqualTo(isUsable));
}
