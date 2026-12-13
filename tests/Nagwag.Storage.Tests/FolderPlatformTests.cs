using Nagwag.Storage.Failures;
using Nagwag.Storage.Testing;

namespace Nagwag.Storage.Tests;

/// <summary>
/// The fake can fail one chosen call of a kind, the n-th from now, and only that one, so a test can let some saves
/// through and fail the one it means; and it holds one writer at a time, until that writer has moved on.
/// </summary>
public sealed class FolderPlatformTests
{
    private static readonly TimeSpan HoldWait = TimeSpan.FromSeconds(10);

    private string _folder = "";
    private FolderPlatform _platform = null!;

    /// <summary>A fresh folder and a fresh fake for each test.</summary>
    [SetUp]
    public void MakeTheFolder()
    {
        _folder = Path.Combine(Path.GetTempPath(), $"nagwag-fake-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_folder);
        _platform = new FolderPlatform();
    }

    /// <summary>Takes the folder away again.</summary>
    [TearDown]
    public void RemoveTheFolder()
    {
        _platform.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    /// <summary>
    /// A second hold while the first is still waiting to be reached is refused, and the first still holds the next
    /// writer.
    /// </summary>
    [Test]
    public void ASecondHoldBeforeTheFirstIsReached_IsRefused()
    {
        _platform.HoldAt(FolderCall.Rename);

        var refused = Refused(() => _platform.HoldAt(FolderCall.Rename));

        var writer = StartWriter();
        var held = _platform.WaitUntilHeld(HoldWait);
        _platform.Release();
        Assert.Multiple(() =>
        {
            Assert.That(refused, Is.TypeOf<InvalidOperationException>());
            Assert.That(held, Is.True);
            Assert.That(writer.Wait(HoldWait), Is.True);
        });
    }

    /// <summary>A second hold while a writer waits at the first is refused.</summary>
    [Test]
    public void ASecondHoldWhileAWriterIsHeld_IsRefused()
    {
        _platform.HoldAt(FolderCall.Rename);
        var writer = StartWriter();
        var held = _platform.WaitUntilHeld(HoldWait);

        var refused = Refused(() => _platform.HoldAt(FolderCall.Rename));

        _platform.Release();
        Assert.Multiple(() =>
        {
            Assert.That(held, Is.True);
            Assert.That(refused, Is.TypeOf<InvalidOperationException>());
            Assert.That(writer.Wait(HoldWait), Is.True);
        });
    }

    /// <summary>
    /// Once the held writer has been let go and has returned, a new hold is taken, and holds the next one.
    /// </summary>
    [Test]
    public void AHoldAfterTheHeldWriterReturned_IsTaken_AndHoldsTheNext()
    {
        _platform.HoldAt(FolderCall.Rename);
        var first = StartWriter();
        _platform.WaitUntilHeld(HoldWait);
        _platform.Release();
        Assert.That(first.Wait(HoldWait), Is.True);

        var refused = Refused(() => _platform.HoldAt(FolderCall.Rename));

        var second = StartWriter();
        var held = _platform.WaitUntilHeld(HoldWait);
        _platform.Release();
        Assert.Multiple(() =>
        {
            Assert.That(refused, Is.Null);
            Assert.That(held, Is.True);
            Assert.That(second.Wait(HoldWait), Is.True);
        });
    }

    /// <summary>
    /// Asked to fail the second rename, it lets the first through, fails the second, and lets the third by.
    /// </summary>
    [Test]
    public void TheSecondRename_FailsAlone()
    {
        var writer = _platform.CreateWriter();
        var target = Path.Combine(_folder, "history");
        _platform.FailAt(FolderCall.Rename, 2);

        writer.Replace(target, "one"u8);
        var second = Assert.Throws<ReplaceFailedException>(() => writer.Replace(target, "two"u8));
        writer.Replace(target, "three"u8);

        Assert.Multiple(() =>
        {
            Assert.That(second!.Stage, Is.EqualTo(ReplaceStage.Rename));
            Assert.That(File.ReadAllText(target), Is.EqualTo("three"));
        });
    }

    /// <summary>The n-th of one kind counts only that kind, so other calls in between don't bring it nearer.</summary>
    [Test]
    public void TheCount_IsOfItsOwnKindOnly()
    {
        var writer = _platform.CreateWriter();
        var target = Path.Combine(_folder, "history");
        _platform.FailAt(FolderCall.SyncFolder, 2);

        writer.Replace(target, "one"u8);
        var second = Assert.Throws<ReplaceFailedException>(() => writer.Replace(target, "two"u8));

        Assert.That(second!.IsDurableStateUncertain, Is.True);
    }

    /// <summary>
    /// A power cut after a rename whose folder sync failed brings back the file the rename replaced, as a real disk
    /// may; a rename whose folder was synced stays.
    /// </summary>
    [Test]
    public void APowerCut_BringsBackWhatAnUnsyncedRenameReplaced()
    {
        var writer = _platform.CreateWriter();
        var kept = Path.Combine(_folder, "kept");
        var target = Path.Combine(_folder, "history");
        writer.Replace(kept, "kept"u8);
        writer.Replace(target, "old"u8);
        _platform.FailAt(FolderCall.SyncFolder);
        Assert.Throws<ReplaceFailedException>(() => writer.Replace(target, "new"u8));

        _platform.CutPower();

        Assert.Multiple(() =>
        {
            Assert.That(File.ReadAllText(target), Is.EqualTo("old"));
            Assert.That(File.ReadAllText(kept), Is.EqualTo("kept"));
        });
    }

    /// <summary>A first save whose folder sync failed is gone after a power cut, as if never made.</summary>
    [Test]
    public void APowerCut_TakesAwayAnUnsyncedFirstSave()
    {
        var writer = _platform.CreateWriter();
        var target = Path.Combine(_folder, "history");
        _platform.FailAt(FolderCall.SyncFolder);
        Assert.Throws<ReplaceFailedException>(() => writer.Replace(target, "new"u8));

        _platform.CutPower();

        Assert.That(File.Exists(target), Is.False);
    }

    /// <summary>A count below one is no call at all, and is refused.</summary>
    [Test]
    public void ACountBelowOne_IsRefused() =>
        Assert.That(() => _platform.FailAt(FolderCall.Write, 0),
            Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("nth"));

    /// <summary>A writer replacing a file in the folder, on a thread of its own, so a hold can stop it.</summary>
    private Task StartWriter()
    {
        var target = Path.Combine(_folder, "history");
        return Task.Run(() => _platform.CreateWriter().Replace(target, "held"u8));
    }

    /// <summary>
    /// What this call threw, if anything, kept rather than thrown, so a test lets its writer go before it asserts.
    /// </summary>
    private static Exception? Refused(Action call)
    {
        try
        {
            call();
            return null;
        }
        catch (Exception refusal)
        {
            return refusal;
        }
    }
}
