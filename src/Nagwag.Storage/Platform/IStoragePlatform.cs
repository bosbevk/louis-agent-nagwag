namespace Nagwag.Storage.Platform;

/// <summary>
/// Where the durable write meets the operating system: it opens a folder, locked against any other writer, for
/// one replace.
/// </summary>
/// <remarks>
/// Ports and Adapters. Linux is one adapter and the test-only fake another, so every stage of a replace can be
/// failed on purpose and tested on any machine, while only Linux's own adapter needs Linux.
/// </remarks>
internal interface IStoragePlatform
{
    /// <summary>Opens the folder and locks it; a folder another writer holds is refused here.</summary>
    IStorageFolder OpenFolder(string folder);
}
