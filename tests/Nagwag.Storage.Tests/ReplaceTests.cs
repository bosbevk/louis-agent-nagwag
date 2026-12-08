using Nagwag.Storage.Failures;
using Nagwag.Storage.Platform;
using Nagwag.Storage.Testing;

namespace Nagwag.Storage.Tests;

/// <summary>
/// One replace, failed at each stage on the fake: the stage it names, whether what is on the disk is uncertain, and
/// what it leaves there, which is the target as it was or, after the rename, the new content, never a mix.
/// </summary>
public sealed class ReplaceTests
{
    private static readonly TimeSpan HoldWait = TimeSpan.FromSeconds(10);

    // Long enough for an unheld replace on the fake to finish, which takes a few milliseconds.
    private static readonly TimeSpan ShortWait = TimeSpan.FromMilliseconds(500);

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

    /// <summary>A failure before anything is written, or in the write itself, leaves the target untouched.</summary>
    [TestCase(FolderCall.OpenFolder)]
    [TestCase(FolderCall.CreateTemporary)]
    [TestCase(FolderCall.Write)]
    public void AFailedWrite_LeavesTheTargetUntouched(FolderCall call)
    {
        _platform.FailAt(call);

        var failure = ReplaceFails();

        AssertFailed(failure, ReplaceStage.Write, uncertain: false, left: "old");
    }

    /// <summary>A failed read of the folder's file system fails at Write, before anything is made.</summary>
    [Test]
    public void AFailedFileSystemRead_FailsAtWrite()
    {
        _platform.FailAt(FolderCall.ReadFileSystem);

        var failure = ReplaceFails();

        AssertFailed(failure, ReplaceStage.Write, uncertain: false, left: "old");
    }

    /// <summary>A failed read lets the folder go, so the next replace in it goes through.</summary>
    [Test]
    public void AfterAFailedFileSystemRead_TheNextReplaceGoesThrough()
    {
        _platform.FailAt(FolderCall.ReadFileSystem);
        ReplaceFails();

        _platform.CreateWriter().Replace(_target, "new"u8);

        Assert.That(File.ReadAllText(_target), Is.EqualTo("new"));
    }

    /// <summary>A target with a NUL in it is refused on Linux, where the kernel would cut its name short.</summary>
    [TestCase("state.json\0junk")]
    [TestCase("state.json.saving\0x")]
    [Platform("Linux", Reason = "Linux's adapter calls Linux's libc, which Windows doesn't have.")]
    public void ATargetWithANul_IsRefusedOnLinux(string name)
    {
        var target = Path.Combine(_folder, name);

        var refusal = Assert.Throws<ArgumentException>(() =>
            new DurableWriter(new LinuxPlatform()).Replace(target, "new"u8));

        Assert.Multiple(() =>
        {
            Assert.That(refusal!.ParamName, Is.EqualTo("target"));
            Assert.That(File.ReadAllText(_target), Is.EqualTo("old"));
            Assert.That(Directory.GetFiles(_folder), Is.EqualTo(new[] { _target }));
        });
    }

    /// <summary>A failed file sync leaves the target untouched and the temporary file removed.</summary>
    [Test]
    public void AFailedFileSync_LeavesTheTargetUntouched()
    {
        _platform.FailAt(FolderCall.SyncFile);

        var failure = ReplaceFails();

        AssertFailed(failure, ReplaceStage.FileSync, uncertain: false, left: "old");
    }

    /// <summary>A failed rename leaves the target as it was, never copied over, and its temporary file gone.</summary>
    [Test]
    public void AFailedRename_LeavesTheTargetAsItWas()
    {
        _platform.FailAt(FolderCall.Rename);

        var failure = ReplaceFails();

        AssertFailed(failure, ReplaceStage.Rename, uncertain: false, left: "old");
    }

    /// <summary>
    /// A failed folder sync comes after the rename, so it says what is on the disk is uncertain, and the target is
    /// whole: here, where the rename happened, the new content.
    /// </summary>
    [Test]
    public void AFailedFolderSync_IsUncertain_AndLeavesTheTargetWhole()
    {
        _platform.FailAt(FolderCall.SyncFolder);

        var failure = ReplaceFails();

        AssertFailed(failure, ReplaceStage.FolderSync, uncertain: true, left: "new");
    }

    /// <summary>A removal that fails after a failed write never hides the write's own failure.</summary>
    [Test]
    public void AFailedRemoval_AfterAFailedWrite_LeavesTheFirstFailure()
    {
        _platform.FailAt(FolderCall.Write);
        _platform.FailAt(FolderCall.Delete);

        var failure = ReplaceFails();

        Assert.That(failure.Stage, Is.EqualTo(ReplaceStage.Write));
    }

    /// <summary>A replace that returns has put the new content in place, and a fresh writer can replace it.</summary>
    [Test]
    public void ASuccessfulReplace_ReadsBackAsNew_FromAFreshWriter()
    {
        _platform.CreateWriter().Replace(_target, "new"u8);
        var afterFirst = File.ReadAllText(_target);

        _platform.CreateWriter().Replace(_target, "newer"u8);

        Assert.Multiple(() =>
        {
            Assert.That(afterFirst, Is.EqualTo("new"));
            Assert.That(File.ReadAllText(_target), Is.EqualTo("newer"));
            Assert.That(Directory.GetFiles(_folder), Is.EqualTo(new[] { _target }));
        });
    }

    /// <summary>
    /// While one writer is held between its rename and its folder sync, a second in the same folder is refused at
    /// Write and leaves nothing; once the first is let go it returns, and the second's next try succeeds.
    /// </summary>
    [Test]
    public void ASecondWriter_WhileTheFirstHoldsTheFolder_IsRefused()
    {
        _platform.HoldAt(FolderCall.SyncFolder);
        var first = Task.Run(() => _platform.CreateWriter().Replace(_target, "first"u8));
        Assert.That(_platform.WaitUntilHeld(HoldWait), Is.True, "The first writer never reached its folder sync.");

        var refused =
            Assert.Throws<ReplaceFailedException>(() => _platform.CreateWriter().Replace(_target, "second"u8));
        var whileHeld = File.ReadAllText(_target);
        var filesWhileHeld = Directory.GetFiles(_folder);
        _platform.Release();
        var firstReturned = first.Wait(HoldWait);
        _platform.CreateWriter().Replace(_target, "second"u8);

        Assert.Multiple(() =>
        {
            Assert.That(refused!.Stage, Is.EqualTo(ReplaceStage.Write));
            Assert.That(whileHeld, Is.EqualTo("first"));
            Assert.That(filesWhileHeld, Is.EqualTo(new[] { _target }));
            Assert.That(firstReturned, Is.True);
            Assert.That(File.ReadAllText(_target), Is.EqualTo("second"));
        });
    }

    /// <summary>A hold set again after the first was let go holds the next writer too, before its rename.</summary>
    [Test]
    public void AHoldSetAgain_HoldsTheNextWriterToo()
    {
        _platform.HoldAt(FolderCall.Rename);
        var first = Task.Run(() => _platform.CreateWriter().Replace(_target, "first"u8));
        _platform.WaitUntilHeld(HoldWait);
        _platform.Release();
        first.Wait(HoldWait);

        _platform.HoldAt(FolderCall.Rename);
        var second = Task.Run(() => _platform.CreateWriter().Replace(_target, "second"u8));
        var reachedTheHold = _platform.WaitUntilHeld(HoldWait);
        var returnedWhileHeld = second.Wait(ShortWait);
        var whileHeld = File.ReadAllText(_target);
        _platform.Release();
        second.Wait(HoldWait);

        Assert.Multiple(() =>
        {
            Assert.That(reachedTheHold, Is.True);
            Assert.That(returnedWhileHeld, Is.False, "The second writer was never held.");
            Assert.That(whileHeld, Is.EqualTo("first"));
            Assert.That(File.ReadAllText(_target), Is.EqualTo("second"));
        });
    }

    /// <summary>The same replace on Linux's own adapter, in a real folder, reads back as new.</summary>
    [Test]
    [Platform("Linux", Reason = "Linux's adapter calls Linux's libc, which Windows doesn't have.")]
    public void AReplaceOnLinux_ReadsBackAsNew()
    {
        new DurableWriter(new LinuxPlatform()).Replace(_target, "new"u8);

        Assert.Multiple(() =>
        {
            Assert.That(File.ReadAllText(_target), Is.EqualTo("new"));
            Assert.That(Directory.GetFiles(_folder), Is.EqualTo(new[] { _target }));
        });
    }

    /// <summary>Replaces the target with "new" on the fake, and hands back the failure it must end in.</summary>
    private ReplaceFailedException ReplaceFails() =>
        Assert.Throws<ReplaceFailedException>(() => _platform.CreateWriter().Replace(_target, "new"u8))!;

    /// <summary>
    /// The failure names its stage and whether the disk is uncertain, and leaves the target whole and alone.
    /// </summary>
    private void AssertFailed(ReplaceFailedException failure, ReplaceStage stage, bool uncertain, string left) =>
        Assert.Multiple(() =>
        {
            Assert.That(failure.Stage, Is.EqualTo(stage));
            Assert.That(failure.IsDurableStateUncertain, Is.EqualTo(uncertain));
            Assert.That(failure.Target, Is.EqualTo(_target));
            Assert.That(File.ReadAllText(_target), Is.EqualTo(left));
            Assert.That(Directory.GetFiles(_folder), Is.EqualTo(new[] { _target }), "A temporary file was left.");
        });
}
