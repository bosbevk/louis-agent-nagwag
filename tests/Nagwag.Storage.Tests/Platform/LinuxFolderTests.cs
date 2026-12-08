using System.ComponentModel;
using System.Text;
using Nagwag.Storage.Platform;

namespace Nagwag.Storage.Tests.Platform;

/// <summary>
/// The folder's Linux calls against the kernel's own answers: every name is made, renamed and removed inside one
/// opened and locked folder, a link is never followed, and a second writer is refused for as long as the first holds
/// the folder.
/// </summary>
[Platform("Linux", Reason = "The folder calls Linux's libc, which Windows doesn't have.")]
public sealed class LinuxFolderTests
{
    private const int NoSuchFile = 2;
    private const int WouldBlock = 11;
    private const int TooManyLinks = 40;
    private const long ProcFileSystem = 0x9fa0;
    private const string Target = "state.json";
    private const string Temporary = "state.json.saving";

    private readonly LinuxPlatform _platform = new();
    private string _folder = "";

    /// <summary>Each test works in a folder of its own, under the machine's temporary folder.</summary>
    [SetUp]
    public void MakeTheFolder() => _folder = Directory.CreateTempSubdirectory("nagwag-storage-").FullName;

    /// <summary>The folder goes, with whatever a test left in it.</summary>
    [TearDown]
    public void RemoveTheFolder() => Directory.Delete(_folder, recursive: true);

    /// <summary>
    /// A link planted at the temporary name is refused with ELOOP, and what it points to is untouched.
    /// </summary>
    [Test]
    public void ALinkAtTheTemporaryName_IsRefused_AndItsTargetUntouched()
    {
        var elsewhere = Path.Combine(_folder, "elsewhere");
        File.WriteAllText(elsewhere, "kept");
        File.CreateSymbolicLink(Path.Combine(_folder, Temporary), elsewhere);
        using var folder = _platform.OpenFolder(_folder);

        var failure = Assert.Throws<Win32Exception>(() => folder.CreateTemporary(Temporary).Dispose());

        Assert.Multiple(() =>
        {
            Assert.That(failure.NativeErrorCode, Is.EqualTo(TooManyLinks));
            Assert.That(File.ReadAllText(elsewhere), Is.EqualTo("kept"));
        });
    }

    /// <summary>
    /// A second open of a held folder is refused with EWOULDBLOCK, still after the first one's rename freed the
    /// temporary name, and is let in once the first closes.
    /// </summary>
    [Test]
    public void ASecondOpen_OfAHeldFolder_IsRefusedUntilTheFirstCloses()
    {
        var first = _platform.OpenFolder(_folder);
        var beforeRename = Assert.Throws<Win32Exception>(() => _platform.OpenFolder(_folder).Dispose());
        SaveAndRename(first, "new");

        var afterRename = Assert.Throws<Win32Exception>(() => _platform.OpenFolder(_folder).Dispose());
        first.Dispose();

        Assert.Multiple(() =>
        {
            Assert.That(beforeRename.NativeErrorCode, Is.EqualTo(WouldBlock));
            Assert.That(afterRename.NativeErrorCode, Is.EqualTo(WouldBlock));
            Assert.DoesNotThrow(() => _platform.OpenFolder(_folder).Dispose());
        });
    }

    /// <summary>A stray left at the temporary name, longer than the new content, is cut to the new content.</summary>
    [Test]
    public void ALongerStray_IsCutToTheNewContent()
    {
        File.WriteAllText(Path.Combine(_folder, Temporary), "a stray much longer than what comes next");
        using var folder = _platform.OpenFolder(_folder);

        using (var file = folder.CreateTemporary(Temporary))
        {
            folder.Write(file, "new"u8);
            folder.SyncFile(file);
        }

        Assert.That(File.ReadAllText(Path.Combine(_folder, Temporary)), Is.EqualTo("new"));
    }

    /// <summary>A rename replaces the target, and one whose source is missing fails with ENOENT.</summary>
    [Test]
    public void ARename_ReplacesTheTarget_AndAMissingSourceFails()
    {
        File.WriteAllText(Path.Combine(_folder, Target), "old");
        using var folder = _platform.OpenFolder(_folder);
        SaveAndRename(folder, "new");

        var failure = Assert.Throws<Win32Exception>(() => folder.Rename(Temporary, Target));

        Assert.Multiple(() =>
        {
            Assert.That(File.ReadAllText(Path.Combine(_folder, Target)), Is.EqualTo("new"));
            Assert.That(failure.NativeErrorCode, Is.EqualTo(NoSuchFile));
            Assert.DoesNotThrow(folder.Sync);
        });
    }

    /// <summary>The temporary file is removed by its name inside the folder.</summary>
    [Test]
    public void ADelete_RemovesTheName()
    {
        File.WriteAllText(Path.Combine(_folder, Temporary), "stray");
        using var folder = _platform.OpenFolder(_folder);

        folder.Delete(Temporary);

        Assert.That(File.Exists(Path.Combine(_folder, Temporary)), Is.False);
    }

    /// <summary>/proc's file system reads as proc's own number, through the folder's handle.</summary>
    [Test]
    public void ProcsFileSystem_ReadsAsProc()
    {
        using var proc = LibC.OpenFolder("/proc");

        Assert.That(LibC.ReadFileSystemType(proc), Is.EqualTo(ProcFileSystem));
    }

    /// <summary>
    /// An ext folder reads as journaled, through statx and /sys; the folder's type and journal are said either way,
    /// so a run shows what the machine it ran on had.
    /// </summary>
    [Test]
    public void AnExtFolder_ReadsAsJournaled()
    {
        using var folder = _platform.OpenFolder(_folder);
        var fileSystem = folder.FileSystem;
        TestContext.Out.WriteLine($"{_folder}: type 0x{fileSystem.Type:x}, journal {fileSystem.HasJournal}");

        Assume.That(fileSystem.Type, Is.EqualTo(FolderFileSystem.ExtFamily), "The folder isn't on the ext family.");

        Assert.That(fileSystem.HasJournal, Is.True);
    }

    private static void SaveAndRename(IStorageFolder folder, string content)
    {
        using (var file = folder.CreateTemporary(Temporary))
        {
            folder.Write(file, Encoding.UTF8.GetBytes(content));
            folder.SyncFile(file);
        }

        folder.Rename(Temporary, Target);
    }
}
