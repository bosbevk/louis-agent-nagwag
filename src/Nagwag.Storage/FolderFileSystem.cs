using System.Globalization;

namespace Nagwag.Storage;

/// <summary>
/// The file system a folder is on: the number Linux names it by, and for the ext family whether it keeps a journal,
/// which ext2 doesn't.
/// </summary>
/// <param name="Type">The file system's number, statfs's f_type, such as 0xEF53 for the ext family.</param>
/// <param name="HasJournal">Whether the ext4 driver shows a journal for it; never for any other family.</param>
internal sealed record FolderFileSystem(long Type, bool HasJournal)
{
    /// <summary>ext2, ext3 and ext4 all report this one number.</summary>
    public const long ExtFamily = 0xEF53;

    /// <summary>
    /// Reads the ext4 driver's journal_task answer: the journal thread's id, 0 when that thread is out of sight, or
    /// "&lt;none&gt;". A number of either kind is a journal; anything else, missing or unread, counts as none.
    /// </summary>
    public static FolderFileSystem FromJournalTask(long type, string? journalTask) =>
        new(type, IsThreadId(journalTask));

    /// <summary>Digits only, no sign and no space: the kernel prints the id with one newline after it.</summary>
    private static bool IsThreadId(string? journalTask) =>
        int.TryParse(journalTask?.TrimEnd('\n'), NumberStyles.None, CultureInfo.InvariantCulture, out _);
}
