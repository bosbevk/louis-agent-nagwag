using System.Device.Gpio;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Board;
using Nagwag.Devices.Drivers.Gpio;
using Nagwag.Devices.Drivers.Motors.Notes;
using Nagwag.Devices.Drivers.Tests.Motors;

namespace Nagwag.Devices.Drivers.Tests.Gpio;

/// <summary>
/// A heartbeat whose pin SPI holds, or may hold, is refused before its pin is touched, and the head's driver then never
/// starts a motor.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class RefusedHeartbeatTests
{
    private const int HeartbeatPin = 8, AnotherPin = 7;

    /// <summary>SPI that holds the heartbeat's own pin, whichever that is, or that can't be read.</summary>
    private static IEnumerable<TestCaseData> PinsThatArentOurs() =>
    [
        Case("SPI holds the pin", HeartbeatPin, SpiSamples.Holding(HeartbeatPin)),
        Case("SPI holds the pin of a heartbeat that sits elsewhere", AnotherPin, SpiSamples.Holding(AnotherPin)),
        Case("nobody can say which pins SPI holds", HeartbeatPin, SpiSamples.Unread)
    ];

    /// <summary>SPI that leaves the heartbeat's pin alone.</summary>
    private static IEnumerable<TestCaseData> PinsThatAreOurs() =>
    [
        Case("SPI is off", HeartbeatPin, SpiSamples.Off),
        Case("SPI holds another pin alone", HeartbeatPin, SpiSamples.Holding(AnotherPin))
    ];

    /// <summary>
    /// Every edge asked for is refused, however often, and the pin is neither opened nor written, not even as the pins
    /// are let go, so SPI's own hold on it isn't touched.
    /// </summary>
    [TestCaseSource(nameof(PinsThatArentOurs))]
    public void TheHeartbeat_RefusesEveryEdge_WhileSpiHoldsItsPin(int pin, SpiChipSelects spi)
    {
        var board = new FakeGpioDriver();
        using var pins = PinsOn(board);
        var heartbeat = new GpioHeartbeatLine(pins, pin, spi);

        for (int attempt = 0; attempt < 3; attempt++)
            Assert.That(heartbeat.MakeEdge, Throws.TypeOf<InvalidOperationException>());
        pins.Dispose();

        Assert.That(board.OpenCalls, Is.Empty);
        Assert.That(board.Told, Is.Empty);
    }

    /// <summary>A pin that SPI leaves alone gets its edge.</summary>
    [TestCaseSource(nameof(PinsThatAreOurs))]
    public void TheHeartbeat_MakesItsEdge_OnAPinSpiLeavesFree(int pin, SpiChipSelects spi)
    {
        var board = new FakeGpioDriver();
        using var pins = PinsOn(board);

        new GpioHeartbeatLine(pins, pin, spi).MakeEdge();

        Assert.That(board.Rises, Is.EqualTo(1));
    }

    /// <summary>
    /// A real head whose heartbeat is refused fails its start, and its note says that a line of the switch threw. Both
    /// motors are told to stop once more, and neither gets a pulse, then or for an aim after it.
    /// </summary>
    [Test]
    public async Task ARealHead_WhoseHeartbeatIsRefused_StartsNoPulse()
    {
        await using var rig = new HeadRig();
        using var pins = PinsOn(BoardWiredTo(rig));
        await using var head =
            rig.DriverOn(rig.Clock, new GpioHeartbeatLine(pins, HeartbeatPin, SpiSamples.Holding(HeartbeatPin)));

        // Its first pass asks for the first edge, so the clock never has to move.
        var start = head.QualifyAsync(CancellationToken.None);
        await rig.FirstPassAsync();

        Assert.That(await HeadRig.ReasonOfAsync(start), Is.EqualTo(PartReason.HardwareFault));
        Assert.That(rig.Journal.WaitForStarts(1).Single().Finding, Is.EqualTo(HeadFinding.StartSupplyLineFailed));
        Assert.That(await head.CheckHealthAsync(CancellationToken.None),
            Is.EqualTo(new[] { Faulty(DevicePart.HeadPosition), Faulty(DevicePart.ServoSupply) }));
        Assert.That(rig.Stops, Is.EqualTo((2, 2)), "the start's own stop, and one for the refusal");

        Assert.That(await HeadRig.ReasonOfAsync(head.AimAtAsync(new(30, 10), CancellationToken.None)),
            Is.EqualTo(PartReason.HardwareFault));
        Assert.That(rig.Writes, Is.Empty);
        return;

        static PartHealth Faulty(DevicePart part) =>
            new(part, PartCondition.Unavailable, PartReason.HardwareFault);
    }

    /// <summary>The same head on a pin that is its own comes up, its switch closed by the taps on that pin.</summary>
    [Test]
    public async Task ARealHead_WhoseHeartbeatsPinIsFree_ComesUp()
    {
        await using var rig = new HeadRig();
        var board = BoardWiredTo(rig);
        using var pins = PinsOn(board);
        await using var head = rig.DriverOn(rig.Clock, new GpioHeartbeatLine(pins, HeartbeatPin, SpiSamples.Off));

        Assert.That(await rig.FinishAsync(head.QualifyAsync(CancellationToken.None)), Is.Null);
        Assert.That(board.Rises, Is.EqualTo(rig.Switch.Edges).And.GreaterThan(1));
    }

    /// <summary>A board wired to the pretend switch, so each rise of a pin is an edge for it.</summary>
    private static FakeGpioDriver BoardWiredTo(HeadRig rig) => new() { WhenAPinRises = rig.Switch.MakeEdge };

    /// <summary>The pins on the library's real controller, over this driver.</summary>
    private static GpioLines PinsOn(FakeGpioDriver board) => new(() => new GpioController(board));

    /// <summary>One heartbeat's pin and what SPI holds, named for what it shows.</summary>
    private static TestCaseData Case(string name, int pin, SpiChipSelects spi) =>
        new TestCaseData(pin, spi).SetArgDisplayNames(name);
}
