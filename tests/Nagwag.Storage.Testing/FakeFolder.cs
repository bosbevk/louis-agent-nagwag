using Microsoft.Win32.SafeHandles;
using Nagwag.Storage.Platform;

namespace Nagwag.Storage.Testing;

/// <summary>
/// One folder the fake opened: each call goes through the platform first, so a test can fail or hold it, then does
/// the real file work with no sync.
/// </summary>
internal sealed class FakeFolder(FolderPlatform platform, string folder) : IStorageFolder
{
    /// <inheritdoc />
    public FolderFileSystem FileSystem
    {
        get
        {
            platform.Pass(FolderCall.ReadFileSystem);
            return platform.FileSystem;
        }
    }

    /// <inheritdoc />
    public SafeFileHandle CreateTemporary(string name)
    {
        platform.Pass(FolderCall.CreateTemporary);

        // As on Linux: whatever stands at the name is removed, then the file is made new, never opened.
        var path = Path.Combine(folder, name);
        File.Delete(path);
        return File.OpenHandle(path, FileMode.CreateNew, FileAccess.Write);
    }

    /// <inheritdoc />
    public void Write(SafeFileHandle file, ReadOnlySpan<byte> content)
    {
        platform.Pass(FolderCall.Write);
        RandomAccess.Write(file, content, 0);
    }

    /// <inheritdoc />
    public void SyncFile(SafeFileHandle file) => platform.Pass(FolderCall.SyncFile);

    /// <inheritdoc />
    public void Rename(string from, string to)
    {
        platform.Pass(FolderCall.Rename);
        var target = Path.Combine(folder, to);
        platform.BeforeRename(target);
        File.Move(Path.Combine(folder, from), target, overwrite: true);
    }

    /// <inheritdoc />
    public void Sync()
    {
        // Only a sync that went through makes the folder's renames safe from a power cut.
        platform.Pass(FolderCall.SyncFolder);
        platform.Synced(folder);
    }

    /// <inheritdoc />
    public void Delete(string name)
    {
        platform.Pass(FolderCall.Delete);
        File.Delete(Path.Combine(folder, name));
    }

    /// <summary>Lets the folder go, as closing it lets Linux's lock go.</summary>
    public void Dispose() => platform.Close(folder);
}
