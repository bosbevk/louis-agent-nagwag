using System.Runtime.InteropServices;

namespace Nagwag.Spotter.RfDetr.Native.Handles;

/// <summary>
/// A pointer to something of Intel's that is ours to free, which the system sees to once, whoever lets it go.
/// </summary>
internal abstract class OpenVinoHandle : SafeHandle
{
    private readonly Action<nint> _free;

    /// <summary>Takes over a pointer, and how to free it.</summary>
    protected OpenVinoHandle(nint pointer, Action<nint> free)
        : base(nint.Zero, ownsHandle: true)
    {
        _free = free;
        SetHandle(pointer);
    }

    /// <summary>The pointer, for a call that reads it while this is held.</summary>
    public nint Pointer => handle;

    /// <inheritdoc />
    public override bool IsInvalid => handle == nint.Zero;

    /// <inheritdoc />
    protected override bool ReleaseHandle()
    {
        _free(handle);
        return true;
    }
}
