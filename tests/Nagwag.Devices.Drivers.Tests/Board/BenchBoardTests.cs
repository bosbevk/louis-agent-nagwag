using Nagwag.Devices.Drivers.Board;
using Nagwag.Devices.Drivers.Board.Hardware;
using Nagwag.Devices.Emulators.Board;

namespace Nagwag.Devices.Drivers.Tests.Board;

/// <summary>
/// Whether this board is the one a mark names, over a pretend device tree. Every number here is made up, and that a
/// real Pi gives its own in this way is still to be seen.
/// </summary>
public sealed class BenchBoardTests
{
    private const string Number = "0123456789abcdef";

    /// <summary>How a board's number can't be read.</summary>
    public enum Unreadable
    {
        /// <summary>The board's list has no such property.</summary>
        NoProperty,

        /// <summary>The property is there with nothing in it.</summary>
        Empty,

        /// <summary>The property is a text with no letters, its zero byte alone.</summary>
        ZeroByteAlone,

        /// <summary>The number is there and its read throws.</summary>
        ReadThrows
    }

    /// <summary>
    /// The number as the kernel gives it, with its zero byte, fits its own mark. It doesn't fit another number, one cut
    /// in half or one digit too long, nor a blank mark.
    /// </summary>
    [TestCase(Number, true)]
    [TestCase("fedcba9876543210", false)]
    [TestCase("01234567", false)]
    [TestCase($"{Number}0", false)]
    [TestCase("0123456789ABCDEF", false)]
    [TestCase("", false)]
    [TestCase("   ", false)]
    public void TheBenchBoard_IsTheOneItsMarkNames_AndNoOther(string mark, bool isThisBoard)
    {
        var tree = new PretendDeviceTree();
        tree.PutText(IDeviceTree.Top, "serial-number", Number);

        Assert.That(new BenchBoard(mark).IsThisBoard(tree), Is.EqualTo(isThisBoard));
    }

    /// <summary>A number that can't be read fits no mark, a blank one least of all, and nothing is thrown.</summary>
    [Test]
    public void ANumberThatCantBeRead_FitsNoMark([Values] Unreadable way, [Values(Number, "")] string mark) =>
        Assert.That(new BenchBoard(mark).IsThisBoard(BoardThatIs(way)), Is.False);

    /// <summary>The mark is a real board's number, so it never comes out in the record's own text.</summary>
    [Test]
    public void ItsText_NeverHoldsTheMark() =>
        Assert.That(new BenchBoard(Number).ToString(), Does.Not.Contain(Number));

    /// <summary>A board whose number can't be read, in this way.</summary>
    private static PretendDeviceTree BoardThatIs(Unreadable way)
    {
        var tree = new PretendDeviceTree();
        switch (way)
        {
            case Unreadable.Empty:
                tree.Put(IDeviceTree.Top, "serial-number");
                break;
            case Unreadable.ZeroByteAlone:
                tree.PutText(IDeviceTree.Top, "serial-number", "");
                break;
            case Unreadable.ReadThrows:
                tree.PutText(IDeviceTree.Top, "serial-number", Number);
                tree.FailReads();
                break;
        }

        return tree;
    }
}
