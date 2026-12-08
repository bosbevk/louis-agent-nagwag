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
internal static unsafe partial class LibC
{
    private const int CurrentFolder = -100;
    private const int ReadOnly = 0;
    private const int WriteOnly = 0x1;
    private const int Create = 0x40;
    private const int Truncate = 0x200;
    private const int CloseOnExec = 0x80000;
    private const int NoFollowOnX64 = 0x20000;
    private const int NoFollowOnArm64 = 0x8000;
    private const uint ReadAndWriteForAll = 0x1B6;
    private const int Exclusive = 2;
    private const int NonBlocking = 4;
    private const int EmptyPath = 0x1000;
    private const uint BasicStats = 0x7FF;
    private const int StatFsSize = 128;
    private const int StatxSize = 256;
    private const int StatxDeviceMajor = 136;
    private const int StatxDeviceMinor = 140;

    // O_NOFOLLOW is the one open flag whose number differs between the two machines Nagwag runs on.
    private static int NoFollow =>
        RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? NoFollowOnArm64 : NoFollowOnX64;

    /// <summary>Opens a folder by its path, for syncing it and for working inside it.</summary>
    public static FolderHandle OpenFolder(string path) =>
        Opened(OpenFolderAt(CurrentFolder, path, ReadOnly | CloseOnExec, 0));

    /// <summary>Opens a file inside the folder to write, making it or emptying it, and refusing a link.</summary>
    public static SafeFileHandle OpenFileIn(FolderHandle folder, string name) =>
        Opened(OpenFileAt(folder, name, WriteOnly | Create | Truncate | CloseOnExec | NoFollow, ReadAndWriteForAll));

    /// <summary>Locks the folder for this writer alone, refusing at once if another holds it.</summary>
    public static void Lock(FolderHandle folder) => Check(FileLock(folder, Exclusive | NonBlocking));

    /// <summary>The number that names the folder's file system, statfs's first field.</summary>
    public static long ReadFileSystemType(FolderHandle folder)
    {
        var buffer = stackalloc byte[StatFsSize];
        Check(FileSystemStatus(folder, buffer));
        return *(long*)buffer;
    }

    /// <summary>The folder's device as /sys names it, its major and minor numbers, such as "8:48".</summary>
    public static string ReadDeviceNumber(FolderHandle folder)
    {
        var buffer = stackalloc byte[StatxSize];
        Check(ExtendedStatus(folder, "", EmptyPath, BasicStats, buffer));
        return $"{*(uint*)(buffer + StatxDeviceMajor)}:{*(uint*)(buffer + StatxDeviceMinor)}";
    }

    /// <summary>Puts one name over another in the same folder, in a single step.</summary>
    public static void Rename(FolderHandle folder, string from, string to) =>
        Check(RenameAt(folder, from, folder, to));

    /// <summary>Removes a name from the folder.</summary>
    public static void Delete(FolderHandle folder, string name) => Check(UnlinkAt(folder, name, 0));

    /// <summary>Waits until the file's bytes are on the disk.</summary>
    public static void Sync(SafeFileHandle file) => Check(FileSync(file));

    /// <summary>Waits until the folder's list of names is on the disk.</summary>
    public static void Sync(FolderHandle folder) => Check(FolderSync(folder));

    /// <summary>Closes a descriptor; the handle that owns it is the only caller.</summary>
    public static int Close(nint descriptor) => CloseDescriptor(descriptor);

    private static T Opened<T>(T handle)
        where T : SafeHandle
    {
        if (handle.IsInvalid)
        {
            throw LastFailure();
        }

        return handle;
    }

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
    private static partial FolderHandle OpenFolderAt(int folder, string path, int flags, uint mode);

    [LibraryImport("libc", EntryPoint = "openat", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
    private static partial SafeFileHandle OpenFileAt(FolderHandle folder, string name, int flags, uint mode);

    [LibraryImport("libc", EntryPoint = "flock", SetLastError = true)]
    private static partial int FileLock(FolderHandle folder, int operation);

    [LibraryImport("libc", EntryPoint = "fstatfs", SetLastError = true)]
    private static partial int FileSystemStatus(FolderHandle folder, byte* status);

    [LibraryImport("libc", EntryPoint = "statx", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
    private static partial int ExtendedStatus(FolderHandle folder, string path, int flags, uint mask, byte* status);

    [LibraryImport("libc", EntryPoint = "renameat", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
    private static partial int RenameAt(FolderHandle fromFolder, string from, FolderHandle toFolder, string to);

    [LibraryImport("libc", EntryPoint = "unlinkat", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
    private static partial int UnlinkAt(FolderHandle folder, string name, int flags);

    [LibraryImport("libc", EntryPoint = "fsync", SetLastError = true)]
    private static partial int FileSync(SafeFileHandle file);

    [LibraryImport("libc", EntryPoint = "fsync", SetLastError = true)]
    private static partial int FolderSync(FolderHandle folder);

    [LibraryImport("libc", EntryPoint = "close", SetLastError = true)]
    private static partial int CloseDescriptor(nint descriptor);
}
