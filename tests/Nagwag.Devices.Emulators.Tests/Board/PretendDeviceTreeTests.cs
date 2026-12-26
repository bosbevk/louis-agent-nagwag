using Nagwag.Devices.Drivers.Board.Hardware;
using Nagwag.Devices.Emulators.Board;

namespace Nagwag.Devices.Emulators.Tests.Board;

/// <summary>
/// The pretend device tree answers as the real one does, whose own tests hold the same answers over a folder laid out
/// as the kernel's is.
/// </summary>
public sealed class PretendDeviceTreeTests
{
    private const string Node = "soc/spi@7e204000";

    private PretendDeviceTree _tree = null!;

    /// <summary>A fresh tree for each test, with nothing in it.</summary>
    [SetUp]
    public void MakeTheTree() => _tree = new PretendDeviceTree();

    /// <summary>With nothing put in it, it has its top and no other node.</summary>
    [Test]
    public void AnEmptyTree_HasOnlyItsTop() =>
        Assert.That((_tree.HasNode(IDeviceTree.Top), _tree.HasNode(Node)), Is.EqualTo((true, false)));

    /// <summary>A property comes back as it was put, a text with its zero byte, and one never put is none.</summary>
    [Test]
    public void ANodesProperties_AreAsTheyWerePut()
    {
        _tree.Put(Node, "cs-gpios", 0, 0, 0, 7);
        _tree.PutText(Node, "status", "okay");

        Assert.That(_tree.HasNode(Node), Is.True);
        Assert.That(_tree.Read(Node, "cs-gpios"), Is.EqualTo(new byte[] { 0, 0, 0, 7 }));
        Assert.That(_tree.Read(Node, "status"), Is.EqualTo("okay\0"u8.ToArray()));
        Assert.That(((IDeviceTree)_tree).ReadText(Node, "status"), Is.EqualTo("okay"));
        Assert.That(_tree.Read(Node, "reg"), Is.Null);
    }

    /// <summary>A read of a node that isn't there throws, and so does every read once a test says so.</summary>
    [Test]
    public void AReadThatCantBe_Throws()
    {
        Assert.That(() => _tree.Read(Node, "status"), Throws.InstanceOf<IOException>());

        _tree.PutText(Node, "status", "okay");
        _tree.FailReads();

        Assert.That(() => _tree.Read(Node, "status"), Throws.InstanceOf<IOException>());
    }
}
