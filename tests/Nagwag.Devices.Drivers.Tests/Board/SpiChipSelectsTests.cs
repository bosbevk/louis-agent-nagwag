using Nagwag.Devices.Drivers.Board;
using Nagwag.Devices.Emulators.Board;

namespace Nagwag.Devices.Drivers.Tests.Board;

/// <summary>
/// Which pins SPI holds, over a pretend device tree. The bytes are assumed: their layout is the kernel's source for
/// this Pi, and none was read from a real one yet.
/// </summary>
/// <seealso href="https://github.com/raspberrypi/linux/blob/rpi-6.12.y/arch/arm/boot/dts/broadcom/bcm2710-rpi-zero-2-w.dts">the kernel's description of the Pi Zero 2 W, with SPI's two pins</seealso>
/// <seealso href="https://github.com/raspberrypi/linux/blob/rpi-6.12.y/arch/arm/boot/dts/overlays/spi0-1cs-overlay.dts">the overlay that leaves SPI one of them</seealso>
public sealed class SpiChipSelectsTests
{
    private const string Spi = "soc/spi@7e204000";

    /// <summary>One entry of the list for each pin: the pins' owner, the pin, and that it is active when low.</summary>
    private static readonly byte[]
        On8 = [0, 0, 0, 16, 0, 0, 0, 8, 0, 0, 0, 1],
        On7 = [0, 0, 0, 16, 0, 0, 0, 7, 0, 0, 0, 1],
        On5 = [0, 0, 0, 16, 0, 0, 0, 5, 0, 0, 0, 1],
        On6 = [0, 0, 0, 16, 0, 0, 0, 6, 0, 0, 0, 1];

    /// <summary>The kernel's entry for a chip select that names no pin: a single 0, four bytes long.</summary>
    private static readonly byte[] NoPin = [0, 0, 0, 0];

    /// <summary>
    /// SPI as the board has it, and whether each of the two pins is free. The words are the ones the kernel itself
    /// reads: on for "okay", "ok" and no status at all, and off for any other.
    /// </summary>
    private static IEnumerable<TestCaseData> States() =>
    [
        State("off, its two pins still listed", "disabled", [.. On8, .. On7], true, true),
        State("off, with no pins listed", "disabled", null, true, true),
        State("off, by an empty status", "", [.. On8, .. On7], true, true),
        State("off, by a word that only begins as okay", "okayish", [.. On8, .. On7], true, true),
        State("on with both its pins", "okay", [.. On8, .. On7], false, false),
        State("on, by the short word", "ok", [.. On8, .. On7], false, false),
        State("on, by no status", null, [.. On8, .. On7], false, false),
        State("on, moved to 7 alone", "okay", On7, true, false),
        State("on, left on 8 alone, so a second chip would take 7", "okay", On8, false, false),
        State("on, moved to 0 alone and active when high", "okay", [0, 0, 0, 16, 0, 0, 0, 0, 0, 0, 0, 0], true, false),
        State("on, its two pins the other way round", "okay", [.. On7, .. On8], false, false),
        State("on, both moved, to 5 and 6", "okay", [.. On5, .. On6], true, true)
    ];

    /// <summary>Lists with an entry that names no pin, in each place it can stand.</summary>
    private static IEnumerable<TestCaseData> ListsThatNameNoPinSomewhere() =>
    [
        Entries("three with no pin", [.. NoPin, .. NoPin, .. NoPin]),
        Entries("a pin first, then three with none", [.. On7, .. NoPin, .. NoPin, .. NoPin]),
        Entries("none first, and the pin after it shifted", [.. NoPin, .. On7, .. NoPin, .. NoPin]),
        Entries("none and a pin, not in whole twelves", [.. NoPin, .. On7])
    ];

    /// <summary>Each state of SPI frees and holds what it should, and could be read.</summary>
    [TestCaseSource(nameof(States))]
    public void SpiChipSelects_ReadsStatusAndEveryCsCell(string? status, byte[]? pins, bool is8Free, bool is7Free)
    {
        var spi = SpiChipSelects.From(BoardWith(status, pins));

        Assert.That((spi.LeavesFree(8), spi.LeavesFree(7), spi.Unread),
            Is.EqualTo((is8Free, is7Free, (SpiUnread?)null)));
    }

    /// <summary>
    /// A list that can't be understood leaves no pin free, with its own reason. With no list the kernel's own driver
    /// falls back on 8 and 7, so nothing listed isn't nothing held.
    /// </summary>
    [TestCase(null, SpiUnread.NoPinList)]
    [TestCase(0, SpiUnread.BrokenPinList)]
    [TestCase(4, SpiUnread.BrokenPinList)]
    [TestCase(11, SpiUnread.BrokenPinList)]
    [TestCase(13, SpiUnread.BrokenPinList)]
    public void SpiThatCantBeRead_LeavesNoPinFree(int? bytes, SpiUnread reason)
    {
        byte[]? pins = bytes is { } length ? [.. On7.Concat(On7).Take(length)] : null;

        AssertNoPinIsFree(SpiChipSelects.From(BoardWith("okay", pins)), reason);
    }

    /// <summary>
    /// For an entry that names no pin the kernel's own driver takes GPIO8 or 7, so a list with one frees nothing.
    /// </summary>
    [TestCaseSource(nameof(ListsThatNameNoPinSomewhere))]
    public void AnEntryThatNamesNoPin_LeavesNoPinFree(byte[] pins) =>
        AssertNoPinIsFree(SpiChipSelects.From(BoardWith("okay", pins)), SpiUnread.BrokenPinList);

    /// <summary>A board with no SPI in its list, and a read that throws, are reasons of their own too.</summary>
    [Test]
    public void SpiThatIsntListedOrFailsItsRead_LeavesNoPinFree()
    {
        var failing = BoardWith("disabled", On7);
        failing.FailReads();

        AssertNoPinIsFree(SpiChipSelects.From(new PretendDeviceTree()), SpiUnread.NoNode);
        AssertNoPinIsFree(SpiChipSelects.From(failing), SpiUnread.ReadFailed);
    }

    /// <summary>One state, named for the test's list.</summary>
    private static TestCaseData State(string name, string? status, byte[]? pins, bool is8Free, bool is7Free) =>
        new TestCaseData(status, pins, is8Free, is7Free)
            .SetName($"{nameof(SpiChipSelects_ReadsStatusAndEveryCsCell)}({name})");

    /// <summary>One list of pins, named for the test's list.</summary>
    private static TestCaseData Entries(string name, byte[] pins) =>
        new TestCaseData(pins).SetName($"{nameof(AnEntryThatNamesNoPin_LeavesNoPinFree)}({name})");

    /// <summary>A board whose SPI has this status and this list of pins, or hasn't got them.</summary>
    private static PretendDeviceTree BoardWith(string? status, byte[]? pins)
    {
        var tree = new PretendDeviceTree();
        tree.PutText(Spi, "compatible", "brcm,bcm2835-spi");
        if (status is not null) tree.PutText(Spi, "status", status);
        if (pins is not null) tree.Put(Spi, "cs-gpios", pins);

        return tree;
    }

    /// <summary>It gives this reason, and frees neither SPI's own pins nor one it never uses.</summary>
    private static void AssertNoPinIsFree(SpiChipSelects spi, SpiUnread reason) =>
        Assert.That((spi.Unread, spi.LeavesFree(8), spi.LeavesFree(7), spi.LeavesFree(25)),
            Is.EqualTo(((SpiUnread?)reason, false, false, false)));
}
