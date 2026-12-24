using Nagwag.Devices.Drivers.Board.Hardware;
using Nagwag.Devices.Drivers.Board.Hardware.Proc;

namespace Nagwag.Devices.Drivers.Tests.Board.Hardware.Proc;

/// <summary>
/// The reader of the board's device tree, on an ordinary folder laid out as the kernel's is: a folder for each node and
/// a file for each property, holding its bytes as they are.
/// </summary>
/// <seealso href="https://github.com/raspberrypi/linux/blob/rpi-6.12.y/drivers/of/kobj.c">the kernel's code that lays the folder out</seealso>
public sealed class ProcDeviceTreeTests
{
    private const string Node = "soc/spi@7e204000";

    private string _folder = null!;
    private IDeviceTree _tree = null!;

    /// <summary>A tree whose top has a made-up serial number, and which has one node, with three properties.</summary>
    [SetUp]
    public void LayOutTheTree()
    {
        _folder = Directory.CreateTempSubdirectory("nagwag-tree-").FullName;
        Directory.CreateDirectory(Path.Combine(_folder, Node));
        Put("serial-number", "0123456789abcdef\0"u8);
        Put($"{Node}/status", "okay\0"u8);
        Put($"{Node}/cs-gpios", [0, 0, 0, 7, 0, 0, 0, 8, 0, 0, 0, 1]);
        Put($"{Node}/dma-coherent", []);

        _tree = new ProcDeviceTree(_folder);
    }

    /// <summary>Takes the folder away.</summary>
    [TearDown]
    public void TakeTheFolderAway() => Directory.Delete(_folder, true);

    /// <summary>
    /// A property is its file's bytes, the zero byte of a text too, and an empty one is empty and not missing.
    /// </summary>
    [Test]
    public void AProperty_IsItsBytesAsTheyAre()
    {
        Assert.That(_tree.Read(Node, "status"), Is.EqualTo("okay\0"u8.ToArray()));
        Assert.That(_tree.Read(Node, "cs-gpios"), Is.EqualTo(new byte[] { 0, 0, 0, 7, 0, 0, 0, 8, 0, 0, 0, 1 }));
        Assert.That(_tree.Read(Node, "dma-coherent"), Is.EqualTo(Array.Empty<byte>()));
    }

    /// <summary>
    /// A node that isn't there and a property the node hasn't got are told apart: the first is no node and can't be
    /// read, the second is simply none.
    /// </summary>
    [Test]
    public void TheProcTree_TellsAMissingNodeFromAMissingProperty()
    {
        Assert.That((_tree.HasNode(Node), _tree.HasNode("soc/spi@7e204080")), Is.EqualTo((true, false)));
        Assert.That(_tree.Read(Node, "no-such-property"), Is.Null);
        Assert.That(() => _tree.Read("soc/spi@7e204080", "status"), Throws.InstanceOf<IOException>());
    }

    /// <summary>What is true of the whole board is read from the tree's own folder, not from the machine's.</summary>
    [Test]
    public void ThePropertyOfTheTop_IsReadFromTheTreesOwnFolder()
    {
        Assert.That(_tree.HasNode(IDeviceTree.Top), Is.True);
        Assert.That(_tree.ReadText(IDeviceTree.Top, "serial-number"), Is.EqualTo("0123456789abcdef"));
    }

    /// <summary>A machine that keeps no such list has no node in it.</summary>
    [Test]
    public void AMachineWithNoTree_HasNoNode() =>
        Assert.That(new ProcDeviceTree(Path.Combine(_folder, "none")).HasNode(Node), Is.False);

    /// <summary>Writes one property's file, its name relative to the tree's top.</summary>
    private void Put(string property, ReadOnlySpan<byte> value) =>
        File.WriteAllBytes(Path.Combine(_folder, property), value);
}
