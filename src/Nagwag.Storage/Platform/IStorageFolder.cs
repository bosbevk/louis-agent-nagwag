using Microsoft.Win32.SafeHandles;

namespace Nagwag.Storage.Platform;

/// <summary>
/// One opened and locked folder, in which every file is made, renamed and removed by its simple name, so nothing is
/// looked up by path twice. Disposing it closes the folder and lets the lock go.
/// </summary>
internal interface IStorageFolder : IDisposable
{
    /// <summary>The file system the folder is on, as the folder itself reports it.</summary>
    FolderFileSystem FileSystem { get; }

    /// <summary>Opens the temporary file to write, making it or emptying a stray, and never following a link.</summary>
    SafeFileHandle CreateTemporary(string name);

    /// <summary>Writes the whole content at the start of the file.</summary>
    void Write(SafeFileHandle file, ReadOnlySpan<byte> content);

    /// <summary>Waits until the file's bytes are on the disk.</summary>
    void SyncFile(SafeFileHandle file);

    /// <summary>Puts one name over another in a single step.</summary>
    void Rename(string from, string to);

    /// <summary>Waits until the folder's list of names is on the disk.</summary>
    void Sync();

    /// <summary>Removes a name from the folder.</summary>
    void Delete(string name);
}
