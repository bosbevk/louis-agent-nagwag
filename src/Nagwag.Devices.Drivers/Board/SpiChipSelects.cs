using System.Buffers.Binary;
using Nagwag.Devices.Drivers.Board.Hardware;

namespace Nagwag.Devices.Drivers.Board;

/// <summary>
/// The pins the board's main SPI bus chooses its chips with, as they were when they were read. It says nothing of the
/// board's other SPI buses, or of any other part that was given the same pin.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class SpiChipSelects
{
    /// <summary>Where the board's list keeps that bus, by the address of its registers.</summary>
    private const string Spi = "soc/spi@7e204000";

    /// <summary>
    /// How long one entry of the list of pins is, and where the pin is in it: whose pin it is, the pin's number and
    /// whether it is active when low, four bytes each.
    /// </summary>
    private const int EntryBytes = 12, PinStart = 4;

    /// <summary>The pin the kernel's own SPI driver takes for a second chip that the list has no entry for.</summary>
    private const int UnlistedSecondPin = 7;

    private readonly int[] _held = [];

    /// <summary>These pins are held, and no other.</summary>
    private SpiChipSelects(int[] held) => _held = held;

    /// <summary>Nobody can say which pins are held.</summary>
    private SpiChipSelects(SpiUnread unread) => Unread = unread;

    /// <summary>Why the pins couldn't be read, or nothing when they were.</summary>
    public SpiUnread? Unread { get; }

    /// <summary>Reads which pins SPI holds. It never throws: what can't be read is kept as the reason.</summary>
    public static SpiChipSelects From(IDeviceTree tree)
    {
        try
        {
            return Read(tree);
        }
        catch (Exception)
        {
            return new SpiChipSelects(SpiUnread.ReadFailed);
        }
    }

    /// <summary>
    /// Whether the main SPI bus chooses no chip with this pin, its BCM GPIO number. It is never yes when the pins
    /// couldn't be read, and it says nothing of that bus's clock and data, GPIO9 to 11.
    /// </summary>
    public bool LeavesFree(int pin) => Unread is null && !_held.Contains(pin);

    /// <summary>Reads whether SPI is on, and then its list of pins.</summary>
    private static SpiChipSelects Read(IDeviceTree tree)
    {
        if (!tree.HasNode(Spi)) return new SpiChipSelects(SpiUnread.NoNode);

        // As the kernel itself reads it: a part with no status is on.
        if (tree.ReadText(Spi, "status") is not (null or "okay" or "ok")) return new SpiChipSelects([]);

        return tree.Read(Spi, "cs-gpios") switch
        {
            // With no list the kernel's own SPI driver takes GPIO8 and 7, so this is never "no pin held".
            null => new SpiChipSelects(SpiUnread.NoPinList),
            var pins when !NamesAPinInEachEntry(pins) => new SpiChipSelects(SpiUnread.BrokenPinList),
            var pins => new SpiChipSelects(PinsIn(pins))
        };
    }

    /// <summary>Whether the list has entries, all of them whole, and each says whose pin it is.</summary>
    // An owner of 0 is the kernel's word for "no pin named", and its SPI driver then takes GPIO8 or 7. Such an entry is
    // four bytes and not twelve, so the first one always stands where an owner should, and what follows it is shifted.
    private static bool NamesAPinInEachEntry(byte[] pins) =>
        pins.Length is not 0 && pins.Length % EntryBytes is 0 &&
        pins.Chunk(EntryBytes).All(entry => BinaryPrimitives.ReadInt32BigEndian(entry) is not 0);

    /// <summary>
    /// The pins held by a list of whole entries: each one it names, and GPIO7 too when it names only one.
    /// </summary>
    // The bus has a second chip select whether it is listed or not, and any device may be put on it.
    private static int[] PinsIn(byte[] pins)
    {
        int[] named =
            [.. pins.Chunk(EntryBytes).Select(entry => BinaryPrimitives.ReadInt32BigEndian(entry.AsSpan(PinStart)))];

        return named.Length is 1 ? [.. named, UnlistedSecondPin] : named;
    }
}
