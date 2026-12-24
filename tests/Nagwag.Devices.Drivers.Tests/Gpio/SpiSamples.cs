using Nagwag.Devices.Drivers.Board;
using Nagwag.Devices.Emulators.Board;

namespace Nagwag.Devices.Drivers.Tests.Gpio;

/// <summary>What SPI can hold of a pretend board's pins, for a test of what taps one of them.</summary>
internal static class SpiSamples
{
    private const string Spi = "soc/spi@7e204000";

    /// <summary>SPI is off, so it holds no pin.</summary>
    public static SpiChipSelects Off { get; } = SpiChipSelects.From(BoardWith("disabled"));

    /// <summary>SPI is on, and nobody can say which pins it holds.</summary>
    public static SpiChipSelects Unread { get; } = SpiChipSelects.From(BoardWith("okay"));

    /// <summary>SPI is on, and its list names this pin alone.</summary>
    public static SpiChipSelects Holding(byte pin)
    {
        var board = BoardWith("okay");
        board.Put(Spi, "cs-gpios", 0, 0, 0, 16, 0, 0, 0, pin, 0, 0, 0, 1);

        return SpiChipSelects.From(board);
    }

    /// <summary>A pretend board whose SPI says this of itself, with no list of its pins.</summary>
    private static PretendDeviceTree BoardWith(string status)
    {
        var board = new PretendDeviceTree();
        board.PutText(Spi, "status", status);

        return board;
    }
}
