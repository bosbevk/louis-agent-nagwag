using System.Runtime.InteropServices;

namespace Nagwag.Spotter.RfDetr.Native.Layouts;

/// <summary>
/// A shape as Intel's <c>ov_shape_t</c> lays it out: how many sides, and where their lengths lie, each eight bytes.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
internal struct OpenVinoShape
{
    /// <summary>How many sides it has.</summary>
    public long Rank;

    /// <summary>Where the lengths of the sides lie.</summary>
    public nint Sides;
}
