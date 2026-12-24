using System.Runtime.Versioning;
using Nagwag.Storage.Closing;
using Nagwag.Storage.Failures;
using Nagwag.Testing;

namespace Nagwag.Storage.Tests.Closing;

/// <summary>On Linux a private folder is for its own user alone.</summary>
[Platform("Linux", Reason = "Windows has no such modes: a folder there has a list of who may open it.")]
[SupportedOSPlatform("linux")]
public sealed class PrivateFolderOnLinuxTests
{
    private const UnixFileMode ItsUserAlone =
        UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;

    private const UnixFileMode Everybody = ItsUserAlone | UnixFileMode.GroupRead | UnixFileMode.GroupExecute |
                                           UnixFileMode.OtherRead | UnixFileMode.OtherExecute;

    private string _above = "";

    /// <summary>Each test works in a folder of its own, which anybody may look into.</summary>
    [SetUp]
    public void MakeTheFolderAbove()
    {
        _above = Directory.CreateTempSubdirectory("nagwag-private-").FullName;
        File.SetUnixFileMode(_above, Everybody);
    }

    /// <summary>The folder goes, with whatever a test left in it.</summary>
    [TearDown]
    public void RemoveTheFolderAbove() => Directory.Delete(_above, recursive: true);

    /// <summary>A new one is closed as it is made.</summary>
    [Test]
    public void ANewFolder_IsForItsUserAlone()
    {
        var path = Path.Combine(_above, "photos");

        PrivateFolder.Make(path);

        Assert.That(File.GetUnixFileMode(path), Is.EqualTo(ItsUserAlone));
    }

    /// <summary>One that was opened to others is closed again, and the one above it is left as it was.</summary>
    [Test]
    public void AFolderOpenedToOthers_IsClosedAgain()
    {
        var path = Path.Combine(_above, "photos");
        PrivateFolder.Make(path);
        File.SetUnixFileMode(path, Everybody);

        PrivateFolder.Make(path);

        Assert.Multiple(() =>
        {
            Assert.That(File.GetUnixFileMode(path), Is.EqualTo(ItsUserAlone));
            Assert.That(File.GetUnixFileMode(_above), Is.EqualTo(Everybody));
        });
    }

    /// <summary>
    /// A symbolic link is refused and named, however its path ends, and the folder it leads to stays as it was.
    /// </summary>
    [TestCase("")]
    [TestCase("/")]
    public void ALinkToAnotherFolder_IsNamed_AndThatFolderIsNotChanged(string ending)
    {
        var elsewhere = Path.Combine(_above, "elsewhere");
        Directory.CreateDirectory(elsewhere);
        File.SetUnixFileMode(elsewhere, Everybody);
        var link = Path.Combine(_above, "photos");
        FolderLink.Make(link, elsewhere);
        var asked = $"{link}{ending}";

        var failure = Assert.Catch(() => PrivateFolder.Make(asked));

        Assert.Multiple(() =>
        {
            Assert.That((failure as FolderNotPrivateException)?.Place, Is.EqualTo(asked));
            Assert.That(File.GetUnixFileMode(elsewhere), Is.EqualTo(Everybody));
        });
    }
}
