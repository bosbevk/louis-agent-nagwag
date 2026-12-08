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
    public FolderFileSystem FileSystem => platform.FileSystem;

    /// <inheritdoc />
    public SafeFileHandle CreateTemporary(string name)
    {
        platform.Pass(FolderCall.CreateTemporary);
        return File.OpenHandle(Path.Combine(folder, name), FileMode.Create, FileAccess.Write);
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
        File.Move(Path.Combine(folder, from), Path.Combine(folder, to), overwrite: true);
    }

    /// <inheritdoc />
    public void Sync() => platform.Pass(FolderCall.SyncFolder);

    /// <inheritdoc />
    public void Delete(string name)
    {
        platform.Pass(FolderCall.Delete);
        File.Delete(Path.Combine(folder, name));
    }

    /// <summary>Lets the folder go, as closing it lets Linux's lock go.</summary>
    public void Dispose() => platform.Close(folder);
}
