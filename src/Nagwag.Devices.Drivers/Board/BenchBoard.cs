using Nagwag.Devices.Drivers.Board.Hardware;

namespace Nagwag.Devices.Drivers.Board;

/// <summary>
/// The one board a mark names, by the serial number its maker gave it. A mark copied to another board doesn't fit
/// there.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed record BenchBoard
{
    // Private, so a record's own text never prints it: it is a real board's number.
    private readonly string _mark;

    /// <summary>The board with this serial number, or none when the mark is blank.</summary>
    public BenchBoard(string mark) => _mark = mark;

    /// <summary>
    /// Whether the board this list belongs to is the marked one. It never throws: a number that can't be read is a no.
    /// </summary>
    public bool IsThisBoard(IDeviceTree tree)
    {
        // A board whose number is there but empty would otherwise fit a blank mark.
        if (string.IsNullOrWhiteSpace(_mark)) return false;

        try
        {
            return string.Equals(tree.ReadText(IDeviceTree.Top, "serial-number"), _mark, StringComparison.Ordinal);
        }
        catch (Exception)
        {
            return false;
        }
    }
}
