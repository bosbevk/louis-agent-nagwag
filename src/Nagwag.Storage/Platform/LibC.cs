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
    private const int MustBeNew = 0x80;
    private const int CloseOnExec = 0x80000;
    private const int FolderOnlyOnX64 = 0x10000;
    private const int FolderOnlyOnArm64 = 0x4000;
    private const uint ReadAndWriteForAll = 0x1B6;
    private const int Exclusive = 2;
    private const int NonBlocking = 4;
    private const int NoSuchFile = 2;
    private const int EmptyPath = 0x1000;
    private const uint BasicStats = 0x7FF;
    private const int StatFsSize = 128;
    private const int StatxSize = 256;
    private const int StatxDeviceMajor = 136;
    private const int StatxDeviceMinor = 140;

    /// <summary>O_DIRECTORY, the one flag we use whose number differs between Nagwag's two machines.</summary>
    private static int FolderOnly =>
        RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? FolderOnlyOnArm64 : FolderOnlyOnX64;

    /// <summary>
    /// Opens a folder by its path, for syncing it and for working inside it, refused at once with ENOTDIR if it isn't
    /// one, so a named pipe there is never opened as a pipe.
    /// </summary>
    public static FolderHandle OpenFolder(string path) =>
        RequireValid(OpenFolderAt(CurrentFolder, path, ReadOnly | FolderOnly | CloseOnExec, 0));

    /// <summary>
    /// Makes a new file inside the folder to write, refused if anything at all already has its name, a link included,
    /// which is never followed.
    /// </summary>
    public static SafeFileHandle CreateNewFileIn(FolderHandle folder, string name) =>
        RequireValid(OpenFileAt(folder, name, WriteOnly | Create | MustBeNew | CloseOnExec, ReadAndWriteForAll));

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

    /// <summary>Removes a name from the folder if it is there; one already gone is no failure.</summary>
    public static void DeleteIfPresent(FolderHandle folder, string name)
    {
        if (UnlinkAt(folder, name, 0) == 0)
        {
            return;
        }

        var failure = LastFailure();
        if (failure.NativeErrorCode != NoSuchFile)
        {
            throw failure;
        }
    }

    /// <summary>Waits until the file's bytes are on the disk.</summary>
    public static void Sync(SafeFileHandle file) => Check(FileSync(file));

    /// <summary>Waits until the folder's list of names is on the disk.</summary>
    public static void Sync(FolderHandle folder) => Check(FolderSync(folder));

    /// <summary>Closes a descriptor; the handle that owns it is the only caller.</summary>
    public static int Close(nint descriptor) => CloseDescriptor(descriptor);

    /// <summary>Hands back a handle the kernel opened, and throws its errno for one it refused.</summary>
    private static T RequireValid<T>(T handle)
        where T : SafeHandle
    {
        if (handle.IsInvalid)
        {
            throw LastFailure();
        }

        return handle;
    }

    /// <summary>Lets a call that answered 0 through, and throws the errno of any other answer.</summary>
    private static void Check(int result)
    {
        if (result != 0)
        {
            throw LastFailure();
        }
    }

    /// <summary>The errno the generated call kept, as an exception that takes its message from the OS.</summary>
    private static Win32Exception LastFailure() => new(Marshal.GetLastPInvokeError());

    /// <summary>Linux's openat, for a folder.</summary>
    [LibraryImport("libc", EntryPoint = "openat", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
    private static partial FolderHandle OpenFolderAt(int folder, string path, int flags, uint mode);

    /// <summary>Linux's openat, for a file inside an opened folder.</summary>
    [LibraryImport("libc", EntryPoint = "openat", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
    private static partial SafeFileHandle OpenFileAt(FolderHandle folder, string name, int flags, uint mode);

    /// <summary>Linux's flock.</summary>
    [LibraryImport("libc", EntryPoint = "flock", SetLastError = true)]
    private static partial int FileLock(FolderHandle folder, int operation);

    /// <summary>Linux's fstatfs, which fills in what the folder's file system is.</summary>
    [LibraryImport("libc", EntryPoint = "fstatfs", SetLastError = true)]
    private static partial int FileSystemStatus(FolderHandle folder, byte* status);

    /// <summary>Linux's statx, which fills in the folder's device among the rest.</summary>
    [LibraryImport("libc", EntryPoint = "statx", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
    private static partial int ExtendedStatus(FolderHandle folder, string path, int flags, uint mask, byte* status);

    /// <summary>Linux's renameat.</summary>
    [LibraryImport("libc", EntryPoint = "renameat", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
    private static partial int RenameAt(FolderHandle fromFolder, string from, FolderHandle toFolder, string to);

    /// <summary>Linux's unlinkat.</summary>
    [LibraryImport("libc", EntryPoint = "unlinkat", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
    private static partial int UnlinkAt(FolderHandle folder, string name, int flags);

    /// <summary>Linux's fsync, for a file.</summary>
    [LibraryImport("libc", EntryPoint = "fsync", SetLastError = true)]
    private static partial int FileSync(SafeFileHandle file);

    /// <summary>Linux's fsync, for a folder.</summary>
    [LibraryImport("libc", EntryPoint = "fsync", SetLastError = true)]
    private static partial int FolderSync(FolderHandle folder);

    /// <summary>Linux's close.</summary>
    [LibraryImport("libc", EntryPoint = "close", SetLastError = true)]
    private static partial int CloseDescriptor(nint descriptor);
}
