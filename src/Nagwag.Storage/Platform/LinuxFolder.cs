using Microsoft.Win32.SafeHandles;

namespace Nagwag.Storage.Platform;

/// <summary>
/// A folder on Linux, opened and locked, in which every call names a file relative to the folder's own handle.
/// Closing it lets the lock go.
/// </summary>
internal sealed class LinuxFolder(FolderHandle handle) : IStorageFolder
{
    private const string BlockDevices = "/sys/dev/block";
    private const string ExtFileSystems = "/sys/fs/ext4";
    private const string JournalTask = "journal_task";

    /// <inheritdoc />
    public FolderFileSystem FileSystem
    {
        get
        {
            var type = LibC.ReadFileSystemType(handle);
            return type == FolderFileSystem.ExtFamily
                ? FolderFileSystem.FromJournalTask(type, ReadJournalTask())
                : new FolderFileSystem(type, HasJournal: false);
        }
    }

    /// <inheritdoc />
    public SafeFileHandle CreateTemporary(string name)
    {
        // Whatever stands at the name, a stray, a link of either kind or a pipe, is removed and never opened, so the
        // file written is always a new one of the writer's own.
        LibC.DeleteIfPresent(handle, name);
        return LibC.CreateNewFileIn(handle, name);
    }

    /// <inheritdoc />
    public void Write(SafeFileHandle file, ReadOnlySpan<byte> content) => RandomAccess.Write(file, content, 0);

    /// <inheritdoc />
    public void SyncFile(SafeFileHandle file) => LibC.Sync(file);

    /// <inheritdoc />
    public void Rename(string from, string to) => LibC.Rename(handle, from, to);

    /// <inheritdoc />
    public void Sync() => LibC.Sync(handle);

    /// <inheritdoc />
    public void Delete(string name) => LibC.Delete(handle, name);

    /// <summary>Closes the folder, which lets its lock go.</summary>
    public void Dispose() => handle.Dispose();

    /// <summary>
    /// Reads the folder's journal thread through /sys/dev/block/major:minor, which links to its device, and the ext4
    /// driver's entry for that device. Anything missing or unreadable on the way is no answer, which counts as none.
    /// </summary>
    private string? ReadJournalTask()
    {
        var device = new FileInfo(Path.Combine(BlockDevices, LibC.ReadDeviceNumber(handle))).LinkTarget;
        if (device is null)
        {
            return null;
        }

        try
        {
            return File.ReadAllText(Path.Combine(ExtFileSystems, Path.GetFileName(device), JournalTask));
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
