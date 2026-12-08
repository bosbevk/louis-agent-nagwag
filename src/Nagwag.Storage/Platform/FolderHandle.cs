using Microsoft.Win32.SafeHandles;

namespace Nagwag.Storage.Platform;

/// <summary>
/// An open folder on Linux, held by its file descriptor, so it is closed through libc even if nobody remembers to.
/// </summary>
internal sealed class FolderHandle : SafeHandleMinusOneIsInvalid
{
    /// <summary>An empty handle, which the call into libc fills in.</summary>
    public FolderHandle()
        : base(ownsHandle: true)
    {
    }

    /// <summary>Closes the folder; a close that fails is reported to .NET's handle machinery.</summary>
    protected override bool ReleaseHandle() => LibC.Close(handle) == 0;
}
