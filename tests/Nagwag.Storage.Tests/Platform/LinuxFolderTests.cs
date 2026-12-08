using System.ComponentModel;
using System.Runtime.Versioning;
using System.Text;
using Nagwag.Storage.Platform;

namespace Nagwag.Storage.Tests.Platform;

/// <summary>
/// The folder's Linux calls against the kernel's own answers: every name is made, renamed and removed inside one
/// opened and locked folder, a link is never followed, and a second writer is refused for as long as the first holds
/// the folder.
/// </summary>
[Platform("Linux", Reason = "The folder calls Linux's libc, which Windows doesn't have.")]
[SupportedOSPlatform("linux")]
public sealed class LinuxFolderTests
{
    private const int NoSuchFile = 2;
    private const int WouldBlock = 11;
    private const int NotAFolder = 20;
    private const long ProcFileSystem = 0x9fa0;
    private const string Target = "state.json";
    private const string Temporary = "state.json.saving";

    // A mode no ordinary umask gives a new file: read for its owner, read and write for everyone else.
    private const UnixFileMode StrayMode = UnixFileMode.UserRead | UnixFileMode.OtherRead | UnixFileMode.OtherWrite;

    private static readonly TimeSpan PipeWait = TimeSpan.FromSeconds(5);

    private readonly LinuxPlatform _platform = new();
    private string _folder = "";

    /// <summary>Each test works in a folder of its own, under the machine's temporary folder.</summary>
    [SetUp]
    public void MakeTheFolder() => _folder = Directory.CreateTempSubdirectory("nagwag-storage-").FullName;

    /// <summary>The folder goes, with whatever a test left in it.</summary>
    [TearDown]
    public void RemoveTheFolder() => Directory.Delete(_folder, recursive: true);

    /// <summary>
    /// A link of either kind planted at the temporary name is removed, never written through: what it points to is
    /// untouched, and the temporary file is a new plain file.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public void ALinkAtTheTemporaryName_IsReplaced_AndWhatItPointsToUntouched(bool hard)
    {
        var elsewhere = Path.Combine(_folder, "elsewhere");
        var temporary = Path.Combine(_folder, Temporary);
        File.WriteAllText(elsewhere, "kept");
        PlantLink(elsewhere, temporary, hard);
        using var folder = _platform.OpenFolder(_folder);

        WriteTemporary(folder, "new");

        Assert.Multiple(() =>
        {
            Assert.That(File.ReadAllText(elsewhere), Is.EqualTo("kept"));
            Assert.That(new FileInfo(temporary).LinkTarget, Is.Null);
            Assert.That(File.ReadAllText(temporary), Is.EqualTo("new"));
        });
    }

    /// <summary>A named pipe at the temporary name is removed, so the create never waits for a reader.</summary>
    [Test]
    public void ANamedPipeAtTheTemporaryName_IsReplaced_WithoutWaiting()
    {
        var temporary = Path.Combine(_folder, Temporary);
        PlantedFiles.NamedPipe(temporary);
        using var folder = _platform.OpenFolder(_folder);

        var create = Task.Run(() => WriteTemporary(folder, "new"));
        var finished = create.Wait(PipeWait);
        if (!finished)
        {
            // The create is stuck in the pipe's open; one reader lets it through, so the run can end. The pipe is
            // never read again, since a second read would wait for a writer that never comes.
            File.ReadAllBytes(temporary);
        }

        Assert.That(finished, Is.True, "The create waited on the planted pipe.");
        Assert.That(File.ReadAllText(temporary), Is.EqualTo("new"));
    }

    /// <summary>
    /// A named pipe where the target's folder should be is refused at once with ENOTDIR, never opened as a pipe whose
    /// open waits for a writer.
    /// </summary>
    [Test]
    public void ANamedPipeAsTheFolder_IsRefusedAtOnce()
    {
        var pipe = Path.Combine(_folder, "pipe");
        PlantedFiles.NamedPipe(pipe);

        // Waited on without Wait, which would throw the open's own failure instead of saying it finished.
        var open = Task.Run(() => _platform.OpenFolder(pipe).Dispose());
        var finished = Task.WhenAny(open, Task.Delay(PipeWait)).GetAwaiter().GetResult() == open;
        if (!finished)
        {
            // The open is stuck waiting for a writer; one writer lets it through, so the run can end.
            File.OpenWrite(pipe).Dispose();
        }

        Assert.That(finished, Is.True, "The folder's open waited on the pipe.");
        var failure = (Win32Exception)open.Exception!.InnerException!;
        Assert.That(failure.NativeErrorCode, Is.EqualTo(NotAFolder));
    }

    /// <summary>A stray with modes of its own is replaced by a new file, so its modes never carry over.</summary>
    [Test]
    public void AStrayWithItsOwnModes_IsReplacedByANewFile()
    {
        var temporary = Path.Combine(_folder, Temporary);
        File.WriteAllText(temporary, "stray");
        File.SetUnixFileMode(temporary, StrayMode);
        using var folder = _platform.OpenFolder(_folder);

        WriteTemporary(folder, "new");

        Assert.That(File.GetUnixFileMode(temporary), Is.Not.EqualTo(StrayMode));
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

    /// <summary>A stray at the temporary name, longer than the new content, leaves nothing of itself behind.</summary>
    [Test]
    public void ALongerStray_LeavesOnlyTheNewContent()
    {
        File.WriteAllText(Path.Combine(_folder, Temporary), "a stray much longer than what comes next");
        using var folder = _platform.OpenFolder(_folder);

        WriteTemporary(folder, "new");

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

    /// <summary>Makes the temporary file with this content and syncs it, as a replace does before its rename.</summary>
    private static void WriteTemporary(IStorageFolder folder, string content)
    {
        using var file = folder.CreateTemporary(Temporary);
        folder.Write(file, Encoding.UTF8.GetBytes(content));
        folder.SyncFile(file);
    }

    /// <summary>A replace's work in the folder: the temporary file written, synced and renamed.</summary>
    private static void SaveAndRename(IStorageFolder folder, string content)
    {
        WriteTemporary(folder, content);
        folder.Rename(Temporary, Target);
    }

    /// <summary>Plants a link to an existing file, a hard one or a symbolic one.</summary>
    private static void PlantLink(string existing, string path, bool hard)
    {
        if (hard)
        {
            PlantedFiles.HardLink(existing, path);
            return;
        }

        File.CreateSymbolicLink(path, existing);
    }
}
