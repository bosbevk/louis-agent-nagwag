using System.Runtime.InteropServices;

namespace Nagwag.Spotter.RfDetr.Native.Layouts;

/// <summary>
/// A setting as Intel's <c>ov_property_t</c> lays it out: its name and its value, each a text in UTF-8.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
internal struct OpenVinoProperty
{
    /// <summary>Where the setting's name lies.</summary>
    public nint Key;

    /// <summary>Where its value lies.</summary>
    public nint Value;
}
