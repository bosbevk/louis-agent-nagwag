namespace Nagwag.Storage.Tests;

/// <summary>
/// The ext4 driver's journal_task, read by its table: a number, 0 included, is a journal, and anything else counts
/// as none.
/// </summary>
public sealed class FolderFileSystemTests
{
    /// <summary>A thread's id, or 0 when the thread is out of sight as from a container, both mean a journal.</summary>
    [TestCase("123\n")]
    [TestCase("0\n")]
    [TestCase("1")]
    public void AJournalTaskNumber_ReadsAsAJournal(string answer)
    {
        var fileSystem = FolderFileSystem.FromJournalTask(FolderFileSystem.ExtFamily, answer);

        Assert.That(fileSystem.HasJournal, Is.True);
    }

    /// <summary>"none" is no journal, and an answer that isn't in the table is refused as if it were none.</summary>
    [TestCase("<none>\n")]
    [TestCase(null)]
    [TestCase("")]
    [TestCase("-1")]
    [TestCase("abc")]
    [TestCase(" 12")]
    public void AnyOtherAnswer_ReadsAsNoJournal(string? answer)
    {
        var fileSystem = FolderFileSystem.FromJournalTask(FolderFileSystem.ExtFamily, answer);

        Assert.That(fileSystem.HasJournal, Is.False);
    }

    /// <summary>The file system's own type is kept as it was read.</summary>
    [Test]
    public void TheType_IsKept()
    {
        var fileSystem = FolderFileSystem.FromJournalTask(FolderFileSystem.ExtFamily, "0\n");

        Assert.That(fileSystem.Type, Is.EqualTo(0xEF53));
    }
}
