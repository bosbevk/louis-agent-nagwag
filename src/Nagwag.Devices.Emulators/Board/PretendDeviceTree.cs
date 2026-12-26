using System.Text;
using Nagwag.Devices.Drivers.Board.Hardware;

namespace Nagwag.Devices.Emulators.Board;

/// <summary>
/// The kernel's list of a board's hardware, with no board. It has nothing in it but its top until a test puts something
/// there, and a test can make its reads fail.
/// </summary>
/// <remarks>
/// Fowler's fake, at the drivers' port for that list, so what they conclude from it can be tested on any machine.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0001-three-standing-rules.md">decision record 0001: every device tool has a pretend twin, built first</seealso>
public sealed class PretendDeviceTree : IDeviceTree
{
    private readonly Dictionary<string, Dictionary<string, byte[]>> _nodes = new() { [IDeviceTree.Top] = [] };
    private bool _readsFail;

    /// <inheritdoc />
    public bool HasNode(string node) => _nodes.ContainsKey(node);

    /// <inheritdoc />
    public byte[]? Read(string node, string property)
    {
        if (_readsFail) throw new IOException();
        if (!_nodes.TryGetValue(node, out var properties)) throw new DirectoryNotFoundException();

        return properties.GetValueOrDefault(property);
    }

    /// <summary>Gives the node this property, as the bytes the kernel would give, and makes the node with it.</summary>
    public void Put(string node, string property, params byte[] value)
    {
        _nodes.TryAdd(node, []);
        _nodes[node][property] = value;
    }

    /// <summary>The same for a text, with the zero byte the kernel ends one with.</summary>
    public void PutText(string node, string property, string text) =>
        Put(node, property, Encoding.UTF8.GetBytes($"{text}\0"));

    /// <summary>Makes every read throw from now on, as one of a list that is just being changed does.</summary>
    public void FailReads() => _readsFail = true;
}
