using Nagwag.Pictures.Cutting;
using Nagwag.Pictures.Opening;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Closer;

/// <summary>A cutter that cuts nothing and keeps what it was ordered to.</summary>
internal sealed class KeptCutter
{
    private readonly List<(int StripRows, CutOrder Order)> _orders = [];

    /// <summary>What it gives back as every cut, so a test knows it in the reader's request.</summary>
    public static byte[] Cutting { get; } = [0xFF, 0xD8, 0xFF, 0xE0, 9, 9, 0xFF, 0xD9];

    /// <summary>The strip and the order of each cut, in turn.</summary>
    public IReadOnlyList<(int StripRows, CutOrder Order)> Orders => _orders;

    /// <summary>Whether it says it made a cut lighter.</summary>
    public bool Brighter { get; set; }

    /// <summary>What happens before a cut is made, which may throw or wait.</summary>
    public Action BeforeItCuts { get; set; } = () => { };

    /// <summary>Takes one order.</summary>
    public PictureCut Cut(byte[] jpeg, int stripRows, CutOrder order)
    {
        _orders.Add((stripRows, order));
        BeforeItCuts();
        var size = new PictureSize(order.Box.Right - order.Box.Left, order.Box.Bottom - order.Box.Top);
        return new PictureCut(Cutting, size, order.Box, Brighter);
    }
}
