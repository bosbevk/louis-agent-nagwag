namespace Nagwag.Storage.Platform;

/// <summary>
/// Opens a folder on Linux and locks it with flock, so a second writer is refused for the whole replace.
/// </summary>
internal sealed class LinuxPlatform : IStoragePlatform
{
    /// <inheritdoc />
    public IStorageFolder OpenFolder(string folder)
    {
        var handle = LibC.OpenFolder(folder);
        try
        {
            LibC.Lock(handle);
            return new LinuxFolder(handle);
        }
        catch
        {
            // A folder that can't be locked is closed again before the refusal goes on.
            handle.Dispose();
            throw;
        }
    }
}
