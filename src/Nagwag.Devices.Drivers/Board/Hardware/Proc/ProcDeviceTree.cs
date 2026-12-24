namespace Nagwag.Devices.Drivers.Board.Hardware.Proc;

/// <summary>The device tree of the board this program runs on. A machine that keeps none simply has no nodes.</summary>
/// <remarks>
/// Adapter, over the folder in which the Linux kernel shows its tree: a folder for each node and a file for each
/// property.
/// </remarks>
/// <seealso href="https://www.kernel.org/doc/Documentation/ABI/testing/sysfs-firmware-ofw">the kernel's page on that folder</seealso>
public sealed class ProcDeviceTree : IDeviceTree
{
    private readonly string _folder;

    /// <summary>This board's own tree. Nothing is read yet.</summary>
    public ProcDeviceTree() : this("/proc/device-tree")
    {
    }

    /// <summary>The tree laid out in this folder.</summary>
    internal ProcDeviceTree(string folder) => _folder = folder;

    /// <inheritdoc />
    public bool HasNode(string node) => Directory.Exists(Path.Combine(_folder, node));

    /// <inheritdoc />
    public byte[]? Read(string node, string property)
    {
        try
        {
            return File.ReadAllBytes(Path.Combine(_folder, node, property));
        }
        catch (FileNotFoundException)
        {
            // Only this property is missing. A node that is missing is another exception, and that one goes on.
            return null;
        }
    }
}
