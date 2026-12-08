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

    /// <summary>The folder goes, with whatever a test left in it.</summary>
    [TearDown]
    public void RemoveTheFolder() => Directory.Delete(_folder, recursive: true);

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

    private ReplaceFailedException ReplaceFails() =>
        Assert.Throws<ReplaceFailedException>(() => _platform.CreateWriter().Replace(_target, "new"u8))!;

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
