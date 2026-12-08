using Nagwag.Storage.Failures;
using Nagwag.Storage.Testing;

namespace Nagwag.Storage.Tests;

/// <summary>
/// The file systems the writer trusts: xfs, btrfs and the ext family with a journal. Any other is refused at Write,
/// before anything is made, with the target untouched.
/// </summary>
public sealed class FileSystemTests
{
    private const long Overlay = 0x794c7630;
    private const long Tmpfs = 0x01021994;
    private const long Ramfs = 0x858458f6;
    private const long Xfs = 0x58465342;
    private const long Btrfs = 0x9123683E;
    private const long Proc = 0x9fa0;

    private string _folder = "";
    private string _target = "";
    private FolderPlatform _platform = null!;

    /// <summary>Each test has a folder of its own, holding a target whose content is "old".</summary>
    [SetUp]
    public void MakeTheFolder()
    {
        _folder = Directory.CreateTempSubdirectory("nagwag-storage-").FullName;
        _target = Path.Combine(_folder, "state.json");
        File.WriteAllText(_target, "old");
        _platform = new FolderPlatform();
    }

    /// <summary>The folder goes, with whatever a test left in it, and so does the fake.</summary>
    [TearDown]
    public void RemoveTheFolder()
    {
        Directory.Delete(_folder, recursive: true);
        _platform.Dispose();
    }

    /// <summary>
    /// A file system that may lose a rename or a save, such as an overlay in RAM, or ext with no journal, is refused
    /// for not being supported.
    /// </summary>
    [TestCase(Overlay, false)]
    [TestCase(Tmpfs, false)]
    [TestCase(Ramfs, false)]
    [TestCase(Proc, false)]
    [TestCase(FolderFileSystem.ExtFamily, false)]
    public void AFileSystemNotOnTheList_IsRefusedAtWrite(long type, bool hasJournal)
    {
        _platform.FileSystem = new FolderFileSystem(type, hasJournal);

        var failure = Assert.Throws<ReplaceFailedException>(() => _platform.CreateWriter().Replace(_target, "new"u8));

        Assert.Multiple(() =>
        {
            Assert.That(failure!.Stage, Is.EqualTo(ReplaceStage.Write));
            Assert.That(failure.InnerException, Is.TypeOf<NotSupportedException>());
            Assert.That(File.ReadAllText(_target), Is.EqualTo("old"));
            Assert.That(Directory.GetFiles(_folder), Is.EqualTo(new[] { _target }));
        });
    }

    /// <summary>A refusal lets the folder go, so a replace once the folder is on an allowed one goes through.</summary>
    [Test]
    public void AfterARefusal_TheNextReplaceGoesThrough()
    {
        _platform.FileSystem = new FolderFileSystem(Overlay, HasJournal: false);
        Assert.Throws<ReplaceFailedException>(() => _platform.CreateWriter().Replace(_target, "new"u8));
        _platform.FileSystem = new FolderFileSystem(FolderFileSystem.ExtFamily, HasJournal: true);

        _platform.CreateWriter().Replace(_target, "new"u8);

        Assert.That(File.ReadAllText(_target), Is.EqualTo("new"));
    }

    /// <summary>Journaled ext, xfs and btrfs are allowed, and the replace goes through.</summary>
    [TestCase(FolderFileSystem.ExtFamily, true)]
    [TestCase(Xfs, false)]
    [TestCase(Btrfs, false)]
    public void AFileSystemOnTheList_IsAllowed(long type, bool hasJournal)
    {
        _platform.FileSystem = new FolderFileSystem(type, hasJournal);

        _platform.CreateWriter().Replace(_target, "new"u8);

        Assert.That(File.ReadAllText(_target), Is.EqualTo("new"));
    }
}
