using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Nagwag.Storage.Platform;

/// <summary>
/// The few Linux calls the durable write needs, each one checked: a call the kernel refuses throws with its errno,
/// so a failed sync can never pass for a good one.
/// </summary>
/// <remarks>
/// .NET's own <c>Flush(true)</c> returns as if it had synced when the kernel answers EROFS or EINVAL, so the syncs
/// are made here, through libc, where every answer but success is reported.
/// </remarks>
internal static partial class LibC
{
    private const int CurrentFolder = -100;
    private const int ReadOnly = 0;
    private const int CloseOnExec = 0x80000;

    /// <summary>Opens a folder by its path, for syncing it and, later, for working inside it.</summary>
    public static FolderHandle OpenFolder(string path)
    {
        var folder = OpenAt(CurrentFolder, path, ReadOnly | CloseOnExec, 0);
        if (folder.IsInvalid)
        {
            throw LastFailure();
        }

        return folder;
    }

    /// <summary>Waits until the file's bytes are on the disk.</summary>
    public static void Sync(SafeFileHandle file) => Check(FileSync(file));

    /// <summary>Waits until the folder's list of names is on the disk.</summary>
    public static void Sync(FolderHandle folder) => Check(FolderSync(folder));

    /// <summary>Closes a descriptor; the handle that owns it is the only caller.</summary>
    public static int Close(nint descriptor) => CloseDescriptor(descriptor);

    private static void Check(int result)
    {
        if (result != 0)
        {
            throw LastFailure();
        }
    }

    // The errno the generated call kept; Win32Exception takes its message from the OS.
    private static Win32Exception LastFailure() => new(Marshal.GetLastPInvokeError());

    [LibraryImport("libc", EntryPoint = "openat", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
    private static partial FolderHandle OpenAt(int folder, string path, int flags, uint mode);

    [LibraryImport("libc", EntryPoint = "fsync", SetLastError = true)]
    private static partial int FileSync(SafeFileHandle file);

    [LibraryImport("libc", EntryPoint = "fsync", SetLastError = true)]
    private static partial int FolderSync(FolderHandle folder);

    [LibraryImport("libc", EntryPoint = "close", SetLastError = true)]
    private static partial int CloseDescriptor(nint descriptor);
}
