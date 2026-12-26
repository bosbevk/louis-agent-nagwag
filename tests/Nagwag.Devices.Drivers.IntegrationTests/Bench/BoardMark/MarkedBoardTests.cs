using System.Text;
using Nagwag.Devices.Drivers.Board.Hardware;

namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.BoardMark;

/// <summary>
/// The gate opens on the one board its mark names, over a pretend board. Every number here is made up, and the board's
/// model is the bench's own in every case, so a gate that went by the model would open where it must not.
/// </summary>
[Category("Integration")]
public sealed class MarkedBoardTests
{
    private const string MarkVariable = "Composition__BenchBoard";
    private const string Number = "0123456789abcdef";
    private const string AnotherNumber = "fedcba9876543210";
    private const string Model = "Raspberry Pi Zero 2 W";

    private PretendBoard _board = null!;

    /// <summary>How a board's number can't be read.</summary>
    public enum Unreadable
    {
        /// <summary>The board's list has no number.</summary>
        NotThere,

        /// <summary>The number is a text with no letters, its zero byte alone.</summary>
        Empty,

        /// <summary>The read throws, and its words hold the number.</summary>
        ReadThrows
    }

    /// <summary>A board of the bench's model, with the made-up number.</summary>
    [SetUp]
    public void MakeTheBoard() => _board = new PretendBoard();

    /// <summary>The board's own number opens the gate.</summary>
    [Test]
    public void TheBoardsOwnNumber_OpensTheGate() => Assert.That(IsOpen(GateOver(Number)), Is.True);

    /// <summary>Any other mark keeps the gate shut, the board's own model too.</summary>
    [TestCase(AnotherNumber)]
    [TestCase("01234567")]
    [TestCase($"{Number}0")]
    [TestCase(Model)]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase(null)]
    public void AnyOtherMark_KeepsTheGateShut(string? mark) => AssertShut(mark);

    /// <summary>
    /// A board whose number can't be read keeps the gate shut, for a good mark and for a blank one, and nothing is
    /// thrown.
    /// </summary>
    [Test]
    public void ANumberThatCantBeRead_KeepsTheGateShut([Values] Unreadable way, [Values(Number, "")] string mark)
    {
        _board.ReadNumber = way switch
        {
            Unreadable.NotThere => () => null,
            Unreadable.Empty => () => Bytes(""),
            _ => () => throw new UnauthorizedAccessException($"{Number} may not be read")
        };

        AssertShut(mark);
    }

    /// <summary>The board is asked again each time, so what it said before never counts.</summary>
    [Test]
    public void TheBoard_IsAskedAgainEachTime()
    {
        var gate = GateOver(Number);
        Assert.That(IsOpen(gate), Is.True, "its own number");

        _board.ReadNumber = () => Bytes(AnotherNumber);
        Assert.That(IsOpen(gate), Is.False, "another number");

        _board.ReadNumber = () => Bytes(Number);
        Assert.That(IsOpen(gate), Is.True, "its own number again");
    }

    /// <summary>With this mark the gate is shut, for a reason that holds neither the mark nor the number.</summary>
    private void AssertShut(string? mark)
    {
        bool isOpen = GateOver(mark).IsOpenFor(BenchPart.Camera, out string shutBecause);

        Assert.Multiple(() =>
        {
            Assert.That(isOpen, Is.False);
            Assert.That(shutBecause, Is.EqualTo($"{MarkVariable} doesn't name this board"));
        });
    }

    /// <summary>Whether a case of the camera may start.</summary>
    private static bool IsOpen(BenchGate gate) => gate.IsOpenFor(BenchPart.Camera, out _);

    /// <summary>The gate of a bench run a person started with this mark, on the pretend board.</summary>
    private BenchGate GateOver(string? mark) =>
        new(name => name == MarkVariable ? mark : "eye", new MarkedBoard(_board).IsNamedBy);

    /// <summary>A text as the kernel gives it, with its zero byte.</summary>
    private static byte[] Bytes(string text) => Encoding.UTF8.GetBytes($"{text}\0");

    /// <summary>A board's own list, with the bench's model and the number a test gives it.</summary>
    // Written here, since nothing in Bench/ may name the pretend devices.
    private sealed class PretendBoard : IDeviceTree
    {
        /// <summary>What a read of the board's number does.</summary>
        public Func<byte[]?> ReadNumber { get; set; } = () => Bytes(Number);

        /// <inheritdoc />
        public bool HasNode(string node) => node == IDeviceTree.Top;

        /// <inheritdoc />
        public byte[]? Read(string node, string property) => (node, property) switch
        {
            (IDeviceTree.Top, "serial-number") => ReadNumber(),
            (IDeviceTree.Top, "model") => Bytes(Model),
            (IDeviceTree.Top, _) => null,
            _ => throw new DirectoryNotFoundException()
        };
    }
}
