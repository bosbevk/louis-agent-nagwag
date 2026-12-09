using Nagwag.Storage.Failures;
using Nagwag.Storage.Testing;

namespace Nagwag.Storage.Tests;

/// <summary>
/// The fake can fail one chosen call of a kind, the n-th from now, and only that one, so a test can let some saves
/// through and fail the one it means.
/// </summary>
public sealed class FolderPlatformTests
{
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

    /// <summary>A count below one is no call at all, and is refused.</summary>
    [Test]
    public void ACountBelowOne_IsRefused() =>
        Assert.That(() => _platform.FailAt(FolderCall.Write, 0),
            Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("nth"));
}
