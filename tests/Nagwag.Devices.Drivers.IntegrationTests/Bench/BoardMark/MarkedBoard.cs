using Nagwag.Devices.Drivers.Board;
using Nagwag.Devices.Drivers.Board.Hardware;
using Nagwag.Devices.Drivers.Board.Hardware.Proc;

namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.BoardMark;

/// <summary>
/// Says whether a mark names the board this runs on, a yes or a no. The board's own number never comes out.
/// </summary>
/// <remarks>
/// Adapter, over the drivers' own check of a board. It is the only bench part that may name the board's reader, so the
/// gate that asks it names no driver.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class MarkedBoard
{
    private readonly IDeviceTree _tree;

    /// <summary>The board this program runs on. Nothing is read yet.</summary>
    public MarkedBoard() : this(new ProcDeviceTree())
    {
    }

    /// <summary>The board this list belongs to.</summary>
    internal MarkedBoard(IDeviceTree tree) => _tree = tree;

    /// <summary>
    /// Whether this mark is the board's own number, read again each time. No mark, and a number that can't be read, are
    /// a no.
    /// </summary>
    public bool IsNamedBy(string? mark) => mark is not null && new BenchBoard(mark).IsThisBoard(_tree);
}
