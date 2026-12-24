using Nagwag.Bench.Cli.Photos.Viewing;

namespace Nagwag.Bench.Cli.Tests.Photos.Viewing;

/// <summary>
/// How Windows is asked to open a photo, and what is said where it can't. No test here opens a viewer.
/// </summary>
public sealed class WindowsPhotoViewerTests
{
    /// <summary>
    /// Windows is handed the file as it stands, with no words a shell could read as a command, whatever its path holds.
    /// </summary>
    [Test]
    public void TheFile_IsHandedOverAsItStands()
    {
        var photo = Path.Combine(Path.GetTempPath(), "a person & their \"photos\"", "photo.jpg");

        var start = WindowsPhotoViewer.Prepare(photo);

        Assert.Multiple(() =>
        {
            Assert.That(start.FileName, Is.EqualTo(photo));
            Assert.That(start.Arguments, Is.Empty);
            Assert.That(start.ArgumentList, Is.Empty);
            Assert.That(start.UseShellExecute, Is.True, "Windows then picks the person's own viewer");
        });
    }

    /// <summary>On Windows a photo can be opened, and one that isn't there any more is a no and not an error.</summary>
    [Test]
    [Platform("Win")]
    public void OnWindows_AFileThatIsGone_IsANo()
    {
        var viewer = new WindowsPhotoViewer();
        var gone = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName(), "photo.jpg");

        Assert.Multiple(() =>
        {
            Assert.That(viewer.CanOpen, Is.True);
            Assert.That(viewer.TryOpen(gone), Is.False);
        });
    }

    /// <summary>Anywhere else it says that it can't open a photo, and opens nothing.</summary>
    [Test]
    [Platform(Exclude = "Win", Reason = "Windows can.")]
    public void OffWindows_NoPhotoCanBeOpened()
    {
        var viewer = new WindowsPhotoViewer();
        var photo = Path.GetTempFileName();
        try
        {
            Assert.Multiple(() =>
            {
                Assert.That(viewer.CanOpen, Is.False);
                Assert.That(viewer.TryOpen(photo), Is.False);
            });
        }
        finally
        {
            File.Delete(photo);
        }
    }
}
