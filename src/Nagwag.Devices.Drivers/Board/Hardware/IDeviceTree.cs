using System.Text;

namespace Nagwag.Devices.Drivers.Board.Hardware;

/// <summary>
/// The list the board's kernel keeps of its own hardware, its device tree: a node for each piece, and that piece's
/// properties as the bytes the kernel gives.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public interface IDeviceTree
{
    /// <summary>The node at the very top, which says what is true of the whole board.</summary>
    const string Top = "";

    /// <summary>Whether the list has this node, named by its path from the top with no slash before it.</summary>
    bool HasNode(string node);

    /// <summary>
    /// This property of the node, or nothing when the node has no such property. A read that fails throws, and so does
    /// one of a node that isn't there.
    /// </summary>
    byte[]? Read(string node, string property);

    /// <summary>The same, for a property that is text, without the zero byte the kernel ends a text with.</summary>
    string? ReadText(string node, string property) =>
        Read(node, property) is { } bytes
            ? Encoding.UTF8.GetString([.. bytes.TakeWhile(letter => letter is not 0)])
            : null;
}
