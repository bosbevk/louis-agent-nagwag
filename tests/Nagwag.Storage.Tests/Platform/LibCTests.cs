using System.ComponentModel;
using Nagwag.Storage.Platform;

namespace Nagwag.Storage.Tests.Platform;

/// <summary>
/// Linux's own answers through the libc wrapper: a sync that fails is reported with the kernel's errno, never
/// dropped, and one that works says nothing.
/// </summary>
[Platform("Linux", Reason = "The wrapper calls Linux's libc, which Windows doesn't have.")]
public sealed class LibCTests
{
    private const int NoSuchFile = 2;
    private const int InvalidArgument = 22;

    /// <summary>The kernel can't sync /dev/null and says so with EINVAL, and the wrapper passes that on.</summary>
    [Test]
    public void AFileSync_OnDevNull_ThrowsTheKernelsInvalidArgument()
    {
        using var devNull = File.OpenHandle("/dev/null", FileMode.Open, FileAccess.Write);

        var failure = Assert.Throws<Win32Exception>(() => LibC.Sync(devNull));

        Assert.That(failure.NativeErrorCode, Is.EqualTo(InvalidArgument));
    }

    /// <summary>
    /// .NET's own sync swallows that same EINVAL, as it does EROFS, which is why the durable write never uses it.
    /// </summary>
    [Test]
    public void DotNetsFlushToDisk_OnDevNull_ReturnsAsIfItHadSynced()
    {
        using var devNull = new FileStream("/dev/null", FileMode.Open, FileAccess.Write);
        devNull.WriteByte(1);

        Assert.DoesNotThrow(() => devNull.Flush(flushToDisk: true));
    }

    /// <summary>
    /// A folder under /proc can't be synced either, and the folder sync passes the kernel's EINVAL on.
    /// </summary>
    [Test]
    public void AFolderSync_OnProc_ThrowsTheKernelsInvalidArgument()
    {
        using var proc = LibC.OpenFolder("/proc");

        var failure = Assert.Throws<Win32Exception>(() => LibC.Sync(proc));

        Assert.That(failure.NativeErrorCode, Is.EqualTo(InvalidArgument));
    }

    /// <summary>A folder that isn't there fails at its open, with ENOENT.</summary>
    [Test]
    public void OpeningAFolder_ThatDoesNotExist_ThrowsNoSuchFile()
    {
        var missing = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

        var failure = Assert.Throws<Win32Exception>(() => LibC.OpenFolder(missing).Dispose());

        Assert.That(failure.NativeErrorCode, Is.EqualTo(NoSuchFile));
    }

    /// <summary>A real file and its real folder sync without a word.</summary>
    [Test]
    public void ARealFileAndItsFolder_SyncWithoutAWord()
    {
        var folder = Directory.CreateTempSubdirectory("nagwag-storage-").FullName;
        try
        {
            using var file = File.OpenHandle(Path.Combine(folder, "synced"), FileMode.CreateNew, FileAccess.Write);
            RandomAccess.Write(file, "synced"u8, 0);
            using var opened = LibC.OpenFolder(folder);

            Assert.Multiple(() =>
            {
                Assert.DoesNotThrow(() => LibC.Sync(file));
                Assert.DoesNotThrow(() => LibC.Sync(opened));
            });
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
