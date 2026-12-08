namespace Nagwag.Storage;

/// <summary>
/// The file systems a replace may trust to keep a rename through a power cut: xfs, btrfs, and the ext family only
/// with a journal, since ext2 has none. Anything else is refused, an overlay in RAM, tmpfs and ramfs among them.
/// </summary>
internal static class SupportedFileSystems
{
    private const long Xfs = 0x58465342;
    private const long Btrfs = 0x9123683E;

    /// <summary>Whether a replace may run in a folder on this file system.</summary>
    public static bool Allows(FolderFileSystem fileSystem) =>
        fileSystem switch
        {
            { Type: FolderFileSystem.ExtFamily, HasJournal: true } => true,
            { Type: Xfs or Btrfs } => true,
            _ => false,
        };
}
